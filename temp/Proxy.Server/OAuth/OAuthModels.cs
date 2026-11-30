using System.Text.Json;

namespace Proxy.Server.OAuth;

// OAuth wire formats, all snake_case (see OAuthJson). Parameters without a default are required.

// RFC 9728
public record ProtectedResourceMetadata(string Resource, List<string>? AuthorizationServers = null, List<string>? ScopesSupported = null);

// RFC 8414 / OpenID Connect Discovery, only the fields the flow uses
public record AuthorizationServerMetadata(
	string Issuer,
	string AuthorizationEndpoint,
	string TokenEndpoint,
	List<string>? CodeChallengeMethodsSupported = null,
	List<string>? ScopesSupported = null,
	bool ClientIdMetadataDocumentSupported = false,
	bool AuthorizationResponseIssParameterSupported = false);

// RFC 6749 §5.1
public record TokenResponse(string AccessToken, string TokenType, int? ExpiresIn = null, string? RefreshToken = null, string? Scope = null);

// RFC 6749 §5.2
public record TokenErrorResponse(string Error, string? ErrorDescription = null);

// Served at ProxyOptions.ClientMetadataUrl (OAuth Client ID Metadata Document)
public record ClientMetadataDocument(
	string ClientId,
	string ClientName,
	List<string> RedirectUris,
	List<string> GrantTypes,
	List<string> ResponseTypes,
	string TokenEndpointAuthMethod);

public static class OAuthJson
{
	// Missing required fields fail to parse rather than coming back null
	public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
	{
		PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
		RespectNullableAnnotations = true,
		RespectRequiredConstructorParameters = true,
	};
}
