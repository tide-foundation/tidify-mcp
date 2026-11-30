using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Proxy.Server;
using Proxy.Server.Data;
using Proxy.Server.OAuth;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOptions<ProxyOptions>()
    .BindConfiguration(ProxyOptions.Section)
    .Validate(proxy => proxy.IsValid, "Set Proxy:PublicUrl to the absolute https:// (or localhost) address this server is reached at.")
    .ValidateOnStart();
// Also registers ProxyDbContext itself, scoped per request
builder.Services.AddDbContextFactory<ProxyDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Proxy")));
builder.Services.AddMcpOAuth();

var app = builder.Build();

// Creates the database on first run and applies any migrations it hasn't had yet
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ProxyDbContext>().Database.Migrate();

// Serves the UI's production build from wwwroot
app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

// Client-side routes fall through to the UI
app.MapFallbackToFile("/index.html");

app.Run();
