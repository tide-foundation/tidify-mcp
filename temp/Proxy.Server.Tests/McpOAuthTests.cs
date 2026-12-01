using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Proxy.Server.Data;
using Proxy.Server.OAuth;

namespace Proxy.Server.Tests;

public sealed class McpOAuthTests : IAsyncLifetime
{
	const string PublicUrl = "http://localhost";
	readonly string databasePath = Path.Combine(Path.GetTempPath(), $"proxy-test-{Guid.NewGuid()}.db");
	FakeOAuthServer oauthServer = null!;
	WebApplicationFactory<Program> proxy = null!;
	HttpClient browser = null!;

	public async Task InitializeAsync()
	{
		oauthServer = await FakeOAuthServer.StartAsync();
		proxy = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
			.UseSetting("ConnectionStrings:Proxy", $"Data Source={databasePath}")
			.UseSetting("Proxy:PublicUrl", PublicUrl)
			.UseSetting("Proxy:AllowInsecureOAuthEndpoints", "true")
			.UseSetting("Keycloak:AuthServerUrl", "https://keycloak.test/")
			.UseSetting("Keycloak:Realm", "test"));
		browser = Browser();
	}

	public async Task DisposeAsync()
	{
		await proxy.DisposeAsync();
		await oauthServer.DisposeAsync();
		Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
		foreach (var file in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(databasePath) + "*"))
			File.Delete(file);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)] // Falls back to the well-known metadata URL
	public async Task SignsInWithPreRegisteredClient(bool resourceMetadataInChallenge)
	{
		oauthServer.SendsResourceMetadataInChallenge = resourceMetadataInChallenge;
		var id = await AddMcpAsync(clientId: "proxy-client", clientSecret: "s3cret");

		var authorization = await AuthorizeAsync(id);
		Assert.Equal($"{oauthServer.Issuer}/authorize", authorization.Url);
		Assert.Equal("proxy-client", authorization.Query["client_id"]);
		Assert.Equal($"{PublicUrl}/api/oauth/callback", authorization.Query["redirect_uri"]);
		Assert.Equal("S256", authorization.Query["code_challenge_method"]);
		Assert.Equal(oauthServer.McpUrl, authorization.Query["resource"]);
		Assert.Equal(resourceMetadataInChallenge ? "mcp:read offline_access" : "mcp:read mcp:write offline_access", authorization.Query["scope"]);

		Assert.Equal("/mcps", await CallbackAsync($"code=the-code&state={authorization.Query["state"]}&iss={oauthServer.Issuer}"));
		Assert.Equal($"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("proxy-client:s3cret"))}", oauthServer.LastTokenAuthorization);
		Assert.Equal(oauthServer.McpUrl, oauthServer.LastTokenRequest!["resource"]);

		var mcp = await GetMcpAsync(id);
		Assert.True(mcp.Authenticated);
		Assert.Equal("access-1", mcp.BearerToken);
		Assert.Equal("refresh-1", mcp.OAuth.RefreshToken);
		Assert.Equal(oauthServer.Issuer, mcp.OAuth.Issuer);
		Assert.Equal(DateTimeKind.Utc, mcp.OAuth.AccessTokenExpiresAt!.Value.Kind);
		Assert.InRange(mcp.OAuth.AccessTokenExpiresAt.Value, DateTime.UtcNow.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
	}

	[Fact]
	public async Task UsesClientMetadataDocumentWithoutClientId()
	{
		oauthServer.SupportsClientMetadataDocument = true;
		var id = await AddMcpAsync();

		var authorization = await AuthorizeAsync(id);
		Assert.Equal($"{PublicUrl}/api/oauth/client-metadata.json", authorization.Query["client_id"]);

		Assert.Equal("/mcps", await CallbackAsync($"code=the-code&state={authorization.Query["state"]}&iss={oauthServer.Issuer}"));
		Assert.Null(oauthServer.LastTokenAuthorization);
		Assert.Equal($"{PublicUrl}/api/oauth/client-metadata.json", oauthServer.LastTokenRequest!["client_id"]);
		Assert.True((await GetMcpAsync(id)).Authenticated);
	}

	[Fact]
	public async Task ServesClientMetadataDocument()
	{
		var document = await browser.GetFromJsonAsync<Dictionary<string, object>>("/api/oauth/client-metadata.json");
		Assert.Equal($"{PublicUrl}/api/oauth/client-metadata.json", document!["client_id"].ToString());
		Assert.Equal("none", document["token_endpoint_auth_method"].ToString());
	}

	[Fact]
	public async Task NeedsClientIdWithoutClientMetadataDocumentSupport() =>
		Assert.Contains("pre-registered client ID", await AuthorizeErrorAsync(await AddMcpAsync()));

	[Fact]
	public async Task RefusesAuthorizationServerWithoutS256()
	{
		oauthServer.SupportsS256 = false;
		Assert.Contains("PKCE", await AuthorizeErrorAsync(await AddMcpAsync(clientId: "proxy-client")));
	}

	[Fact]
	public async Task RefusesInsecureEndpointsByDefault()
	{
		await using var secureProxy = proxy.WithWebHostBuilder(host => host.UseSetting("Proxy:AllowInsecureOAuthEndpoints", "false"));
		browser = secureProxy.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri(PublicUrl) });
		Assert.Contains("Only https:// addresses are allowed", await AuthorizeErrorAsync(await AddMcpAsync(clientId: "proxy-client")));
	}

	[Fact]
	public async Task RejectsCallbackInAnotherBrowser()
	{
		var authorization = await AuthorizeAsync(await AddMcpAsync(clientId: "proxy-client"));
		browser = Browser();
		Assert.Contains("another browser", await CallbackAsync($"code=the-code&state={authorization.Query["state"]}&iss={oauthServer.Issuer}"));
	}

	[Fact]
	public async Task RejectsResponseFromAnotherIssuer()
	{
		var authorization = await AuthorizeAsync(await AddMcpAsync(clientId: "proxy-client"));
		Assert.Contains("didn't come from", await CallbackAsync($"code=the-code&state={authorization.Query["state"]}&iss=https://evil.example.com"));
	}

	[Fact]
	public async Task ShowsAuthorizationServerError()
	{
		var authorization = await AuthorizeAsync(await AddMcpAsync(clientId: "proxy-client"));
		var location = await CallbackAsync($"error=access_denied&error_description=Not+today&state={authorization.Query["state"]}&iss={oauthServer.Issuer}");
		Assert.Contains("Not today", location);
	}

	[Fact]
	public async Task RefreshesTokenAboutToExpire()
	{
		oauthServer.ExpiresIn = 30;
		var id = await SignInAsync();

		Assert.Equal("access-2", await GetBearerTokenAsync(id));
		Assert.Equal("refresh_token", oauthServer.LastTokenRequest!["grant_type"]);
		Assert.Equal(oauthServer.McpUrl, oauthServer.LastTokenRequest["resource"]);
		Assert.Equal("refresh-2", (await GetMcpAsync(id)).OAuth.RefreshToken);
	}

	[Fact]
	public async Task NeedsSignInAgainWhenRefreshIsRejected()
	{
		oauthServer.ExpiresIn = 30;
		var id = await SignInAsync();
		oauthServer.ValidRefreshTokens.Clear();

		Assert.Null(await GetBearerTokenAsync(id));
		Assert.False((await GetMcpAsync(id)).Authenticated);
	}

	[Fact]
	public async Task KeepsTokenThatIsNotAboutToExpire()
	{
		var id = await SignInAsync();
		Assert.Equal("access-1", await GetBearerTokenAsync(id));
	}

	HttpClient Browser() => proxy.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri(PublicUrl) });

	// Straight into the database: the API only accepts https MCP URLs, and the fake server is http
	async Task<int> AddMcpAsync(string? clientId = null, string? clientSecret = null)
	{
		using var scope = proxy.Services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<ProxyDbContext>();
		var mcp = new Mcp
		{
			Name = "Test",
			Type = "http",
			Url = oauthServer.McpUrl,
			Authentication = McpAuthentication.OAuth,
			OAuth = new McpOAuth { ClientId = clientId, ClientSecret = clientSecret },
		};
		db.Mcps.Add(mcp);
		await db.SaveChangesAsync();
		return mcp.Id;
	}

	async Task<int> SignInAsync()
	{
		var id = await AddMcpAsync(clientId: "proxy-client");
		var authorization = await AuthorizeAsync(id);
		Assert.Equal("/mcps", await CallbackAsync($"code=the-code&state={authorization.Query["state"]}&iss={oauthServer.Issuer}"));
		return id;
	}

	async Task<(string Url, Dictionary<string, string> Query)> AuthorizeAsync(int id)
	{
		var location = await RedirectLocationAsync($"/api/mcps/{id}/authorize");
		var query = QueryHelpers.ParseQuery(new Uri(location).Query).ToDictionary(p => p.Key, p => p.Value.ToString());
		oauthServer.CodeChallenge = query["code_challenge"];
		return (location.Split('?')[0], query);
	}

	async Task<string> AuthorizeErrorAsync(int id) => await RedirectLocationAsync($"/api/mcps/{id}/authorize");

	Task<string> CallbackAsync(string query) => RedirectLocationAsync($"/api/oauth/callback?{query}");

	async Task<string> RedirectLocationAsync(string url)
	{
		using var response = await browser.GetAsync(url);
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		return Uri.UnescapeDataString(response.Headers.Location!.OriginalString);
	}

	async Task<Mcp> GetMcpAsync(int id)
	{
		using var scope = proxy.Services.CreateScope();
		return await scope.ServiceProvider.GetRequiredService<ProxyDbContext>().Mcps.AsNoTracking().SingleAsync(m => m.Id == id);
	}

	async Task<string?> GetBearerTokenAsync(int id)
	{
		using var scope = proxy.Services.CreateScope();
		return await scope.ServiceProvider.GetRequiredService<McpTokenService>().GetBearerTokenAsync(id, CancellationToken.None);
	}
}
