using System.Globalization;
using System.Net.Http.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Infrastructure.Logging;

namespace Cigas.AutoSync.Infrastructure.Gateway;

/// <summary>
/// Calls POST /internal/agents/{id}/messages on the gateway node that holds the agent's connection
/// (internal network only, with the service certificate or, in development, a shared key).
/// </summary>
internal sealed class AgentGatewayHttpClient(
    IHttpClientFactory httpClientFactory,
    IOptions<SyncApiConfigurations> options,
    ILogger<AgentGatewayHttpClient> logger) : IAgentGatewayClient
{
    private readonly AgentGatewaySettings _settings = options.Value.AgentGateway;

    public async Task<Result<AgentReply>> SendAsync(
        string gatewayNode,
        string officeId,
        CommandMessage message,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        if (!_settings.Nodes.TryGetValue(gatewayNode, out string? baseUrl))
        {
            InfrastructureLog.GatewayNodeUnknown(logger, gatewayNode);
            return GatewayErrors.NodeUnavailable(gatewayNode);
        }

        HttpClient client = httpClientFactory.CreateClient(HttpClientNames.AgentGateway);
        var uri = new Uri(new Uri(EnsureSlash(baseUrl)),
            string.Format(CultureInfo.InvariantCulture, GatewayHttp.DeliverMessagePath, Uri.EscapeDataString(officeId)));

        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(new DeliverMessageRequest(message, (int)timeout.TotalSeconds), options: JsonDefaults.Options)
        };
        if (!string.IsNullOrEmpty(_settings.InternalApiKey))
        {
            request.Headers.Add(GatewayHttp.ApiKeyHeader, _settings.InternalApiKey);
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout + TimeSpan.FromSeconds(5));

        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cts.Token);
            DeliverMessageResponse? body = await response.Content.ReadFromJsonAsync<DeliverMessageResponse>(JsonDefaults.Options, cts.Token);

            if (body is { Delivered: true, Reply: not null })
            {
                return body.Reply;
            }

            return response.StatusCode == System.Net.HttpStatusCode.NotFound
                ? AgentErrors.NotConnected(officeId)
                : GatewayErrors.ReplyTimeout(officeId, message.CommandId);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException
                                   && !cancellationToken.IsCancellationRequested)
        {
            InfrastructureLog.GatewayCallFailed(logger, ex, gatewayNode, officeId);
            return ex is OperationCanceledException
                ? GatewayErrors.ReplyTimeout(officeId, message.CommandId)
                : GatewayErrors.NodeUnavailable(gatewayNode);
        }
    }

    private static string EnsureSlash(string url) => url.EndsWith('/') ? url : url + "/";
}
