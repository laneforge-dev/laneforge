using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Laneforge.Cli.Abstraction.Claude;

namespace Laneforge.Cli.Features.Claude;

[SingletonService(typeof(IClaudeProcessStopper))]
[UnsupportedOSPlatform("windows")]
internal sealed partial class UnixClaudeProcessStopper : IClaudeProcessStopper
{
    private const int TerminateSignal = 15;

    public bool Stop(Process process) => Kill(process.Id, TerminateSignal) == 0;

    [LibraryImport("libc", EntryPoint = "kill")]
    private static partial int Kill(int pid, int signal);
}
