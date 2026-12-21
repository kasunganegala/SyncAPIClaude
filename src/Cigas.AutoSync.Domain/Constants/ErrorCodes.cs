namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Stable error codes returned in problem details ("code" extension).</summary>
public static class ErrorCodes
{
    public static class General
    {
        public const string Validation = "General.Validation";
        public const string Unexpected = "General.Unexpected";
        public const string BadRequest = "General.BadRequest";
        public const string Unavailable = "General.Unavailable";
        public const string Timeout = "General.Timeout";
        public const string ConcurrentChange = "General.ConcurrentChange";
    }

    public static class Agent
    {
        public const string NotFound = "Agent.NotFound";
        public const string Revoked = "Agent.Revoked";
        public const string Inactive = "Agent.Inactive";
        public const string CertificateMissing = "Agent.CertificateMissing";
        public const string CertificateUnknown = "Agent.CertificateUnknown";
        public const string CertificateExpired = "Agent.CertificateExpired";
        public const string OfficeMismatch = "Agent.OfficeMismatch";
        public const string NotConnected = "Agent.NotConnected";
        public const string PingTimeout = "Agent.PingTimeout";
        public const string RateLimited = "Agent.RateLimited";
    }

    public static class Enrolment
    {
        public const string CodeInvalid = "Enrolment.CodeInvalid";
        public const string CodeExpired = "Enrolment.CodeExpired";
        public const string CodeUsed = "Enrolment.CodeUsed";
        public const string OfficeMismatch = "Enrolment.OfficeMismatch";
    }

    public static class Batch
    {
        public const string NotFound = "Batch.NotFound";
        public const string HashConflict = "Batch.HashConflict";
        public const string SequenceConflict = "Batch.SequenceConflict";
        public const string PayloadEmpty = "Batch.PayloadEmpty";
        public const string PayloadTooLarge = "Batch.PayloadTooLarge";
        public const string InvalidCompression = "Batch.InvalidCompression";
        public const string InvalidJson = "Batch.InvalidJson";
        public const string ControlTotalsMismatch = "Batch.ControlTotalsMismatch";
        public const string ContentHashMismatch = "Batch.ContentHashMismatch";
        public const string NotTallied = "Batch.NotTallied";
        public const string OfficeMismatch = "Batch.OfficeMismatch";
        public const string UnsupportedSchemaVersion = "Batch.UnsupportedSchemaVersion";
    }

    public static class Config
    {
        public const string GlobalNotFound = "Config.GlobalNotFound";
        public const string OverrideNotFound = "Config.OverrideNotFound";
        public const string InvalidOverride = "Config.InvalidOverride";
    }

    public static class Command
    {
        public const string NotFound = "Command.NotFound";
        public const string NotAllowed = "Command.NotAllowed";
        public const string NoTargets = "Command.NoTargets";
    }

    public static class Dashboard
    {
        public const string InvalidCredentials = "Dashboard.InvalidCredentials";
        public const string AccountLocked = "Dashboard.AccountLocked";
        public const string AccountDisabled = "Dashboard.AccountDisabled";
        public const string ActionNotAllowed = "Dashboard.ActionNotAllowed";
        public const string BulkLimitExceeded = "Dashboard.BulkLimitExceeded";
        public const string OfficeOutOfScope = "Dashboard.OfficeOutOfScope";
        public const string NoReceivedBatch = "Dashboard.NoReceivedBatch";
        public const string NotAuthenticated = "Dashboard.NotAuthenticated";
    }

    public static class Gateway
    {
        public const string NodeUnavailable = "Gateway.NodeUnavailable";
        public const string ReplyTimeout = "Gateway.ReplyTimeout";
        public const string MessageTooLarge = "Gateway.MessageTooLarge";
        public const string HelloRequired = "Gateway.HelloRequired";
        public const string UnknownMessageType = "Gateway.UnknownMessageType";
    }
}
