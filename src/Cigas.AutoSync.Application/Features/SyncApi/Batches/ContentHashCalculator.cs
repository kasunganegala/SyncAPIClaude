using System.Security.Cryptography;
using System.Text;

namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>
/// Recomputes the batch content hash. The SAD does not define the canonical form, so it is fixed here:
/// SHA-256 over one line per voucher in payload order, "vovPIV|op|hash", lines joined by '\n',
/// written as "sha256:" plus lowercase hex. The Sync Agent must use the same form.
/// </summary>
public interface IContentHashCalculator
{
    string Compute(IEnumerable<BatchVoucherPayload> vouchers);

    bool Matches(string expected, IEnumerable<BatchVoucherPayload> vouchers);
}

internal sealed class ContentHashCalculator : IContentHashCalculator
{
    public string Compute(IEnumerable<BatchVoucherPayload> vouchers)
    {
        var builder = new StringBuilder();
        bool first = true;
        foreach (BatchVoucherPayload voucher in vouchers)
        {
            if (!first)
            {
                builder.Append(ContentHashConstants.LineSeparator);
            }

            builder.Append(voucher.VovPIV)
                .Append(ContentHashConstants.FieldSeparator)
                .Append(voucher.Op)
                .Append(ContentHashConstants.FieldSeparator)
                .Append(voucher.Hash ?? string.Empty);
            first = false;
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return ContentHashConstants.Sha256Prefix + Convert.ToHexStringLower(hash);
    }

    public bool Matches(string expected, IEnumerable<BatchVoucherPayload> vouchers) =>
        string.Equals(expected, Compute(vouchers), StringComparison.OrdinalIgnoreCase);
}
