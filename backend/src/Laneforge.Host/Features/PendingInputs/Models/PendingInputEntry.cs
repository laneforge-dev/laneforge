namespace Laneforge.Host.Features.PendingInputs.Models;

internal sealed class PendingInputEntry(
    Guid id,
    Guid sessionId,
    PendingInputSource source,
    PendingInputRequest request,
    DateTimeOffset createdAt)
{
    public Guid Id { get; } = id;

    public Guid SessionId { get; } = sessionId;

    public PendingInputSource Source { get; } = source;

    public PendingInputRequest Request { get; } = request;

    public DateTimeOffset CreatedAt { get; } = createdAt;

    public PendingInputStatus Status { get; set; } = PendingInputStatus.Open;

    public DateTimeOffset? ResolvedAt { get; set; }

    public PendingInputDecision? Decision { get; set; }

    public TaskCompletionSource<PendingInputAnswer?> Answer { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
