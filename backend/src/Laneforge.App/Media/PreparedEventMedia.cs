namespace Laneforge.App.Media;

internal sealed record PreparedEventMedia(IReadOnlyList<IReadOnlyList<PreparedMediaCapture>> PerEvent)
{
    public bool IsEmpty { get; init; }
}
