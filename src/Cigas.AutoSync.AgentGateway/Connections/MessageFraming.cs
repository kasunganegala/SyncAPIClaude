using System.Buffers;
using System.Buffers.Binary;
using System.IO.Pipelines;

namespace Cigas.AutoSync.AgentGateway.Connections;

/// <summary>Each message is a 4-byte big-endian length followed by a UTF-8 JSON body (SAD 6.9.3, Appendix B.4).</summary>
internal static class MessageFraming
{
    public enum FrameResult
    {
        NeedMoreData,
        Frame,
        TooLarge
    }

    public static FrameResult TryReadFrame(ref ReadOnlySequence<byte> buffer, int maxBytes, out ReadOnlySequence<byte> payload)
    {
        payload = default;
        if (buffer.Length < GatewayDefaults.LengthPrefixBytes)
        {
            return FrameResult.NeedMoreData;
        }

        Span<byte> prefix = stackalloc byte[GatewayDefaults.LengthPrefixBytes];
        buffer.Slice(0, GatewayDefaults.LengthPrefixBytes).CopyTo(prefix);
        uint length = BinaryPrimitives.ReadUInt32BigEndian(prefix);
        if (length > maxBytes)
        {
            return FrameResult.TooLarge;
        }

        if (buffer.Length < GatewayDefaults.LengthPrefixBytes + length)
        {
            return FrameResult.NeedMoreData;
        }

        payload = buffer.Slice(GatewayDefaults.LengthPrefixBytes, length);
        buffer = buffer.Slice(payload.End);
        return FrameResult.Frame;
    }

    public static async ValueTask WriteFrameAsync(PipeWriter writer, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        Memory<byte> prefix = writer.GetMemory(GatewayDefaults.LengthPrefixBytes);
        BinaryPrimitives.WriteUInt32BigEndian(prefix.Span, (uint)body.Length);
        writer.Advance(GatewayDefaults.LengthPrefixBytes);
        await writer.WriteAsync(body, cancellationToken);
    }
}
