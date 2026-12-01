using Microsoft.EntityFrameworkCore;
using Proxy.Server.Data;

namespace Proxy.Server.Services;

// Reads and changes the stored MCPs, so callers never touch ProxyDbContext directly
public class McpService(ProxyDbContext db)
{
	public Task<List<Mcp>> ListAsync(CancellationToken cancellationToken) =>
		db.Mcps.AsNoTracking().OrderBy(mcp => mcp.Id).ToListAsync(cancellationToken);

	// The oldest MCP with this exact name (names aren't unique), or null
	public Task<Mcp?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
		db.Mcps.AsNoTracking().OrderBy(mcp => mcp.Id).FirstOrDefaultAsync(mcp => mcp.Name == name, cancellationToken);

	public async Task<Mcp> AddAsync(Mcp mcp, CancellationToken cancellationToken)
	{
		mcp.RequiredRoles = CleanRoles(mcp.RequiredRoles);
		db.Mcps.Add(mcp);
		await db.SaveChangesAsync(cancellationToken);
		return mcp;
	}

	// Replaces the roles a user needs to access this MCP. Null when there's no such MCP.
	public async Task<Mcp?> SetRequiredRolesAsync(int id, IEnumerable<string> requiredRoles, CancellationToken cancellationToken)
	{
		var mcp = await db.Mcps.FindAsync([id], cancellationToken);
		if (mcp is null)
			return null;

		mcp.RequiredRoles = CleanRoles(requiredRoles);
		await db.SaveChangesAsync(cancellationToken);
		return mcp;
	}

	static List<string> CleanRoles(IEnumerable<string> roles) =>
		roles.Select(role => role.Trim()).Where(role => role.Length > 0).Distinct().ToList();
}
