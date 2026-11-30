using System.Text.Json.Serialization;

namespace Proxy.Server.Data;

// An MCP server the proxy forwards to
public class Mcp
{
	public int Id { get; set; }
	public required string Name { get; set; }
	public required string Type { get; set; }
	public required string Url { get; set; }
	public McpAuthentication Authentication { get; set; }
	// Roles a user needs to access this MCP, stored as a JSON array
	public List<string> RequiredRoles { get; set; } = [];
	// Sent as "Authorization: Bearer" to this MCP. With OAuth it's the access token, kept fresh by McpTokenService.
	public string? BearerToken { get; set; }
	// Sent with every request to this MCP, stored as a JSON array
	public List<McpHeader> Headers { get; set; } = [];
	// Stored in OAuth_* columns
	public McpOAuth OAuth { get; set; } = new();
	// Set by ProxyDbContext on every save
	public DateTime UpdatedAt { get; set; }

	public bool Authenticated => Authentication == McpAuthentication.None || BearerToken is not null;

	public void SetTokens(string accessToken, string? refreshToken, DateTime? expiresAt, string? scope)
	{
		BearerToken = accessToken;
		// Authorization servers may keep the same refresh token and not send it again
		OAuth.RefreshToken = refreshToken ?? OAuth.RefreshToken;
		OAuth.AccessTokenExpiresAt = expiresAt;
		OAuth.Scope = scope ?? OAuth.Scope;
	}

	// Back to "Needs Auth"
	public void ClearTokens()
	{
		BearerToken = null;
		OAuth.RefreshToken = null;
		OAuth.AccessTokenExpiresAt = null;
		OAuth.Scope = null;
	}
}

public enum McpAuthentication
{
	[JsonStringEnumMemberName("none")] None,
	[JsonStringEnumMemberName("oauth")] OAuth,
}

public class McpHeader
{
	public required string Key { get; set; }
	public required string Value { get; set; }
}

// Sign-in state for an MCP using OAuth
public class McpOAuth
{
	// Pre-registered client credentials. Without them the proxy's client metadata document URL is the client ID.
	public string? ClientId { get; set; }
	public string? ClientSecret { get; set; }
	// The authorization server the client ID and tokens belong to, recorded on sign-in
	public string? Issuer { get; set; }
	public string? TokenEndpoint { get; set; }
	// The RFC 8707 resource the tokens are for, as named by the MCP server's metadata
	public string? Resource { get; set; }
	public string? RefreshToken { get; set; }
	public DateTime? AccessTokenExpiresAt { get; set; }
	// Space-separated scopes the authorization server granted
	public string? Scope { get; set; }
}
