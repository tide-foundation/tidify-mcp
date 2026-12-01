namespace Proxy.Server;

// The "Proxy" settings section
public class ProxyOptions
{
	public const string Section = "Proxy";

	// Where browsers and authorization servers reach this server, e.g. https://proxy.example.com
	public Uri PublicUrl { get; init; } = null!;

	// Lets OAuth calls go to http:// and to loopback/private addresses, e.g. a local authorization server. Development only.
	public bool AllowInsecureOAuthEndpoints { get; init; }

	// The MCP forwarder serves <flattened server>.<ProxyDomain>, e.g. *.proxy.example.com
	public string ProxyDomain => PublicUrl.IdnHost;

	public Uri OAuthRedirectUri => new(BaseUrl, "api/oauth/callback");
	public Uri ClientMetadataUrl => new(BaseUrl, "api/oauth/client-metadata.json");

	// Redirect URIs must be https or localhost (MCP authorization spec)
	public bool IsValid => PublicUrl is { IsAbsoluteUri: true } url && (url.Scheme == Uri.UriSchemeHttps || url.IsLoopback);

	Uri BaseUrl => new(PublicUrl.AbsoluteUri.TrimEnd('/') + "/");
}
