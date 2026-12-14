using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Laneforge.Common.Processes.Unix;

[UnsupportedOSPlatform("windows")]
internal static partial class UnixSignals
{
    public const int Interrupt = 2;
    public const int Terminate = 15;

    [LibraryImport("libc", EntryPoint = "kill")]
    public static partial int Kill(int processId, int signal);
}
