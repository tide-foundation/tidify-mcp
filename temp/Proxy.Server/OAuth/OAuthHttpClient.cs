using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Proxy.Server.OAuth;

// Every outbound call of the OAuth flow goes through here. The URLs come from MCP servers' metadata, so unless
// ProxyOptions.AllowInsecureOAuthEndpoints is set, only https and public addresses are reachable (see OAuthSetup).
public class OAuthHttpClient(HttpClient http)
{
	public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		try
		{
			return await http.SendAsync(request, cancellationToken);
		}
		catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
		{
			throw new OAuthException($"Couldn't reach {request.RequestUri}: {(e.InnerException ?? e).Message}");
		}
	}

	// Null when the document isn't there, so discovery can try the next well-known URL
	public async Task<T?> GetJsonAsync<T>(Uri url, CancellationToken cancellationToken) where T : class
	{
		using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url), cancellationToken);
		return response.IsSuccessStatusCode ? await ReadJsonAsync<T>(response, cancellationToken) : null;
	}

	public static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
	{
		try
		{
			return await response.Content.ReadFromJsonAsync<T>(OAuthJson.Options, cancellationToken)
				?? throw new JsonException("The response was empty.");
		}
		catch (JsonException e)
		{
			throw new OAuthException($"{response.RequestMessage?.RequestUri} returned an invalid response: {e.Message}");
		}
	}

	// Connects only if every address the host resolves to is public, so metadata can't point the server at internal machines
	internal static async ValueTask<Stream> ConnectToPublicAddressAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
	{
		var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
		if (addresses.Length == 0 || !addresses.All(IsPublic))
			throw new OAuthException($"{context.DnsEndPoint.Host} isn't a public address.");

		var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
		try
		{
			await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
			return new NetworkStream(socket, ownsSocket: true);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}

	static readonly IPNetwork[] NonPublicNetworks = new[]
	{
		"0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12", "192.168.0.0/16",
		"224.0.0.0/3", "::/128", "::1/128", "fc00::/7", "fe80::/10", "ff00::/8",
	}.Select(IPNetwork.Parse).ToArray();

	static bool IsPublic(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
			address = address.MapToIPv4();
		return !NonPublicNetworks.Any(network => network.Contains(address));
	}
}
