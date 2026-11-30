using System.Net.Http.Headers;
using System.Text;
using Proxy.Server.Data;

namespace Proxy.Server.OAuth;

public record OAuthClientCredentials(string TokenEndpoint, string ClientId, string? ClientSecret)
{
	// The MCP's pre-registered credentials, else the proxy's client metadata document URL as a public client ID
	public static OAuthClientCredentials For(McpOAuth oauth, string tokenEndpoint, ProxyOptions options) =>
		oauth.ClientId is { } clientId
			? new(tokenEndpoint, clientId, oauth.ClientSecret)
			: new(tokenEndpoint, options.ClientMetadataUrl.AbsoluteUri, null);
}

// Calls an authorization server's token endpoint. Every request names the MCP server as the RFC 8707 resource.
public class TokenClient(OAuthHttpClient http)
{
	public Task<TokenResponse> ExchangeCodeAsync(
		OAuthClientCredentials client, string code, string codeVerifier, Uri redirectUri, string resource, CancellationToken cancellationToken) =>
		RequestAsync(client, new()
		{
			["grant_type"] = "authorization_code",
			["code"] = code,
			["code_verifier"] = codeVerifier,
			["redirect_uri"] = redirectUri.AbsoluteUri,
			["resource"] = resource,
		}, cancellationToken);

	public Task<TokenResponse> RefreshAsync(
		OAuthClientCredentials client, string refreshToken, string resource, CancellationToken cancellationToken) =>
		RequestAsync(client, new()
		{
			["grant_type"] = "refresh_token",
			["refresh_token"] = refreshToken,
			["resource"] = resource,
		}, cancellationToken);

	async Task<TokenResponse> RequestAsync(OAuthClientCredentials client, Dictionary<string, string> form, CancellationToken cancellationToken)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, client.TokenEndpoint);
		// A confidential client authenticates with HTTP Basic, which every authorization server must support (RFC 6749 §2.3.1)
		if (client.ClientSecret is { } secret)
			request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
				Encoding.UTF8.GetBytes($"{Uri.EscapeDataString(client.ClientId)}:{Uri.EscapeDataString(secret)}")));
		else
			form["client_id"] = client.ClientId;
		request.Content = new FormUrlEncodedContent(form);

		using var response = await http.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var error = await OAuthHttpClient.ReadJsonAsync<TokenErrorResponse>(response, cancellationToken);
			throw new TokenEndpointException(error.Error, error.ErrorDescription);
		}

		var tokens = await OAuthHttpClient.ReadJsonAsync<TokenResponse>(response, cancellationToken);
		if (!tokens.TokenType.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
			throw new OAuthException($"The authorization server issued a {tokens.TokenType} token, but MCP uses Bearer tokens.");
		return tokens;
	}
}

public static class TokenResponseExtensions
{
	public static void SetTokens(this Mcp mcp, TokenResponse tokens, DateTime now) =>
		mcp.SetTokens(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresIn is { } seconds ? now.AddSeconds(seconds) : null, tokens.Scope);
}
