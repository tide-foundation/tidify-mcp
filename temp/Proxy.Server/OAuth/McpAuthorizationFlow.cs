using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Proxy.Server.Data;

namespace Proxy.Server.OAuth;

// What the authorization server sends the browser back with (RFC 6749 §4.1.2, RFC 9207)
public record AuthorizationCallback(
	string? Code,
	string? State,
	string? Iss,
	string? Error,
	[FromQuery(Name = "error_description")] string? ErrorDescription);

// Signs an MCP in: the OAuth authorization code flow with PKCE, as the MCP authorization spec requires
public class McpAuthorizationFlow(
	ProxyDbContext db,
	AuthorizationServerDiscovery discovery,
	TokenClient tokens,
	IOptions<ProxyOptions> options,
	TimeProvider time)
{
	public static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(10);

	// Returns where to send the browser, and the state to bind to the browser until the callback
	public async Task<(Uri AuthorizationUrl, string State)> StartAsync(int mcpId, CancellationToken cancellationToken)
	{
		var mcp = await db.Mcps.FindAsync([mcpId], cancellationToken);
		if (mcp?.Authentication != McpAuthentication.OAuth)
			throw new OAuthException("This MCP doesn't use OAuth sign-in.");

		var server = await discovery.DiscoverAsync(new Uri(mcp.Url), cancellationToken);
		var metadata = server.Metadata;
		if (mcp.OAuth.ClientId is not null && mcp.OAuth.Issuer is { } issuer && issuer != metadata.Issuer)
			throw new OAuthException($"This MCP's client ID is registered with {issuer}, but the MCP server now uses {metadata.Issuer}.");
		if (mcp.OAuth.ClientId is null && !metadata.ClientIdMetadataDocumentSupported)
			throw new OAuthException($"The authorization server {metadata.Issuer} needs a pre-registered client ID. Add the MCP again with one.");

		var now = time.GetUtcNow().UtcDateTime;
		var pending = new PendingAuthorization
		{
			State = RandomToken(),
			McpId = mcp.Id,
			CodeVerifier = RandomToken(),
			Issuer = metadata.Issuer,
			TokenEndpoint = metadata.TokenEndpoint,
			Resource = server.Resource,
			Scope = Scope(server, mcp.OAuth),
			RequireIss = metadata.AuthorizationResponseIssParameterSupported,
			CreatedAt = now,
		};
		await db.PendingAuthorizations.Where(p => p.CreatedAt < now - PendingLifetime).ExecuteDeleteAsync(cancellationToken);
		db.PendingAuthorizations.Add(pending);
		await db.SaveChangesAsync(cancellationToken);

		var client = OAuthClientCredentials.For(mcp.OAuth, metadata.TokenEndpoint, options.Value);
		var url = QueryHelpers.AddQueryString(metadata.AuthorizationEndpoint, new Dictionary<string, string?>
		{
			["response_type"] = "code",
			["client_id"] = client.ClientId,
			["redirect_uri"] = options.Value.OAuthRedirectUri.AbsoluteUri,
			["code_challenge"] = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(pending.CodeVerifier))),
			["code_challenge_method"] = "S256",
			["state"] = pending.State,
			["scope"] = pending.Scope,
			["resource"] = pending.Resource,
		}.Where(parameter => parameter.Value is not null));
		return (new Uri(url), pending.State);
	}

	// browserState is the state bound to the browser by StartAsync: only the browser that started a sign-in can finish it
	public async Task CompleteAsync(AuthorizationCallback callback, string? browserState, CancellationToken cancellationToken)
	{
		var now = time.GetUtcNow().UtcDateTime;
		var pending = callback.State is null ? null : await db.PendingAuthorizations.FindAsync([callback.State], cancellationToken);
		if (pending is null || browserState != callback.State || pending.CreatedAt < now - PendingLifetime)
			throw new OAuthException("This sign-in expired or was started in another browser. Try again.");
		// Single use, even if the rest fails
		db.PendingAuthorizations.Remove(pending);
		await db.SaveChangesAsync(cancellationToken);

		// RFC 9207: a mismatched response may come from another authorization server, so not even its error is shown
		if (callback.Iss is null ? pending.RequireIss : callback.Iss != pending.Issuer)
			throw new OAuthException("The sign-in response didn't come from the MCP's authorization server.");
		if (callback.Error is not null)
			throw new OAuthException($"The authorization server didn't sign you in: {callback.ErrorDescription ?? callback.Error}");
		if (callback.Code is null)
			throw new OAuthException("The authorization server sent no authorization code.");

		var mcp = await db.Mcps.FindAsync([pending.McpId], cancellationToken)
			?? throw new OAuthException("The MCP was deleted during sign-in.");
		var client = OAuthClientCredentials.For(mcp.OAuth, pending.TokenEndpoint, options.Value);
		var response = await tokens.ExchangeCodeAsync(
			client, callback.Code, pending.CodeVerifier, options.Value.OAuthRedirectUri, pending.Resource, cancellationToken);

		mcp.ClearTokens();
		mcp.OAuth.Issuer = pending.Issuer;
		mcp.OAuth.TokenEndpoint = pending.TokenEndpoint;
		mcp.OAuth.Resource = pending.Resource;
		mcp.SetTokens(response with { Scope = response.Scope ?? pending.Scope }, now);
		await db.SaveChangesAsync(cancellationToken);
	}

	// What the MCP server asks for, plus what was granted before (when signing in again), plus offline_access for a refresh token
	static string? Scope(DiscoveredAuthorizationServer server, McpOAuth oauth)
	{
		var scopes = server.Scopes.Union(oauth.Scope?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? []);
		if (server.Metadata.ScopesSupported?.Contains("offline_access") == true)
			scopes = scopes.Union(["offline_access"]);
		return string.Join(' ', scopes) is { Length: > 0 } scope ? scope : null;
	}

	static string RandomToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
