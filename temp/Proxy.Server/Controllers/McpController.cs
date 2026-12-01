using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Proxy.Server.Data;
using Proxy.Server.OAuth;
using Proxy.Server.Services;

namespace Proxy.Server.Controllers;

[ApiController]
//[Authorize]
[Route("mcp")]
public class McpController(McpService mcpService, McpTokenService tokenService, IHttpClientFactory httpClients) : ControllerBase
{
    public const string HttpClientName = "mcp";

    // The client headers an MCP server needs: what it accepts, its session, the protocol version, and where to resume a stream
    static readonly string[] ForwardedRequestHeaders = ["Accept", "Mcp-Session-Id", "MCP-Protocol-Version", "Last-Event-ID"];

    // Sends a JSON-RPC message to the MCP server
    [HttpPost("{server_name}")]
    public async Task<IActionResult> Post(string server_name, [FromBody] JsonElement body)
    {
        // ensure the body of this request is in JSON RPC format (a mcp request)
        if (!IsJsonRpc(body))
            return BadRequest();

        return await ForwardAsync(server_name, HttpMethod.Post, new StringContent(body.GetRawText(), Encoding.UTF8, "application/json"));
    }

    [HttpGet("{server_name}")]
    public Task<IActionResult> Get(string server_name) => ForwardAsync(server_name, HttpMethod.Get);

    [HttpDelete("{server_name}")]
    public Task<IActionResult> Delete(string server_name) => ForwardAsync(server_name, HttpMethod.Delete);

    async Task<IActionResult> ForwardAsync(string server_name, HttpMethod method, HttpContent? content = null)
    {
        // determine if this mcp server is registered
        var mcp = await mcpService.FindByNameAsync(server_name, HttpContext.RequestAborted);
        if (mcp is null)
            return NotFound($"No MCP server is named \"{server_name}\".");

        // determine if the authenticated user contains at least one of the 
        // required roles for the mcp server
        //if (!mcp.RequiredRoles.Any(User.IsInRole))
         //   return StatusCode(StatusCodes.Status403Forbidden);

        // construct a HttpRequestMessage with:
        // - the body of this request
        // - the MCP headers the client sent
        // - the headers configured for this mcp, replacing the client's
        // - the bearer token for this mcp, replacing both
        using var request = new HttpRequestMessage(method, mcp.Url) { Content = content };
        foreach (var name in ForwardedRequestHeaders)
            if (Request.Headers.TryGetValue(name, out var values))
                request.Headers.TryAddWithoutValidation(name, values.ToArray());
        foreach (var header in mcp.Headers)
        {
            // NonValidated, as Remove throws for body header names like Content-Type
            if (request.Headers.NonValidated.Contains(header.Key))
                request.Headers.Remove(header.Key);
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        // Null when the MCP doesn't use OAuth or isn't signed in
        if (await tokenService.GetBearerTokenAsync(mcp.Id, HttpContext.RequestAborted) is { } bearerToken)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
    
        // execute the request and return response
        // if the response has content regarding authentication (such as a 403 response) -> handle it in HandleAuthenticationError()
        HttpResponseMessage response;
        try
        {
            // Returns once the headers arrive, so an SSE body streams through instead of being waited for
            response = await httpClients.CreateClient(HttpClientName)
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, HttpContext.RequestAborted);
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
        catch (TaskCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout);
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return HandleAuthenticationError();

            Response.StatusCode = (int)response.StatusCode;
            Response.ContentType = response.Content.Headers.ContentType?.ToString();
            if (response.Headers.TryGetValues("Mcp-Session-Id", out var sessionId))
                Response.Headers["Mcp-Session-Id"] = sessionId.ToArray();
            HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            await response.Content.CopyToAsync(Response.Body, HttpContext.RequestAborted);
            return new EmptyResult();
        }
    }

    // The MCP server refused the proxy's credentials (missing, revoked or short of scope). That's for an admin to fix by
    // signing in again on the MCPs page, so the client gets a 502 rather than a 401/403 that would send it signing in itself.
    IActionResult HandleAuthenticationError() => StatusCode(StatusCodes.Status502BadGateway);

    // A JSON-RPC 2.0 request or notification ("method"), or a response to the server ("id" plus "result" or "error")
    static bool IsJsonRpc(JsonElement body) =>
        body.ValueKind == JsonValueKind.Object
        && body.TryGetProperty("jsonrpc", out var version) && version.ValueKind == JsonValueKind.String && version.ValueEquals("2.0")
        && (body.TryGetProperty("method", out var method)
            ? method.ValueKind == JsonValueKind.String
            : body.TryGetProperty("id", out _) && (body.TryGetProperty("result", out _) || body.TryGetProperty("error", out _)));
}
