using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentDailyStat
{
    public string OfficeId { get; set; } = null!;

    public DateOnly BusinessDate { get; set; }

    public int RowsReceived { get; set; }

    public int RowsApplied { get; set; }

    public int BatchesReceived { get; set; }

    public int BatchesApplied { get; set; }

    public int BatchesRejected { get; set; }

    public int FailedSendSlots { get; set; }

    public int NotTalliedChecks { get; set; }

    public int DayEndFailures { get; set; }

    public int MonthEndFailures { get; set; }

    public bool DayClosed { get; set; }

    public DateTime? LastFailureAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
