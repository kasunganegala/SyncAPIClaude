namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>POST /api/v1/batches (SAD 6.6.2).</summary>
/// <param name="CertificateOfficeId">Office ID taken from the authenticated client certificate.</param>
/// <param name="Body">Exact request bytes as received.</param>
/// <param name="IsGzip">True when the body is gzip (Content-Encoding: gzip).</param>
public sealed record SubmitBatchCommand(string CertificateOfficeId, byte[] Body, bool IsGzip) : ICommand<SubmitBatchResult>;
