namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Values of sync.batches.status (SAD Appendix A.2).</summary>
public static class BatchStatuses
{
    public const string Accepted = "ACCEPTED";
    public const string Processing = "PROCESSING";
    public const string Applied = "APPLIED";
    public const string Rejected = "REJECTED";
}

/// <summary>Batch status names returned to agents in receipts and heartbeat responses (SAD Appendix B).</summary>
public static class BatchStatusNames
{
    public const string Accepted = "Accepted";
    public const string Processing = "Processing";
    public const string Applied = "Applied";
    public const string Rejected = "Rejected";

    public static string FromStatus(string status) => status switch
    {
        BatchStatuses.Accepted => Accepted,
        BatchStatuses.Processing => Processing,
        BatchStatuses.Applied => Applied,
        BatchStatuses.Rejected => Rejected,
        _ => status
    };
}
