using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Authentication;

/// <summary>
/// POST /api/v1/dashboard/auth/login: checks the user name and password against dash.dashboard_users,
/// with lockout after repeated failures. The endpoint then creates the HTTP-only session cookie (SAD 6.10).
/// </summary>
public sealed record LoginCommand(string UserName, string Password) : ICommand<DashboardUserInfo>;

public sealed record DashboardUserInfo(int UserId, string UserName, string DisplayName, string Role, string? HeadOfficeId);

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(c => c.UserName).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(100).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(c => c.Password).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(256).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class LoginCommandHandler(
    IStagingDbContext db,
    IPasswordHasher passwordHasher,
    IRequestContext request,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options,
    ILogger<LoginCommandHandler> logger)
    : ICommandHandler<LoginCommand, DashboardUserInfo>
{
    private readonly DashboardSettings _settings = options.Value.Dashboard;

    public async Task<Result<DashboardUserInfo>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        string userName = command.UserName.Trim();
        string lowered = userName.ToLowerInvariant();
        DateTime now = clock.UtcNow;

        DashboardUser? user = await db.DashboardUsers.FirstOrDefaultAsync(u => u.UserName.ToLower() == lowered, cancellationToken);
        if (user is null)
        {
            return await FailAsync(userName, DashboardErrors.InvalidCredentials, cancellationToken);
        }

        if (!user.IsActive)
        {
            return await FailAsync(user.UserName, DashboardErrors.AccountDisabled, cancellationToken);
        }

        if (user.LockoutEndAt is not null && user.LockoutEndAt > now)
        {
            return await FailAsync(user.UserName, DashboardErrors.AccountLocked(clock.ToLocal(user.LockoutEndAt.Value)), cancellationToken);
        }

        PasswordCheck check = passwordHasher.Verify(user.PasswordHash, command.Password);
        if (check == PasswordCheck.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= _settings.MaxFailedLogins)
            {
                user.LockoutEndAt = now.AddMinutes(_settings.LockoutMinutes);
                user.FailedLoginCount = 0;
            }

            user.UpdatedAt = now;
            return await FailAsync(user.UserName, DashboardErrors.InvalidCredentials, cancellationToken);
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.Hash(command.Password);
        }

        user.FailedLoginCount = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = now;
        user.UpdatedAt = now;

        db.AddAudit(now, user.UserName, AuditActions.Login, AuditTargetTypes.User, user.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            null, null, null, null, AuditResults.Success, request);
        await db.SaveChangesAsync(cancellationToken);

        ApplicationLog.LoginSucceeded(logger, user.UserName, user.Role);
        return new DashboardUserInfo(user.UserId, user.UserName, user.DisplayName, user.Role, user.HeadOfficeId);
    }

    private async Task<Result<DashboardUserInfo>> FailAsync(string userName, Error error, CancellationToken cancellationToken)
    {
        db.AddAudit(clock.UtcNow, userName, AuditActions.LoginFailed, AuditTargetTypes.User, userName, null, null, null,
            error.Code, AuditResults.Failed, request);
        await db.SaveChangesAsync(cancellationToken);
        ApplicationLog.LoginFailed(logger, userName, error.Code);

        // Unknown user and wrong password give the same answer.
        return error;
    }
}
