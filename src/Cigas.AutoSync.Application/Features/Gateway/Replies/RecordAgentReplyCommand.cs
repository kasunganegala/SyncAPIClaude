using Cigas.AutoSync.Application.Features.Gateway.Contracts;

namespace Cigas.AutoSync.Application.Features.Gateway.Replies;

/// <summary>ACK or NACK received on the command channel.</summary>
public sealed record RecordAgentReplyCommand(string OfficeId, AgentReply Reply) : ICommand;

internal sealed class RecordAgentReplyCommandHandler(IAgentReplyRecorder recorder) : ICommandHandler<RecordAgentReplyCommand>
{
    public Task<Result> Handle(RecordAgentReplyCommand command, CancellationToken cancellationToken) =>
        recorder.RecordAsync(command.OfficeId, command.Reply, cancellationToken);
}
