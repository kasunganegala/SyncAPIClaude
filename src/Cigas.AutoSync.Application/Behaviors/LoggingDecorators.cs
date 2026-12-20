using System.Diagnostics;
using Cigas.AutoSync.Application.Logging;

namespace Cigas.AutoSync.Application.Behaviors;

/// <summary>Logs every request, its duration and any expected failure.</summary>
internal static class LoggingDecorators
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> inner,
        ILogger<CommandHandler<TCommand, TResponse>> logger)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
        {
            long start = Stopwatch.GetTimestamp();
            string name = typeof(TCommand).Name;
            ApplicationLog.HandlingRequest(logger, name);
            Result<TResponse> result = await inner.Handle(command, cancellationToken);
            LogOutcome(logger, name, result, start);
            return result;
        }
    }

    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> inner,
        ILogger<CommandBaseHandler<TCommand>> logger)
        : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
        {
            long start = Stopwatch.GetTimestamp();
            string name = typeof(TCommand).Name;
            ApplicationLog.HandlingRequest(logger, name);
            Result result = await inner.Handle(command, cancellationToken);
            LogOutcome(logger, name, result, start);
            return result;
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> inner,
        ILogger<QueryHandler<TQuery, TResponse>> logger)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken)
        {
            long start = Stopwatch.GetTimestamp();
            string name = typeof(TQuery).Name;
            ApplicationLog.HandlingRequest(logger, name);
            Result<TResponse> result = await inner.Handle(query, cancellationToken);
            LogOutcome(logger, name, result, start);
            return result;
        }
    }

    private static void LogOutcome(ILogger logger, string name, Result result, long start)
    {
        if (result.IsFailure)
        {
            ApplicationLog.RequestFailed(logger, name, result.Error.Code, result.Error.Description);
            return;
        }

        ApplicationLog.HandledRequest(logger, name, (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
}
