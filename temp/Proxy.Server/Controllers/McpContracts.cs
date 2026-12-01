using System.ComponentModel.DataAnnotations;
using Proxy.Server.Data;

namespace Proxy.Server.Controllers;

// What the UI gets back for an MCP: never tokens, secrets or header values
public record McpResponse(
	int Id,
	string Name,
	string Type,
	string Url,
	McpAuthentication Authentication,
	bool Authenticated,
	List<string> RequiredRoles,
	DateTime UpdatedAt)
{
	public static McpResponse From(Mcp mcp) => new(
		mcp.Id, mcp.Name, mcp.Type, mcp.Url, mcp.Authentication, mcp.Authenticated, mcp.RequiredRoles, mcp.UpdatedAt);
}

public class AddMcpRequest : IValidatableObject
{
	[Required, MaxLength(200)]
	public required string Name { get; init; }

	[Required, MaxLength(50)]
	public required string Type { get; init; }

	[Required, Url, MaxLength(2048)]
	public required string Url { get; init; }

	public McpAuthentication Authentication { get; init; }

	// Pre-registered OAuth client credentials, for authorization servers without client metadata document support
	[MaxLength(500)]
	public string? OAuthClientId { get; init; }

	public string? OAuthClientSecret { get; init; }

	[MaxLength(ManageMcpsController.MaxHeaders, ErrorMessage = "An MCP can have at most {1} headers.")]
	public List<McpHeaderRequest> Headers { get; init; } = [];

	public List<string> RequiredRoles { get; init; } = [];

	public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
	{
		if (!Uri.TryCreate(Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
			yield return new("The URL must be an absolute https:// address.", [nameof(Url)]);
		if (OAuthClientId is not null && Authentication != McpAuthentication.OAuth)
			yield return new("A client ID only applies to MCPs that use OAuth.", [nameof(OAuthClientId)]);
		if (OAuthClientSecret is not null && OAuthClientId is null)
			yield return new("A client secret needs a client ID.", [nameof(OAuthClientSecret)]);
	}
}

public class McpHeaderRequest
{
	[Required, MaxLength(200)]
	public required string Key { get; init; }

	[Required]
	public required string Value { get; init; }
}
