using System.ComponentModel.DataAnnotations;
using Proxy.Server.Data;

namespace Proxy.Server.Controllers;

// What the UI gets back for an MCP: never the bearer token or header values, which are secrets
public record McpResponse(
	int Id,
	string Name,
	string Type,
	string Url,
	List<string> RequiredRoles,
	// No sign-in state is stored yet, so for now this means "has a bearer token"
	bool Authenticated,
	DateTime UpdatedAt)
{
	public static McpResponse From(Mcp mcp) => new(
		mcp.Id, mcp.Name, mcp.Type, mcp.Url, mcp.RequiredRoles, mcp.BearerToken is not null, mcp.UpdatedAt);
}

public class AddMcpRequest
{
	[Required, MaxLength(200)]
	public required string Name { get; init; }

	[Required, MaxLength(50)]
	public required string Type { get; init; }

	// Must also be https: checked in McpsController
	[Required, Url, MaxLength(2048)]
	public required string Url { get; init; }

	public string? BearerToken { get; init; }

	[MaxLength(McpsController.MaxHeaders, ErrorMessage = "An MCP can have at most {1} headers.")]
	public List<McpHeaderRequest> Headers { get; init; } = [];

	public List<string> RequiredRoles { get; init; } = [];
}

public class McpHeaderRequest
{
	[Required, MaxLength(200)]
	public required string Key { get; init; }

	[Required]
	public required string Value { get; init; }
}
