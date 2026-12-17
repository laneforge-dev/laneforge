namespace Laneforge.Testing.Fakes;

internal sealed record FakeProcessRegistration(
    string Executable,
    Func<IReadOnlyList<string>, bool> Matches,
    FakeProcessScript Script);
