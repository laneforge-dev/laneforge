using System.Buffers.Binary;
using System.Buffers.Text;

namespace Laneforge.App.Sessions.Persistence;

internal readonly record struct AgentSessionListCursor(DateTimeOffset UpdatedAt, Guid Id)
{
    private const int TicksLength = sizeof(long);
    private const int GuidLength = 16;
    private const int Length = TicksLength + GuidLength;

    public string Format()
    {
        Span<byte> bytes = stackalloc byte[Length];
        BinaryPrimitives.WriteInt64BigEndian(bytes, UpdatedAt.UtcTicks);
        Id.TryWriteBytes(bytes[TicksLength..], true, out _);
        return Base64Url.EncodeToString(bytes);
    }

    public static bool TryParse(string? value, out AgentSessionListCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrEmpty(value) || Base64Url.GetMaxDecodedLength(value.Length) < Length)
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[Base64Url.GetMaxDecodedLength(value.Length)];
        if (!Base64Url.TryDecodeFromChars(value, bytes, out var written) || written != Length)
        {
            return false;
        }

        var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes);
        if (ticks < DateTimeOffset.MinValue.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks)
        {
            return false;
        }

        cursor = new AgentSessionListCursor(new DateTimeOffset(ticks, TimeSpan.Zero), new Guid(bytes.Slice(TicksLength, GuidLength), true));
        return true;
    }
}
