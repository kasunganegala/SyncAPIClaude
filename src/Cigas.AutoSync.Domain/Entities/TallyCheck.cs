using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class TallyCheck
{
    public long TallyCheckId { get; set; }

    public string OfficeId { get; set; } = null!;

    public DateTime CheckedAt { get; set; }

    public string Status { get; set; } = null!;

    public decimal? SummaryBalance { get; set; }

    public decimal? ImprestBalance { get; set; }

    public decimal? Difference { get; set; }

    public bool IsDayEnd { get; set; }

    public string Source { get; set; } = null!;

    public DateTime ReceivedAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
