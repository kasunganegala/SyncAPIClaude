using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Cigas.AutoSync.AgentGateway.Connections;

/// <summary>
/// In-memory map from Office ID to connection. One live connection per office: a new connection
/// replaces the old one (SAD 6.9.8). The agent's IP address is never used to find it.
/// </summary>
internal sealed partial class AgentSessionRegistry(ILogger<AgentSessionRegistry> logger)
{
    private readonly ConcurrentDictionary<string, AgentSession> _sessions = new(StringComparer.Ordinal);

    public int Count => _sessions.Count;

    public void Register(AgentSession session)
    {
        AgentSession? replaced = null;
        _sessions.AddOrUpdate(session.OfficeId, session, (_, existing) =>
        {
            replaced = existing;
            return session;
        });

        if (replaced is not null && !ReferenceEquals(replaced, session))
        {
            LogReplaced(logger, session.OfficeId);
            replaced.Close(DisconnectReasons.Replaced);
        }
    }

    /// <summary>Removes the session only if it is still the registered one for its office.</summary>
    public bool Remove(AgentSession session) =>
        _sessions.TryRemove(new KeyValuePair<string, AgentSession>(session.OfficeId, session));

    public bool TryGet(string officeId, out AgentSession? session) => _sessions.TryGetValue(officeId, out session);

    public IReadOnlyCollection<AgentSession> Snapshot() => _sessions.Values.ToList();

    [LoggerMessage(EventId = 6001, Level = LogLevel.Information, Message = GatewayLogMessages.AgentReplaced)]
    private static partial void LogReplaced(ILogger logger, string officeId);
}
