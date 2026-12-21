using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class BatchErrors
{
    public static readonly Error PayloadEmpty = Error.Validation(ErrorCodes.Batch.PayloadEmpty, ErrorMessages.Batch.PayloadEmpty);

    public static readonly Error InvalidCompression = Error.Validation(ErrorCodes.Batch.InvalidCompression, ErrorMessages.Batch.InvalidCompression);

    public static readonly Error ContentHashMismatch = Error.Validation(ErrorCodes.Batch.ContentHashMismatch, ErrorMessages.Batch.ContentHashMismatch);

    public static Error NotFound(string batchId) =>
        Error.NotFound(ErrorCodes.Batch.NotFound, ErrorFormat.With(ErrorMessages.Batch.NotFound, batchId));

    public static Error HashConflict(string batchId) =>
        Error.Conflict(ErrorCodes.Batch.HashConflict, ErrorFormat.With(ErrorMessages.Batch.HashConflict, batchId));

    public static Error SequenceConflict(string officeId, long sequence) =>
        Error.Conflict(ErrorCodes.Batch.SequenceConflict, ErrorFormat.With(ErrorMessages.Batch.SequenceConflict, officeId, sequence));

    public static Error PayloadTooLarge(long limitBytes) =>
        Error.PayloadTooLarge(ErrorCodes.Batch.PayloadTooLarge, ErrorFormat.With(ErrorMessages.Batch.PayloadTooLarge, limitBytes));

    public static Error InvalidJson(string detail) =>
        Error.Validation(ErrorCodes.Batch.InvalidJson, ErrorFormat.With(ErrorMessages.Batch.InvalidJson, detail));

    public static Error ControlTotalsMismatch(string fields) =>
        Error.Validation(ErrorCodes.Batch.ControlTotalsMismatch, ErrorFormat.With(ErrorMessages.Batch.ControlTotalsMismatch, fields));

    public static Error NotTallied(string tallyStatus) =>
        Error.Validation(ErrorCodes.Batch.NotTallied, ErrorFormat.With(ErrorMessages.Batch.NotTallied, tallyStatus));

    public static Error OfficeMismatch(string officeId) =>
        Error.Forbidden(ErrorCodes.Batch.OfficeMismatch, ErrorFormat.With(ErrorMessages.Batch.OfficeMismatch, officeId));

    public static Error UnsupportedSchemaVersion(string schemaVersion) =>
        Error.Validation(ErrorCodes.Batch.UnsupportedSchemaVersion, ErrorFormat.With(ErrorMessages.Batch.UnsupportedSchemaVersion, schemaVersion));
}
