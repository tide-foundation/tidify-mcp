using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace Proxy.Server.OAuth;

public record DiscoveredAuthorizationServer(AuthorizationServerMetadata Metadata, string Resource, IReadOnlyList<string> Scopes);

// Finds the authorization server protecting an MCP server (MCP authorization spec, "Authorization Server Discovery")
public partial class AuthorizationServerDiscovery(OAuthHttpClient http)
{
	public async Task<DiscoveredAuthorizationServer> DiscoverAsync(Uri mcpUrl, CancellationToken cancellationToken)
	{
		var challenge = await GetChallengeAsync(mcpUrl, cancellationToken);
		var resource = await GetProtectedResourceMetadataAsync(mcpUrl, challenge, cancellationToken);
		var issuer = resource.AuthorizationServers?.FirstOrDefault()
			?? throw new OAuthException("The MCP server's metadata lists no authorization server.");
		var metadata = await GetAuthorizationServerMetadataAsync(issuer, cancellationToken);

		// The challenge's scopes are authoritative, else everything the MCP server supports
		var scopes = challenge.GetValueOrDefault("scope")?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
			?? resource.ScopesSupported?.ToArray()
			?? [];
		return new(metadata, resource.Resource, scopes);
	}

	// The parameters of the Bearer challenge an unauthenticated request gets, if any
	async Task<Dictionary<string, string>> GetChallengeAsync(Uri mcpUrl, CancellationToken cancellationToken)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, mcpUrl)
		{
			Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1, method = "ping" }),
		};
		request.Headers.Accept.ParseAdd("application/json, text/event-stream");

		using var response = await http.SendAsync(request, cancellationToken);
		var bearer = response.StatusCode == HttpStatusCode.Unauthorized
			? response.Headers.WwwAuthenticate.FirstOrDefault(h => h.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
			: null;
		return ParseChallengeParameters(bearer);
	}

	async Task<ProtectedResourceMetadata> GetProtectedResourceMetadataAsync(
		Uri mcpUrl, Dictionary<string, string> challenge, CancellationToken cancellationToken)
	{
		Uri[] candidates = challenge.TryGetValue("resource_metadata", out var url)
			? [new Uri(url)]
			: ProtectedResourceMetadataUrls(mcpUrl);

		foreach (var candidate in candidates)
		{
			if (await http.GetJsonAsync<ProtectedResourceMetadata>(candidate, cancellationToken) is not { } metadata)
				continue;
			if (!Covers(new Uri(metadata.Resource), mcpUrl))
				throw new OAuthException($"The MCP server's metadata is for {metadata.Resource}, not {mcpUrl}.");
			return metadata;
		}
		throw new OAuthException("Couldn't find the MCP server's OAuth metadata. It may not support OAuth sign-in.");
	}

	async Task<AuthorizationServerMetadata> GetAuthorizationServerMetadataAsync(string issuer, CancellationToken cancellationToken)
	{
		foreach (var candidate in AuthorizationServerMetadataUrls(new Uri(issuer)))
		{
			if (await http.GetJsonAsync<AuthorizationServerMetadata>(candidate, cancellationToken) is not { } metadata)
				continue;
			if (metadata.Issuer != issuer)
				throw new OAuthException($"The authorization server's metadata names {metadata.Issuer} as its issuer, not {issuer}.");
			if (metadata.CodeChallengeMethodsSupported?.Contains("S256") != true)
				throw new OAuthException($"The authorization server {issuer} doesn't support PKCE with S256, which MCP requires.");
			return metadata;
		}
		throw new OAuthException($"Couldn't find the metadata of the authorization server {issuer}.");
	}

	// The well-known URLs to try, in the order the spec gives
	static Uri[] ProtectedResourceMetadataUrls(Uri mcpUrl)
	{
		var (origin, path) = (mcpUrl.GetLeftPart(UriPartial.Authority), mcpUrl.AbsolutePath.TrimEnd('/'));
		string[] urls = path.Length > 0
			? [$"{origin}/.well-known/oauth-protected-resource{path}", $"{origin}/.well-known/oauth-protected-resource"]
			: [$"{origin}/.well-known/oauth-protected-resource"];
		return urls.Select(url => new Uri(url)).ToArray();
	}

	static Uri[] AuthorizationServerMetadataUrls(Uri issuer)
	{
		var (origin, path) = (issuer.GetLeftPart(UriPartial.Authority), issuer.AbsolutePath.TrimEnd('/'));
		string[] urls = path.Length > 0
			?
			[
				$"{origin}/.well-known/oauth-authorization-server{path}",
				$"{origin}/.well-known/openid-configuration{path}",
				$"{origin}{path}/.well-known/openid-configuration",
			]
			: [$"{origin}/.well-known/oauth-authorization-server", $"{origin}/.well-known/openid-configuration"];
		return urls.Select(url => new Uri(url)).ToArray();
	}

	// Whether metadata for resource applies to the MCP URL: same origin, and the MCP URL is at or under its path
	static bool Covers(Uri resource, Uri mcpUrl)
	{
		var resourcePath = resource.AbsolutePath.TrimEnd('/') + "/";
		return Uri.Compare(resource, mcpUrl, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0
			&& (mcpUrl.AbsolutePath.TrimEnd('/') + "/").StartsWith(resourcePath, StringComparison.Ordinal);
	}

	static Dictionary<string, string> ParseChallengeParameters(AuthenticationHeaderValue? challenge) =>
		ChallengeParameter().Matches(challenge?.Parameter ?? "")
			.ToDictionary(m => m.Groups["name"].Value, m => m.Groups["quoted"].Success ? m.Groups["quoted"].Value : m.Groups["token"].Value);

	[GeneratedRegex("""(?<name>[\w-]+)\s*=\s*(?:"(?<quoted>[^"]*)"|(?<token>[^\s,]+))""")]
	private static partial Regex ChallengeParameter();
}
