using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using Laneforge.App.Events;

namespace Laneforge.Server.Events;

internal static class SseFrameWriter
{
    private static ReadOnlySpan<byte> IdPrefix => "id: "u8;
    private static ReadOnlySpan<byte> EventPrefix => "event: "u8;
    private static ReadOnlySpan<byte> DataPrefix => "data: "u8;
    private static ReadOnlySpan<byte> Heartbeat => ":\n\n"u8;

    public static void Write(PipeWriter writer, in ClientEventFrame frame)
    {
        if (frame.Id is { } id)
        {
            WriteLine(writer, IdPrefix, id);
        }

        WriteLine(writer, EventPrefix, frame.Type);
        var data = frame.Data.Span;
        var span = writer.GetSpan(DataPrefix.Length + data.Length + 2);
        DataPrefix.CopyTo(span);
        data.CopyTo(span[DataPrefix.Length..]);
        var end = DataPrefix.Length + data.Length;
        span[end] = (byte)'\n';
        span[end + 1] = (byte)'\n';
        writer.Advance(end + 2);
    }

    public static void WriteHeartbeat(PipeWriter writer) => writer.Write(Heartbeat);

    private static void WriteLine(PipeWriter writer, ReadOnlySpan<byte> prefix, string value)
    {
        var span = writer.GetSpan(prefix.Length + Encoding.UTF8.GetMaxByteCount(value.Length) + 1);
        prefix.CopyTo(span);
        var written = Encoding.UTF8.GetBytes(value, span[prefix.Length..]);
        var end = prefix.Length + written;
        span[end] = (byte)'\n';
        writer.Advance(end + 1);
    }
}
