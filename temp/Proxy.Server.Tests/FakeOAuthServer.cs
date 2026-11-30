using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Proxy.Server.Tests;

// A protected MCP server (POST /mcp) and its authorization server (/as) on a random loopback port
sealed class FakeOAuthServer : IAsyncDisposable
{
	readonly WebApplication app;
	int issued;

	public string BaseUrl => app.Urls.First();
	public string McpUrl => $"{BaseUrl}/mcp";
	public string Issuer => $"{BaseUrl}/as";

	public bool SendsResourceMetadataInChallenge { get; set; } = true;
	public bool SupportsS256 { get; set; } = true;
	public bool SupportsClientMetadataDocument { get; set; }
	public int ExpiresIn { get; set; } = 3600;
	// The code_challenge of the authorization request the code was issued for
	public string? CodeChallenge { get; set; }
	public HashSet<string> ValidRefreshTokens { get; } = [];
	public IFormCollection? LastTokenRequest { get; private set; }
	public string? LastTokenAuthorization { get; private set; }

	FakeOAuthServer()
	{
		var builder = WebApplication.CreateSlimBuilder();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		app = builder.Build();

		app.MapPost("/mcp", (HttpResponse response) =>
		{
			response.Headers.WWWAuthenticate = SendsResourceMetadataInChallenge
				? $"""Bearer resource_metadata="{BaseUrl}/.well-known/oauth-protected-resource/mcp", scope="mcp:read" """
				: "Bearer";
			return Results.Unauthorized();
		});
		app.MapGet("/.well-known/oauth-protected-resource/mcp", () => Results.Json(new
		{
			resource = McpUrl,
			authorization_servers = new[] { Issuer },
			scopes_supported = new[] { "mcp:read", "mcp:write" },
		}));
		app.MapGet("/.well-known/oauth-authorization-server/as", () => Results.Json(new
		{
			issuer = Issuer,
			authorization_endpoint = $"{Issuer}/authorize",
			token_endpoint = $"{Issuer}/token",
			code_challenge_methods_supported = SupportsS256 ? new[] { "S256" } : null,
			scopes_supported = new[] { "mcp:read", "offline_access" },
			client_id_metadata_document_supported = SupportsClientMetadataDocument,
			authorization_response_iss_parameter_supported = true,
		}));
		app.MapPost("/as/token", async (HttpRequest request) =>
		{
			LastTokenRequest = await request.ReadFormAsync();
			LastTokenAuthorization = request.Headers.Authorization;
			var valid = LastTokenRequest["grant_type"].ToString() switch
			{
				"authorization_code" => LastTokenRequest["code"] == "the-code" && Challenge(LastTokenRequest["code_verifier"]!) == CodeChallenge,
				"refresh_token" => ValidRefreshTokens.Remove(LastTokenRequest["refresh_token"]!),
				_ => false,
			};
			return valid ? Results.Json(IssueTokens()) : Results.Json(new { error = "invalid_grant" }, statusCode: 400);
		});
	}

	public static async Task<FakeOAuthServer> StartAsync()
	{
		var server = new FakeOAuthServer();
		await server.app.StartAsync();
		return server;
	}

	object IssueTokens()
	{
		issued++;
		ValidRefreshTokens.Add($"refresh-{issued}");
		return new { access_token = $"access-{issued}", token_type = "Bearer", expires_in = ExpiresIn, refresh_token = $"refresh-{issued}" };
	}

	static string Challenge(string verifier) => Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

	public ValueTask DisposeAsync() => app.DisposeAsync();
}
