namespace Proxy.Server.Data;

// An MCP server the proxy forwards to
public class Mcp
{
	public int Id { get; set; }
	public required string Name { get; set; }
	public required string Type { get; set; }
	public required string Url { get; set; }
	// Roles a user needs to access this MCP, stored as a JSON array
	public List<string> RequiredRoles { get; set; } = [];
	// Stored as plain text
	public string? BearerToken { get; set; }
	// Sent with every request to this MCP, stored as a JSON array
	public List<McpHeader> Headers { get; set; } = [];
	// Set by ProxyDbContext on every save, always UTC
	public DateTime UpdatedAt { get; set; }
}

public class McpHeader
{
	public required string Key { get; set; }
	public required string Value { get; set; }
}
