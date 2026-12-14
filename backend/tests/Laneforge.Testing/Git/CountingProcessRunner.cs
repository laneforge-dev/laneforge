using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;

namespace Laneforge.Testing.Git;

public sealed class CountingProcessRunner(IProcessRunner inner) : IProcessRunner
{
    private readonly List<string> _started = [];

    public IReadOnlyList<string> Started
    {
        get
        {
            lock (_started)
            {
                return [.. _started];
            }
        }
    }

    public int Count => Started.Count;

    public void Reset()
    {
        lock (_started)
        {
            _started.Clear();
        }
    }

    public Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        Record(request);
        return inner.RunAsync(request, cancellationToken);
    }

    public IRunningProcess Start(ProcessRequest request)
    {
        Record(request);
        return inner.Start(request);
    }

    private void Record(ProcessRequest request)
    {
        var words = request.Arguments.Where(argument => !argument.StartsWith('-') && !argument.Contains('=')).Take(2);
        lock (_started)
        {
            _started.Add(string.Join(' ', words));
        }
    }
}
