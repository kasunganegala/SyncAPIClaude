using System.Globalization;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>Shared validation rules for configuration values.</summary>
internal static class ConfigRules
{
    public static bool IsTime(string? value) =>
        TimeOnly.TryParseExact(value, TimeFormats.HourMinute, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static bool AreTimes(IEnumerable<string>? values) => values is not null && values.Any() && values.All(IsTime);

    public static bool IsHttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps;

    public static bool IsVersion(string? value) => Version.TryParse(value, out _);

    public static TimeOnly ParseTime(string value) =>
        TimeOnly.ParseExact(value, TimeFormats.HourMinute, CultureInfo.InvariantCulture);
}

internal sealed class GlobalConfigSettingsValidator : AbstractValidator<GlobalConfigSettings>
{
    public GlobalConfigSettingsValidator()
    {
        RuleFor(s => s.SyncTimes).Must(ConfigRules.AreTimes).WithMessage(ErrorMessages.General.InvalidTimeFormat);
        RuleFor(s => s.SlotWindowSeconds).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(s => s.CutOffTime).Must(ConfigRules.IsTime).WithMessage(ErrorMessages.General.InvalidTimeFormat);
        RuleFor(s => s.MonthEndCutOffTime).Must(ConfigRules.IsTime).WithMessage(ErrorMessages.General.InvalidTimeFormat);
        RuleFor(s => s.JitterSeconds).GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.General.MustNotBeNegative);
        RuleFor(s => s.KeepaliveSeconds).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(s => s.HeartbeatMinutes).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(s => s.SyncApiUrl).Must(ConfigRules.IsHttpsUrl).WithMessage(ErrorMessages.General.InvalidUrl);
        RuleFor(s => s.MinAgentVersion).Must(ConfigRules.IsVersion).WithMessage(ErrorMessages.General.InvalidVersion);
    }
}
