using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.Authentication;

/// <summary>POST /api/v1/dashboard/auth/logout: records the sign-out in the audit log.</summary>
public sealed record LogoutCommand : ICommand;

internal sealed class LogoutCommandHandler(IStagingDbContext db, IUserContext user, IRequestContext request, ISriLankaClock clock)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        if (!user.IsAuthenticated)
        {
            return Result.Success();
        }

        db.AddAudit(clock.UtcNow, user.UserName, AuditActions.Logout, AuditTargetTypes.User, user.UserName, null, null, null, null,
            AuditResults.Success, request);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
