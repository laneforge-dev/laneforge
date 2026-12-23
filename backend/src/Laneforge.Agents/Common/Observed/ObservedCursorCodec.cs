using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Agents.Common.Observed;

internal static class ObservedCursorCodec
{
    public static ObservedCursor Encode<TState>(ObservedPosition position, TState state, JsonTypeInfo<ObservedCursorData<TState>> typeInfo) =>
        new(JsonSerializer.Serialize(new ObservedCursorData<TState>(position.Offset, position.BoundaryHash, state), typeInfo));

    public static bool TryDecode<TState>(ObservedCursor? cursor, JsonTypeInfo<ObservedCursorData<TState>> typeInfo, out ObservedPosition position, [NotNullWhen(true)] out TState? state)
    {
        position = ObservedPosition.Start;
        state = default;
        if (cursor is not { Value.Length: > 0 } value)
        {
            return false;
        }

        try
        {
            if (JsonSerializer.Deserialize(value.Value, typeInfo) is not { State: not null } data || data.Offset < 0 || data.BoundaryHash is null)
            {
                return false;
            }

            position = new ObservedPosition(data.Offset, data.BoundaryHash);
            state = data.State;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
