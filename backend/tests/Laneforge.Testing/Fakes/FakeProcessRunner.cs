using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;

namespace Laneforge.Testing.Fakes;

public sealed class FakeProcessRunner : IProcessRunner
{
    private readonly List<ProcessRequest> _requests = [];
    private readonly List<FakeProcessRegistration> _registrations = [];
    private readonly CountingBufferPool _pool = new();

    public IReadOnlyList<ProcessRequest> Requests => _requests;

    public FakeProcessRunner On(
        string executable,
        Func<IReadOnlyList<string>, bool> matches,
        FakeProcessScript script)
    {
        _registrations.Add(new FakeProcessRegistration(executable, matches, script));
        return this;
    }

    public async Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        await using var process = Start(request);
        var output = _pool.Rent<byte>();
        try
        {
            await foreach (var line in process.ReadLinesAsync(cancellationToken))
            {
                using (line)
                {
                    output.Append(line.WrittenSpan);
                    output.Append("\n"u8);
                }
            }

            var exitCode = await process.WaitForExitAsync(cancellationToken);
            return new ProcessResult(exitCode, output, process.StandardErrorTail, false);
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    public IRunningProcess Start(ProcessRequest request)
    {
        _requests.Add(request);
        var registration = _registrations.LastOrDefault(candidate =>
            string.Equals(candidate.Executable, request.Executable, StringComparison.Ordinal) &&
            candidate.Matches(request.Arguments));
        if (registration is null)
        {
            throw new InvalidOperationException($"No fake process script matches '{request.Executable} {string.Join(' ', request.Arguments)}'.");
        }

        return new FakeRunningProcess(registration.Script, _pool);
    }
}
