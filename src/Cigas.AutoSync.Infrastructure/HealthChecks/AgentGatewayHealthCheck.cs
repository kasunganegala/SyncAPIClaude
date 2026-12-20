using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Cigas.AutoSync.Infrastructure.HealthChecks;

/// <summary>
/// Checks every configured gateway node. Degraded (not unhealthy) when a node is down: batches still go
/// to the Sync API, and commands stay PENDING until the agent reconnects to another node.
/// </summary>
internal sealed class AgentGatewayHealthCheck(IHttpClientFactory httpClientFactory, IOptions<SyncApiConfigurations> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> nodes = options.Value.AgentGateway.Nodes;
        if (nodes.Count == 0)
        {
            return HealthCheckResult.Degraded(HealthCheckMessages.NoGatewayNodes);
        }

        HttpClient client = httpClientFactory.CreateClient(HttpClientNames.AgentGateway);
        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        int up = 0;
        foreach ((string node, string url) in nodes)
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                using HttpResponseMessage response = await client.GetAsync(new Uri(new Uri(url.EndsWith('/') ? url : url + "/"), GatewayHttp.LiveHealthPath), cts.Token);
                data[node] = (int)response.StatusCode;
                if (response.IsSuccessStatusCode)
                {
                    up++;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
            {
                data[node] = HealthCheckMessages.Unreachable;
            }
        }

        return up == nodes.Count
            ? HealthCheckResult.Healthy(HealthCheckMessages.GatewayHealthy, data)
            : HealthCheckResult.Degraded(HealthCheckMessages.GatewayDegraded, data: data);
    }
}
