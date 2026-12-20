namespace Cigas.AutoSync.Infrastructure.Context;

/// <summary>Request context for work that does not come from an HTTP request (background jobs, the gateway).</summary>
internal sealed class SystemRequestContext : IRequestContext
{
    public string RequestId { get; } = Guid.NewGuid().ToString("N");

    public string? RemoteIp => null;
}

/// <summary>User context for system work: no dashboard user is signed in.</summary>
internal sealed class SystemUserContext : IUserContext
{
    public bool IsAuthenticated => false;

    public string UserName => SystemContextValues.SystemUser;

    public string Role => SystemContextValues.SystemRole;

    public string? HeadOfficeId => null;
}
