using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Proxy.Server;
using Proxy.Server.Authentication;
using Proxy.Server.Controllers;
using Proxy.Server.Data;
using Proxy.Server.McpProxy;
using Proxy.Server.OAuth;
using Proxy.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    
builder.Services.AddOptions<ProxyOptions>()
    .BindConfiguration(ProxyOptions.Section)
    .Validate(proxy => proxy.IsValid, "Set Proxy:PublicUrl to the absolute https:// (or localhost) address this server is reached at.")
    .ValidateOnStart();

// Also registers ProxyDbContext itself, scoped per request
builder.Services.AddDbContextFactory<ProxyDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Proxy")));

builder.Services.AddScoped<McpService>();

builder.Services.AddMcpOAuth();

builder.Services.AddAgentAuthentication(builder.Configuration);

// Forwards client requests to MCP servers. Follows no redirects, and reaches only public addresses unless insecure endpoints are allowed.
builder.Services.AddHttpClient(McpController.HttpClientName, http => http.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(services => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        ConnectCallback = services.GetRequiredService<IOptions<ProxyOptions>>().Value.AllowInsecureOAuthEndpoints
            ? null : OAuthHttpClient.ConnectToPublicAddressAsync,
    });

builder.Services.AddSingleton<McpProxyForwarder>();

// Behind nginx, which ends TLS: X-Forwarded-Proto says the request was https. Only trusted from loopback (nginx on this machine).
builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

// Creates the database on first run and applies any migrations it hasn't had yet
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ProxyDbContext>().Database.Migrate();

// Serves the UI's production build from wwwroot
app.UseDefaultFiles();
app.MapStaticAssets();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Every path on <flattened server>.<ProxyDomain> (Proxy:PublicUrl's host) is forwarded to that MCP server. Order -1 puts
// it ahead of the controllers and static files, which would otherwise win on a matching path like /api/mcps.
app.Map("{**path}", (HttpContext context, McpProxyForwarder forwarder) => forwarder.ForwardAsync(context))
    .RequireHost($"*.{app.Services.GetRequiredService<IOptions<ProxyOptions>>().Value.ProxyDomain}")
    //.RequireAuthorization()
    .WithOrder(-1);

// During login TideCloak loads /tide_dpop/iss/{hex}/aud/{hex}/tide_dpop_auth.html from the UI's origin to confirm the
// browser holds its DPoP key. Every such path gets the same page from the UI build, with the headers it needs to load.
app.MapGet("/tide_dpop/{**path}", (HttpContext context, IWebHostEnvironment env) =>
{
    var page = env.WebRootFileProvider.GetFileInfo("tide_dpop_auth.html");
    if (!page.Exists || page.PhysicalPath is null)
        return Results.NotFound();

    context.Response.Headers.ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'sha256-utc6UrebuHOyLd/2aiMXS/p1EDy9UZBDe/XEMKDw9Mc='; style-src 'self' 'sha256-F7OJTdJYct4J+cQfuJUoDauitndqt8pAc8EbA8gwDPU='";
    context.Response.Headers["Allow-CSP-From"] = "*";
    return Results.File(page.PhysicalPath, "text/html; charset=utf-8");
});

// Client-side routes fall through to the UI. Unknown /api and /.well-known paths get a 404 instead of the UI's page, so
// clients probing for metadata (e.g. /.well-known/oauth-authorization-server) see that it isn't there.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallback("/.well-known/{**path}", () => Results.NotFound());
app.MapFallbackToFile("/index.html");

app.Run();
