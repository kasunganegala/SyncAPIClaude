namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Voucher operations in a batch payload (SAD Appendix B.1).</summary>
public static class VoucherOperations
{
    public const string Upsert = "UPSERT";
    public const string Delete = "DELETE";
}
