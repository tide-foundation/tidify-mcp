using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Proxy.Server.OAuth;

namespace Proxy.Server.Controllers;

// The browser side of signing an MCP in. Both sign-in endpoints end by redirecting the browser back to the MCPs page.
[ApiController]
[Route("api")]
public class OAuthController(McpAuthorizationFlow flow, IOptions<ProxyOptions> options) : ControllerBase
{
	const string StateCookie = "mcp_oauth_state";
	const string CallbackPath = "/api/oauth/callback";

	// The "Needs Auth" button navigates here
	[HttpGet("mcps/{id:int}/authorize")]
	public async Task<IActionResult> Authorize(int id, CancellationToken cancellationToken)
	{
		try
		{
			var (authorizationUrl, state) = await flow.StartAsync(id, cancellationToken);
			Response.Cookies.Append(StateCookie, state, StateCookieOptions(McpAuthorizationFlow.PendingLifetime));
			return Redirect(authorizationUrl.AbsoluteUri);
		}
		catch (OAuthException e)
		{
			return BackToMcps(e.Message);
		}
	}

	// ProxyOptions.OAuthRedirectUri: the authorization server sends the browser here
	[HttpGet("oauth/callback")]
	public async Task<IActionResult> Callback([FromQuery] AuthorizationCallback callback, CancellationToken cancellationToken)
	{
		var browserState = Request.Cookies[StateCookie];
		Response.Cookies.Delete(StateCookie, StateCookieOptions(null));
		try
		{
			await flow.CompleteAsync(callback, browserState, cancellationToken);
			return BackToMcps(null);
		}
		catch (OAuthException e)
		{
			return BackToMcps(e.Message);
		}
	}

	// ProxyOptions.ClientMetadataUrl: the client ID used for authorization servers that support client metadata documents
	[HttpGet("oauth/client-metadata.json")]
	public IActionResult ClientMetadata() => new JsonResult(new ClientMetadataDocument(
		ClientId: options.Value.ClientMetadataUrl.AbsoluteUri,
		ClientName: "Proxy",
		RedirectUris: [options.Value.OAuthRedirectUri.AbsoluteUri],
		GrantTypes: ["authorization_code", "refresh_token"],
		ResponseTypes: ["code"],
		TokenEndpointAuthMethod: "none"), OAuthJson.Options);

	// What an authorization server must allow for a pre-registered client, e.g. Keycloak's "Valid redirect URIs"
	[HttpGet("oauth/client")]
	public OAuthClientResponse Client() => new(options.Value.OAuthRedirectUri.AbsoluteUri);

	// Lax, so the browser sends it on the authorization server's redirect back
	CookieOptions StateCookieOptions(TimeSpan? maxAge) => new()
	{
		HttpOnly = true,
		Secure = options.Value.PublicUrl.Scheme == Uri.UriSchemeHttps,
		SameSite = SameSiteMode.Lax,
		Path = CallbackPath,
		MaxAge = maxAge,
	};

	RedirectResult BackToMcps(string? error) =>
		Redirect(error is null ? "/mcps" : QueryHelpers.AddQueryString("/mcps", "authError", error));
}

public record OAuthClientResponse(string RedirectUri);
