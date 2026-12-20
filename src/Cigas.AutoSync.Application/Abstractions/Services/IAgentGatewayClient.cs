using Cigas.AutoSync.Application.Features.Gateway.Contracts;

namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>
/// Calls the internal endpoint of the gateway node that holds an agent's connection
/// (POST /internal/agents/{id}/messages, SAD 6.9.2).
/// </summary>
public interface IAgentGatewayClient
{
    Task<Result<AgentReply>> SendAsync(
        string gatewayNode,
        string officeId,
        CommandMessage message,
        TimeSpan timeout,
        CancellationToken cancellationToken);
}
