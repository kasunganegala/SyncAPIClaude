namespace Cigas.AutoSync.Application.Constants;

public static class ContentHashConstants
{
    /// <summary>Prefix used on every hash in the payload (SAD Appendix B).</summary>
    public const string Sha256Prefix = "sha256:";

    /// <summary>Separator between fields of one canonical voucher line.</summary>
    public const char FieldSeparator = '|';

    /// <summary>Separator between canonical voucher lines.</summary>
    public const char LineSeparator = '\n';
}
