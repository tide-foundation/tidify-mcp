using Microsoft.EntityFrameworkCore;
using Proxy.Server.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddDbContext<ProxyDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Proxy")));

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
