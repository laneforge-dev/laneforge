using System.Runtime.InteropServices;

namespace Laneforge.Agents.Claude.Launcher;

internal sealed class ClaudeSignalRegistrations(PosixSignalRegistration interrupt, PosixSignalRegistration terminate) : IDisposable
{
    public void Dispose()
    {
        interrupt.Dispose();
        terminate.Dispose();
    }
}
