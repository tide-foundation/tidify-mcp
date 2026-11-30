namespace Proxy.Server.OAuth;

// A sign-in failure whose message is shown to the user
public class OAuthException(string message) : Exception(message);

// An error response from a token endpoint, e.g. "invalid_grant" when a refresh token is no longer valid
public class TokenEndpointException(string error, string? description)
	: OAuthException($"The authorization server rejected the token request: {description ?? error}")
{
	public string Error { get; } = error;
}
