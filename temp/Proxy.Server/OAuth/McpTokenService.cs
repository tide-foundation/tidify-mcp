using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Proxy.Server.Data;

namespace Proxy.Server.OAuth;

// Hands out the bearer token to send to an MCP, refreshing an OAuth access token shortly before it expires.
// Uses its own DbContext, so it always reads the current tokens and never saves the caller's unrelated changes.
public class McpTokenService(
	IDbContextFactory<ProxyDbContext> dbFactory, TokenClient tokens, IOptions<ProxyOptions> options, TimeProvider time)
{
	static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);

	// One refresh at a time per MCP: a rotated refresh token can only be spent once
	static readonly ConcurrentDictionary<int, SemaphoreSlim> RefreshLocks = new();

	// Null when the MCP needs signing in (again)
	public async Task<string?> GetBearerTokenAsync(int mcpId, CancellationToken cancellationToken)
	{
		var refreshLock = RefreshLocks.GetOrAdd(mcpId, _ => new SemaphoreSlim(1, 1));
		await refreshLock.WaitAsync(cancellationToken);
		try
		{
			await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
			var mcp = await db.Mcps.FindAsync([mcpId], cancellationToken);
			if (mcp is null)
				return null;

			var now = time.GetUtcNow().UtcDateTime;
			if (mcp.OAuth.AccessTokenExpiresAt is not { } expiresAt || expiresAt - RefreshMargin > now)
				return mcp.BearerToken;

			await RefreshAsync(mcp, now, cancellationToken);
			await db.SaveChangesAsync(cancellationToken);
			return mcp.BearerToken;
		}
		finally
		{
			refreshLock.Release();
		}
	}

	async Task RefreshAsync(Mcp mcp, DateTime now, CancellationToken cancellationToken)
	{
		if (mcp.OAuth is not { RefreshToken: { } refreshToken, TokenEndpoint: { } tokenEndpoint, Resource: { } resource })
		{
			mcp.ClearTokens();
			return;
		}

		try
		{
			var client = OAuthClientCredentials.For(mcp.OAuth, tokenEndpoint, options.Value);
			mcp.SetTokens(await tokens.RefreshAsync(client, refreshToken, resource, cancellationToken), now);
		}
		catch (TokenEndpointException e) when (e.Error == "invalid_grant")
		{
			// Revoked or expired: the user has to sign in again
			mcp.ClearTokens();
		}
	}
}
