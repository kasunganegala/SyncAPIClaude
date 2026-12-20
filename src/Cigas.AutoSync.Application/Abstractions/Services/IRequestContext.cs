namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>Per-request correlation data (SAD 6.13).</summary>
public interface IRequestContext
{
    string RequestId { get; }

    /// <summary>Caller IP address, kept for information and audit only.</summary>
    string? RemoteIp { get; }
}

/// <summary>The signed-in dashboard user.</summary>
public interface IUserContext
{
    bool IsAuthenticated { get; }

    string UserName { get; }

    string Role { get; }

    /// <summary>Office scope for head office users; null means all offices.</summary>
    string? HeadOfficeId { get; }
}
