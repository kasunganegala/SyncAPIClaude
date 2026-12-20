namespace Cigas.AutoSync.Application.Abstractions.Messaging;

/// <summary>Marker for commands (CQRS write side) that return no value.</summary>
public interface ICommand;

/// <summary>Marker for commands (CQRS write side) that return a value.</summary>
public interface ICommand<TResponse>;

/// <summary>Marker for queries (CQRS read side).</summary>
public interface IQuery<TResponse>;
