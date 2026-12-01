using Microsoft.AspNetCore.Mvc;
using Proxy.Server.Data;
using Proxy.Server.Services;

namespace Proxy.Server.Controllers;

[ApiController]
[Route("api/mcps")]
public class ManageMcpsController(McpService mcps) : ControllerBase
{
	public const int MaxHeaders = 4;

	[HttpGet]
	public async Task<List<McpResponse>> List(CancellationToken cancellationToken) =>
		(await mcps.ListAsync(cancellationToken)).Select(McpResponse.From).ToList();

	[HttpPost]
	public async Task<ActionResult<McpResponse>> Add(AddMcpRequest request, CancellationToken cancellationToken)
	{
		var mcp = await mcps.AddAsync(new Mcp
		{
			Name = request.Name.Trim(),
			Type = request.Type.Trim(),
			Url = request.Url.Trim(),
			Authentication = request.Authentication,
			OAuth = new McpOAuth { ClientId = request.OAuthClientId?.Trim(), ClientSecret = request.OAuthClientSecret },
			Headers = request.Headers.Select(header => new McpHeader { Key = header.Key.Trim(), Value = header.Value }).ToList(),
			RequiredRoles = request.RequiredRoles,
		}, cancellationToken);
		return CreatedAtAction(nameof(List), McpResponse.From(mcp));
	}

	// Replaces the roles a user needs to access this MCP
	[HttpPut("{id:int}/required-roles")]
	public async Task<ActionResult<McpResponse>> SetRequiredRoles(int id, List<string> requiredRoles, CancellationToken cancellationToken) =>
		await mcps.SetRequiredRolesAsync(id, requiredRoles, cancellationToken) is { } mcp ? McpResponse.From(mcp) : NotFound();
}
