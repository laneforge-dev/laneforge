namespace Laneforge.Testing.Fakes;

public sealed record FakeProcessScript(int ExitCode, IReadOnlyList<string> OutputLines)
{
    public string StandardError { get; init; } = "";
    public TimeSpan Delay { get; init; }
}
