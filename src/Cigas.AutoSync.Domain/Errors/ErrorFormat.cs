using System.Globalization;

namespace Cigas.AutoSync.Domain.Errors;

internal static class ErrorFormat
{
    public static string With(string template, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, template, args);
}
