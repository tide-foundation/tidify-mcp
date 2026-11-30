using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proxy.Server.Data;

namespace Proxy.Server.Controllers;

[ApiController]
[Route("api/mcps")]
public class McpsController(ProxyDbContext db) : ControllerBase
{
	public const int MaxHeaders = 4;

	[HttpGet]
	public async Task<List<McpResponse>> List(CancellationToken cancellationToken)
	{
		var mcps = await db.Mcps.AsNoTracking().OrderBy(mcp => mcp.Id).ToListAsync(cancellationToken);
		return mcps.Select(McpResponse.From).ToList();
	}

	[HttpPost]
	public async Task<ActionResult<McpResponse>> Add(AddMcpRequest request, CancellationToken cancellationToken)
	{
		if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
			ModelState.AddModelError(nameof(request.Url), "The URL must be an absolute https:// address.");
		if (!ModelState.IsValid)
			return ValidationProblem(ModelState);

		var mcp = new Mcp
		{
			Name = request.Name.Trim(),
			Type = request.Type.Trim(),
			Url = request.Url.Trim(),
			BearerToken = string.IsNullOrWhiteSpace(request.BearerToken) ? null : request.BearerToken,
			Headers = request.Headers.Select(header => new McpHeader { Key = header.Key.Trim(), Value = header.Value }).ToList(),
			RequiredRoles = CleanRoles(request.RequiredRoles),
		};
		db.Mcps.Add(mcp);
		await db.SaveChangesAsync(cancellationToken);
		return CreatedAtAction(nameof(List), McpResponse.From(mcp));
	}

	// Replaces the roles a user needs to access this MCP
	[HttpPut("{id:int}/required-roles")]
	public async Task<ActionResult<McpResponse>> SetRequiredRoles(int id, List<string> requiredRoles, CancellationToken cancellationToken)
	{
		var mcp = await db.Mcps.FindAsync([id], cancellationToken);
		if (mcp is null)
			return NotFound();

		mcp.RequiredRoles = CleanRoles(requiredRoles);
		await db.SaveChangesAsync(cancellationToken);
		return McpResponse.From(mcp);
	}

	static List<string> CleanRoles(IEnumerable<string> roles) =>
		roles.Select(role => role.Trim()).Where(role => role.Length > 0).Distinct().ToList();
}
