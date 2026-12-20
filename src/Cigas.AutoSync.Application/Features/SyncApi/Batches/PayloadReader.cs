using System.IO.Compression;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;

namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>Decompresses (with a size limit) and parses the batch body.</summary>
internal static class PayloadReader
{
    public static Result<byte[]> Decompress(byte[] gzip, long maxDecompressedBytes)
    {
        try
        {
            using var input = new MemoryStream(gzip, writable: false);
            using var gz = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            byte[] buffer = new byte[81920];
            int read;
            while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (output.Length + read > maxDecompressedBytes)
                {
                    return Result.Failure<byte[]>(BatchErrors.PayloadTooLarge(maxDecompressedBytes));
                }

                output.Write(buffer, 0, read);
            }

            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return Result.Failure<byte[]>(BatchErrors.InvalidCompression);
        }
    }

    public static byte[] Compress(byte[] json)
    {
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gz.Write(json);
        }

        return output.ToArray();
    }

    public static Result<BatchPayload> Parse(byte[] json)
    {
        try
        {
            BatchPayload? payload = JsonSerializer.Deserialize<BatchPayload>(json, JsonDefaults.Options);
            return payload is null ? Result.Failure<BatchPayload>(BatchErrors.PayloadEmpty) : payload;
        }
        catch (JsonException ex)
        {
            return Result.Failure<BatchPayload>(BatchErrors.InvalidJson(ex.Message));
        }
    }
}
