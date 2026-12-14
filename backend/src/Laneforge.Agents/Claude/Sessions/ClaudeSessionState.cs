using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Claude.Sessions;

internal sealed class ClaudeSessionState(string? resumed, string? workingDirectory)
{
    private int _interruptRequested;
    private int _stopRequested;

    public string? ExternalSessionId { get; set; } = resumed;

    public string? Model { get; set; }

    public long? ContextTokens { get; set; }

    public double PreviousTotalCost { get; set; }

    public string? ApiErrorText { get; set; }

    public bool InterruptRequested
    {
        get => Volatile.Read(ref _interruptRequested) == 1;
        set => Volatile.Write(ref _interruptRequested, value ? 1 : 0);
    }

    public bool StopRequested
    {
        get => Volatile.Read(ref _stopRequested) == 1;
        set => Volatile.Write(ref _stopRequested, value ? 1 : 0);
    }

    public PendingInputs<ClaudePendingPermission> Permissions { get; } = new();

    public ClaudeMedia Media { get; } = new(workingDirectory);
}
