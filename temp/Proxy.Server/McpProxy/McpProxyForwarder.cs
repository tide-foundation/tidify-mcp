using System.Net;
using Microsoft.AspNetCore.Http.Features;

namespace Proxy.Server.McpProxy;

/// <summary>
/// Forwards a request to the MCP server named by its host:
///   https://amb-tideprotocol-com.agentproxy.tideprotocol.com/mcp -> https://amb.tideprotocol.com/mcp
/// Program.cs maps it as an endpoint for every path on *.ProxyDomain, so ASP.NET authorization applies to it.
/// A singleton: one HttpClient and one rate limiter for every request.
/// </summary>
public class McpProxyForwarder(IConfiguration config)
{
	// Headers about this one connection (or meant for the proxy itself): not passed on in either direction.
	// Authorization is the agent's credential for the proxy, so it never reaches the MCP server. WWW-Authenticate is the
	// MCP server asking for its own sign-in, which the agent doesn't do.
	private static readonly HashSet<string> SkippableHeaders = new(StringComparer.OrdinalIgnoreCase)
	{
		"Host", "Connection", "Keep-Alive", "Transfer-Encoding", "TE", "Upgrade", "Proxy-Connection", "Proxy-Authorization",
		"Authorization", "WWW-Authenticate"
	};

	private readonly string proxyDomain = GetProxyDomain(config);

	// The --ProxyDomain argument, without surrounding spaces or dots
	public static string GetProxyDomain(IConfiguration config) => (config.GetValue<string>("ProxyDomain")
		?? throw new InvalidOperationException("Missing the proxy domain. Pass it as --ProxyDomain=<domain>"))
		.Trim()
		.Trim('.');

	// "amb-tideprotocol-com.agentproxy.tideprotocol.com" is proxied; "agentproxy.tideprotocol.com" itself isn't
	public static bool IsProxiedHost(string host, string proxyDomain)
		=> host.EndsWith("." + proxyDomain, StringComparison.OrdinalIgnoreCase);

	// A proxied host's MCP server: "amb-tideprotocol-com.agentproxy.tideprotocol.com" -> "amb.tideprotocol.com",
	// "my--server-com.agentproxy..." -> "my-server.com". "" when the flattened part has a "." (more than one label).
	// Not validated as a host name yet: InvokeAsync does that.
	public static string GetTargetDomain(string proxiedHost, string proxyDomain)
	{
		var flattenedTargetDomain = proxiedHost[..^(proxyDomain.Length + 1)];
		return flattenedTargetDomain.Contains('.') ? "" : flattenedTargetDomain.Replace("--", "\0").Replace('-', '.').Replace("\0", "-");
	}

	private readonly EnsureProxyAvailability availability = new(config);

	// One client for every server
	// No redirects, cookies or decompression, so the client gets the server's answer exactly as it was sent.
	private readonly HttpClient client = new(new SocketsHttpHandler
	{
		AllowAutoRedirect = false,
		UseCookies = false,
		AutomaticDecompression = DecompressionMethods.None,
		PooledConnectionLifetime = TimeSpan.FromMinutes(5), // picks up DNS changes
		ConnectTimeout = EnsureProxyAvailability.ConnectTimeout,
		ConnectCallback = EnsureProxyAvailability.ConnectToNonLoopback
	}) { Timeout = EnsureProxyAvailability.ResponseHeadersTimeout };

	public async Task ForwardAsync(HttpContext context)
	{
		// DEBUG: every request's headers (Authorization included, so tokens end up in the console) - remove when done
		Console.WriteLine($"{context.Request.Method} {context.Request.Host}{context.Request.Path}{context.Request.QueryString}");
		foreach (var (name, values) in context.Request.Headers)
			Console.WriteLine($"  {name}: {values}");

		// Routing only sends *.ProxyDomain here. The port the client used is the proxy's, not the server's.
		var cleanTargetDomain = GetTargetDomain(context.Request.Host.Host, proxyDomain);

		// The server name must be just a host, so it can't smuggle in a port, path, user info or another scheme.
		if (Uri.CheckHostName(cleanTargetDomain) != UriHostNameType.Dns
			|| !Uri.TryCreate($"https://{cleanTargetDomain}{context.Request.Path.ToUriComponent()}{context.Request.QueryString}", UriKind.Absolute, out var targetFullUri)
			|| !targetFullUri.Host.Equals(cleanTargetDomain, StringComparison.OrdinalIgnoreCase) || !targetFullUri.IsDefaultPort)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			await context.Response.WriteAsync($"An issue was encountered determining the mcp server domain.");
			return;
		}

		// Never forward to the proxy itself or another proxied host: the request would come back in from the server's own IP,
		// or chain hop after hop. TrimEnd, as "agentproxy-tideprotocol-com-" flattens to "agentproxy.tideprotocol.com.", the same host.
		var targetHost = targetFullUri.Host.TrimEnd('.');
		if (targetHost.Equals(proxyDomain, StringComparison.OrdinalIgnoreCase) || IsProxiedHost(targetHost, proxyDomain))
		{
			context.Response.StatusCode = StatusCodes.Status403Forbidden;
			await context.Response.WriteAsync("The proxy won't forward to itself.");
			return;
		}

		if (await availability.RejectOverRateLimit(context, targetFullUri.Host)) return;

		using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), targetFullUri);
		if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
			request.Content = new StreamContent(context.Request.Body);
		foreach (var (header, values) in context.Request.Headers)
		{
			if (SkippableHeaders.Contains(header)) continue;
			// Mcp-Session-Id, Accept... go on the request. Content-Type and Content-Length go on its body.
			if (!request.Headers.TryAddWithoutValidation(header, values.ToArray()))
				request.Content?.Headers.TryAddWithoutValidation(header, values.ToArray());
		}

		HttpResponseMessage response;
		try
		{
			// Returns as soon as the headers arrive, so an SSE body is streamed instead of waited for
			response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
		}
		catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
		{
			if (await availability.RejectSendFailure(context, error, targetFullUri.Host)) return;
			if (error is not HttpRequestException) throw; // the client went away: nothing to answer
			context.Response.StatusCode = StatusCodes.Status502BadGateway;
			await context.Response.WriteAsync($"Couldn't reach {targetFullUri.Host}: {error.Message}");
			return;
		}

		using (response)
		{
			context.Response.StatusCode = (int)response.StatusCode;
			HandleResponseHeaders(context, response);
			await StreamBody(context, response);
		}
	}

	// Mcp-Session-Id, Content-Type... all come back to the client, except the skippable ones
	private static void HandleResponseHeaders(HttpContext context, HttpResponseMessage response)
	{
		foreach (var (name, values) in response.Headers.Concat(response.Content.Headers))
		{
			if (SkippableHeaders.Contains(name)) continue;
			context.Response.Headers[name] = values.ToArray();
		}
	}

	// Sends each chunk to the client the moment it arrives, which is what SSE needs
	private static async Task StreamBody(HttpContext context, HttpResponseMessage response)
	{
		context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
		await using var body = await response.Content.ReadAsStreamAsync(context.RequestAborted);
		await EnsureProxyAvailability.CopyWithIdleTimeout(body, context);
	}
}
