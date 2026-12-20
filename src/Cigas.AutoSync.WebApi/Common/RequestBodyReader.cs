using Cigas.AutoSync.Domain.Errors;
using Microsoft.AspNetCore.Http.Features;

namespace Cigas.AutoSync.WebApi.Common;

/// <summary>Reads the raw request body with a size limit (request guard, SAD 6.6.2 step 2).</summary>
internal static class RequestBodyReader
{
    public static async Task<Result<byte[]>> ReadAsync(HttpContext http, long limit, CancellationToken cancellationToken)
    {
        if (http.Request.ContentLength > limit)
        {
            return Result.Failure<byte[]>(BatchErrors.PayloadTooLarge(limit));
        }

        IHttpMaxRequestBodySizeFeature? sizeFeature = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false })
        {
            sizeFeature.MaxRequestBodySize = limit + 1;
        }

        using var buffer = new MemoryStream();
        byte[] chunk = new byte[81920];
        int read;
        try
        {
            while ((read = await http.Request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > limit)
                {
                    return Result.Failure<byte[]>(BatchErrors.PayloadTooLarge(limit));
                }

                buffer.Write(chunk, 0, read);
            }
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Result.Failure<byte[]>(BatchErrors.PayloadTooLarge(limit));
        }

        return buffer.Length == 0 ? Result.Failure<byte[]>(BatchErrors.PayloadEmpty) : buffer.ToArray();
    }
}
