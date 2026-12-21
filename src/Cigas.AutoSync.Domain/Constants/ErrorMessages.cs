namespace Cigas.AutoSync.Domain.Constants;

/// <summary>
/// User-facing error messages. Messages with {0}, {1} placeholders are formatted by the error factories in Domain/Errors.
/// </summary>
public static class ErrorMessages
{
    public static class General
    {
        public const string Validation = "One or more validation errors occurred.";
        public const string ValidationTitle = "Validation failed";
        public const string Unexpected = "An unexpected error occurred. Quote the request ID when contacting support.";
        public const string UnexpectedTitle = "Server error";
        public const string BadRequest = "The request could not be read.";
        public const string Unavailable = "The service is temporarily unavailable. Retry later.";
        public const string Timeout = "The operation timed out.";
        public const string ConcurrentChange = "Another change to the same data was saved at the same time. Reload and try again.";
        public const string SuccessWithError = "A successful result cannot carry an error.";
        public const string FailureWithoutError = "A failed result must carry an error.";
        public const string ValueOfFailedResult = "The value of a failed result cannot be accessed.";
        public const string Required = "'{PropertyName}' is required.";
        public const string MustBePositive = "'{PropertyName}' must be greater than zero.";
        public const string MustNotBeNegative = "'{PropertyName}' must not be negative.";
        public const string MaxLength = "'{PropertyName}' must be {MaxLength} characters or fewer.";
        public const string InvalidValue = "'{PropertyName}' has an invalid value.";
        public const string InvalidTimeFormat = "'{PropertyName}' must contain times in HH:mm format.";
        public const string InvalidUrl = "'{PropertyName}' must be an absolute HTTPS URL.";
        public const string InvalidVersion = "'{PropertyName}' must be a version such as 1.2.0.";
        public const string MissingConnectionString = "Connection string '{0}' is not configured.";
        public const string MissingSetting = "Setting '{0}' is not configured.";
        public const string MissingTimeZone = "Time zone '{0}' (or '{1}') is not available on this server.";
    }

    public static class Agent
    {
        public const string NotFound = "Agent '{0}' is not registered.";
        public const string Revoked = "Agent '{0}' has been revoked.";
        public const string Inactive = "Agent '{0}' is inactive.";
        public const string CertificateMissing = "A client certificate is required.";
        public const string CertificateUnknown = "The client certificate is not registered to any agent.";
        public const string CertificateExpired = "The client certificate has expired. Re-enrol the agent.";
        public const string OfficeMismatch = "Office '{0}' does not match the client certificate.";
        public const string NotConnected = "Agent '{0}' is not connected to the command channel.";
        public const string PingTimeout = "Agent '{0}' did not answer the ping within {1} seconds.";
        public const string RateLimited = "Too many requests for this office. Retry after the time given in Retry-After.";
    }

    public static class Enrolment
    {
        public const string CodeInvalid = "The enrolment code is not valid.";
        public const string CodeExpired = "The enrolment code has expired.";
        public const string CodeUsed = "The enrolment code has already been used.";
        public const string OfficeMismatch = "The enrolment code was issued for another office.";
    }

    public static class Batch
    {
        public const string NotFound = "Batch '{0}' was not found.";
        public const string HashConflict = "Batch '{0}' was already received with different content.";
        public const string SequenceConflict = "Sequence {1} for office '{0}' was already used by another batch.";
        public const string PayloadEmpty = "The request body is empty.";
        public const string PayloadTooLarge = "The payload exceeds the limit of {0} bytes.";
        public const string InvalidCompression = "The payload is not valid gzip.";
        public const string InvalidJson = "The payload is not valid JSON: {0}";
        public const string ControlTotalsMismatch = "Control totals do not match the rows: {0}.";
        public const string ContentHashMismatch = "The content hash does not match the payload.";
        public const string NotTallied = "Batches can only be sent when the tally status is TALLIED (received '{0}').";
        public const string OfficeMismatch = "Payload office '{0}' does not match the client certificate.";
        public const string UnsupportedSchemaVersion = "Schema version '{0}' is not supported.";
        public const string UpsertWithoutRows = "Voucher '{0}' is an UPSERT and must have rows.";
        public const string DeleteWithRows = "Voucher '{0}' is a DELETE and must not have rows.";
        public const string DuplicateVoucher = "Voucher '{0}' appears more than once in the batch.";
        public const string DuplicateLine = "Voucher '{0}' has line {1} more than once.";
        public const string VoucherCount = "voucherCount";
        public const string RowCount = "rowCount";
        public const string SumCash = "sumCash";
        public const string SumTotal = "sumTotal";
        public const string VoucherLineCount = "lineCount of {0}";
        public const string VoucherTotal = "total of {0}";
    }

    public static class Config
    {
        public const string GlobalNotFound = "No global agent configuration exists. Seed cfg.agent_config first.";
        public const string OverrideNotFound = "Office '{0}' has no configuration override.";
        public const string InvalidOverride = "The override setting '{0}' is not supported.";
    }

    public static class Command
    {
        public const string NotFound = "Command '{0}' was not found.";
        public const string NotAllowed = "Your role cannot send command '{0}'.";
        public const string NoTargets = "No active agents match the broadcast target.";
        public const string Expired = "The command expired before the agent received it.";
    }

    public static class Dashboard
    {
        public const string InvalidCredentials = "The user name or password is incorrect.";
        public const string AccountLocked = "The account is locked. Try again after {0}.";
        public const string AccountDisabled = "The account is disabled.";
        public const string ActionNotAllowed = "Action '{0}' is not allowed for office '{1}': {2}";
        public const string BulkLimitExceeded = "A bulk action can target at most {0} offices.";
        public const string OfficeOutOfScope = "Office '{0}' is outside your office scope.";
        public const string NoReceivedBatch = "Office '{0}' has no received batch waiting to be applied.";
        public const string NotAuthenticated = "Sign in to use the dashboard.";
        public const string ReasonRequired = "A reason is required for this action.";
    }

    /// <summary>Tooltips for disabled row actions (SAD 6.8.4).</summary>
    public static class ActionReasons
    {
        public const string RetryDisabled = "Retry is only available when the last sync status is not Synced, Received or Retrying.";
        public const string CheckDisabled = "Check is only available when the last sync status is Received.";
        public const string ForceSyncDisabled = "Force sync is not needed when the office is Synced.";
        public const string ReconfigDisabled = "Reconfig needs the agent to be Online.";
        public const string RoleCannotAct = "Your role can view status only.";
        public const string RegistryInactive = "The office is not active in the agent registry.";
    }

    public static class Gateway
    {
        public const string NodeUnavailable = "Gateway node '{0}' could not be reached.";
        public const string ReplyTimeout = "Agent '{0}' did not reply to command '{1}' in time.";
        public const string MessageTooLarge = "The message exceeds the limit of {0} bytes.";
        public const string HelloRequired = "The first message must be HELLO.";
        public const string UnknownMessageType = "Message type '{0}' is not supported.";
        public const string Replaced = "A newer connection for this office replaced this one.";
    }
}
