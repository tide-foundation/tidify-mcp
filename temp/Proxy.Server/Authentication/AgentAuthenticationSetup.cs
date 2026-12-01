using Keycloak.AuthServices.Authentication;
using Keycloak.AuthServices.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore.Authentication;

namespace Proxy.Server.Authentication;

// Agents (Claude, Codex...) sign in to Keycloak and call /mcp/{name} with its bearer token. Without one they get a 401
// whose WWW-Authenticate points at /.well-known/oauth-protected-resource/mcp/{name}, which tells them where Keycloak is.
public static class AgentAuthenticationSetup
{
	public static IServiceCollection AddAgentAuthentication(this IServiceCollection services, IConfiguration configuration)
	{
		var authentication = services.AddAuthentication(options =>
		{
			options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
			options.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
		});
		// Validates the token's issuer, signature, lifetime and audience against the "Keycloak" section
		authentication.AddKeycloakWebApi(configuration);
		authentication.AddMcp();

		// Keycloak's realm roles become role claims, for User.IsInRole
		services.AddKeycloakAuthorization(options => options.EnableRolesMapping = RolesClaimTransformationSource.Realm);

		// Keycloak.AuthServices keys its options by scheme. Fail at startup, not on the first request.
		services.AddOptions<KeycloakAuthenticationOptions>(JwtBearerDefaults.AuthenticationScheme)
			.Validate(keycloak => !string.IsNullOrWhiteSpace(keycloak.AuthServerUrl) && !string.IsNullOrWhiteSpace(keycloak.Realm),
				"Set Keycloak:AuthServerUrl and Keycloak:Realm.")
			.ValidateOnStart();

		// Resource is left out, so the handler fills it in from each request: one protected resource per MCP
		services.AddOptions<McpAuthenticationOptions>(McpAuthenticationDefaults.AuthenticationScheme)
			.Configure<IOptionsMonitor<KeycloakAuthenticationOptions>>((mcp, keycloak) => mcp.ResourceMetadata = new()
			{
				Resource = null!,
				AuthorizationServers = { keycloak.Get(JwtBearerDefaults.AuthenticationScheme).KeycloakUrlRealm.TrimEnd('/') },
				BearerMethodsSupported = ["header"],
			});

		return services;
	}
}
