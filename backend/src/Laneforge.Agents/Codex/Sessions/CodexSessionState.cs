using Laneforge.Agents.Common.Media;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.Sessions;

internal sealed class CodexSessionState(string workingDirectory)
{
    private int _stopRequested;

    public string? ThreadId { get; set; }

    public string? Model { get; set; }

    public string? SelectedModel { get; set; }

    public string? SelectedEffort { get; set; }

    public bool ModelOverridden { get; set; }

    public string? ActiveTurnId { get; set; }

    public string? ReportedError { get; set; }

    public string? DenialFollowUp { get; set; }

    public CodexTokenTotals TurnStartTotal { get; set; }

    public CodexTokenTotals LatestTotal { get; set; }

    public bool HasTotals { get; set; }

    public long? ContextTokens { get; set; }

    public long? ContextWindow { get; set; }

    public HashSet<string> StartedItems { get; } = new(StringComparer.Ordinal);

    public bool StopRequested
    {
        get => Volatile.Read(ref _stopRequested) == 1;
        set => Volatile.Write(ref _stopRequested, value ? 1 : 0);
    }

    public PendingInputs<CodexPendingApproval> Approvals { get; } = new();

    public AgentMediaScanner Media { get; } = new() { Cwd = workingDirectory };
}
