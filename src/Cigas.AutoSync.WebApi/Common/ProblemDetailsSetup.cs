using System.Diagnostics;

namespace Cigas.AutoSync.WebApi.Common;

/// <summary>Adds the request ID and trace ID to every problem response (SAD 6.13).</summary>
internal static class ProblemDetailsSetup
{
    public static void Customize(ProblemDetailsContext context)
    {
        HttpContext http = context.HttpContext;
        context.ProblemDetails.Instance ??= $"{http.Request.Method} {http.Request.Path}";
        context.ProblemDetails.Extensions[ProblemExtensions.RequestId] = http.TraceIdentifier;
        context.ProblemDetails.Extensions[ProblemExtensions.TraceId] = Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier;
    }
}
