namespace Laneforge.Common.Runtime;

public readonly record struct PendingWait<TResult>(PendingWaitOutcome Outcome, TResult? Result);
