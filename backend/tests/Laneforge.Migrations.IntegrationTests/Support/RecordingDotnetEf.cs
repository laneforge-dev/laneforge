using Laneforge.Migrations.Abstraction.Ef;
using Laneforge.Migrations.Ef;

namespace Laneforge.Migrations.IntegrationTests.Support;

internal sealed class RecordingDotnetEf : IDotnetEf
{
    private readonly Dictionary<string, Queue<Func<IReadOnlyList<string>, DotnetEfResult>>> _answers = new(StringComparer.Ordinal);

    public List<IReadOnlyList<string>> Calls { get; } = [];

    public RecordingDotnetEf On(string command, Func<IReadOnlyList<string>, DotnetEfResult> answer)
    {
        if (!_answers.TryGetValue(command, out var answers))
        {
            answers = new Queue<Func<IReadOnlyList<string>, DotnetEfResult>>();
            _answers[command] = answers;
        }

        answers.Enqueue(answer);
        return this;
    }

    public RecordingDotnetEf On(string command, DotnetEfResult result) => On(command, _ => result);

    public Task<DotnetEfResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        Calls.Add(arguments);
        var command = $"{arguments[0]} {arguments[1]}";
        var answers = _answers.GetValueOrDefault(command) ?? throw new InvalidOperationException($"no answer for dotnet ef {command}");
        var answer = answers.Count > 1 ? answers.Dequeue() : answers.Peek();
        return Task.FromResult(answer(arguments));
    }
}
