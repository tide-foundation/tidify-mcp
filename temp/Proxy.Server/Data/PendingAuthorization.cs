namespace Proxy.Server.Data;

// A sign-in waiting for the authorization server to send the browser back to the callback
public class PendingAuthorization
{
	public required string State { get; init; }
	public int McpId { get; init; }
	public required string CodeVerifier { get; init; }
	public required string Issuer { get; init; }
	public required string TokenEndpoint { get; init; }
	public required string Resource { get; init; }
	public string? Scope { get; init; }
	// The authorization server promised to send iss back on the callback (RFC 9207)
	public bool RequireIss { get; init; }
	public DateTime CreatedAt { get; init; }
}
