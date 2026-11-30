using Microsoft.Extensions.Options;

namespace Proxy.Server.OAuth;

public static class OAuthSetup
{
	public static IServiceCollection AddMcpOAuth(this IServiceCollection services)
	{
		services.AddSingleton(TimeProvider.System);
		services.AddScoped<AuthorizationServerDiscovery>();
		services.AddScoped<TokenClient>();
		services.AddScoped<McpAuthorizationFlow>();
		services.AddScoped<McpTokenService>();

		services.AddHttpClient<OAuthHttpClient>(http =>
			{
				http.Timeout = TimeSpan.FromSeconds(15);
				http.MaxResponseContentBufferSize = 1024 * 1024;
			})
			.ConfigurePrimaryHttpMessageHandler(services => new SocketsHttpHandler
			{
				// A redirect could lead anywhere, so none are followed
				AllowAutoRedirect = false,
				ConnectCallback = AllowInsecure(services) ? null : OAuthHttpClient.ConnectToPublicAddressAsync,
			})
			.ConfigureAdditionalHttpMessageHandlers((handlers, services) =>
			{
				if (!AllowInsecure(services))
					handlers.Add(new HttpsOnlyHandler());
			});
		return services;
	}

	static bool AllowInsecure(IServiceProvider services) =>
		services.GetRequiredService<IOptions<ProxyOptions>>().Value.AllowInsecureOAuthEndpoints;

	class HttpsOnlyHandler : DelegatingHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			request.RequestUri?.Scheme == Uri.UriSchemeHttps
				? base.SendAsync(request, cancellationToken)
				: throw new HttpRequestException("Only https:// addresses are allowed.");
	}
}
