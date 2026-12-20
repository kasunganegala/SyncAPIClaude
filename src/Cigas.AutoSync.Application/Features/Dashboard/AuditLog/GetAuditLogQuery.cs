using Cigas.AutoSync.Application.Common;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.AuditLog;

/// <summary>GET /api/v1/dashboard/audit-log: audit of all actions (Administrator, SAD 6.8.3, 14.1).</summary>
public sealed record GetAuditLogQuery(string? OfficeId, string? Action, string? UserName, DateOnly? From, DateOnly? To, int Page, int? PageSize)
    : IQuery<PagedResult<AuditLogItem>>;

public sealed record AuditLogItem(
    long Id, DateTimeOffset At, string UserName, string Action, string TargetType, string? TargetId, string? OfficeId,
    string? OldValue, string? NewValue, string? Reason, string? Result, string? RequestId, string? SourceIp);

internal sealed class GetAuditLogQueryValidator : AbstractValidator<GetAuditLogQuery>
{
    public GetAuditLogQueryValidator(IOptions<SyncApiConfigurations> options)
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(q => q.PageSize).InclusiveBetween(1, options.Value.Dashboard.MaxPageSize).When(q => q.PageSize.HasValue)
            .WithMessage(ErrorMessages.General.InvalidValue);
    }
}

internal sealed class GetAuditLogQueryHandler(IStagingDbContext db, ISriLankaClock clock, IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetAuditLogQuery, PagedResult<AuditLogItem>>
{
    public async Task<Result<PagedResult<AuditLogItem>>> Handle(GetAuditLogQuery query, CancellationToken cancellationToken)
    {
        IQueryable<Domain.Entities.AuditLog> logs = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.OfficeId)) { logs = logs.Where(l => l.OfficeId == query.OfficeId); }
        if (!string.IsNullOrWhiteSpace(query.Action)) { logs = logs.Where(l => l.Action == query.Action); }
        if (!string.IsNullOrWhiteSpace(query.UserName)) { logs = logs.Where(l => l.UserName == query.UserName); }
        if (query.From is not null)
        {
            DateTime from = clock.ToUtc(query.From.Value, TimeOnly.MinValue);
            logs = logs.Where(l => l.At >= from);
        }

        if (query.To is not null)
        {
            DateTime to = clock.ToUtc(query.To.Value.AddDays(1), TimeOnly.MinValue);
            logs = logs.Where(l => l.At < to);
        }

        int pageSize = query.PageSize ?? options.Value.Dashboard.DefaultPageSize;
        int total = await logs.CountAsync(cancellationToken);
        List<Domain.Entities.AuditLog> rows = await logs.OrderByDescending(l => l.AuditLogId)
            .Skip((query.Page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResult<AuditLogItem>(
            rows.Select(l => new AuditLogItem(l.AuditLogId, clock.ToLocal(l.At), l.UserName, l.Action, l.TargetType, l.TargetId,
                l.OfficeId, l.OldValue, l.NewValue, l.Reason, l.Result, l.RequestId, l.SourceIp)).ToList(),
            query.Page, pageSize, total);
    }
}
