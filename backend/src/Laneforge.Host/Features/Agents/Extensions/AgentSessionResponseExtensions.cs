namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentSessionResponseExtensions
{
    extension(AgentSession session)
    {
        internal bool HasUnreadResponse =>
            session.LastResponseSequence is { } last && last > (session.ReviewedSequence ?? 0);

        internal AgentSession MarkResponseRead() => session.MarkResponseRead(session.LastResponseSequence);

        internal AgentSession MarkResponseRead(long? upTo) =>
            upTo is { } sequence && session.HasUnreadResponse && sequence > (session.ReviewedSequence ?? 0)
                ? session with { ReviewedSequence = Math.Min(sequence, session.LastResponseSequence!.Value) }
                : session;

        internal AgentSession WithResponse(long sequence, bool read) =>
            session.LastResponseSequence >= sequence
                ? session
                : session with
                {
                    LastResponseSequence = sequence,
                    ReviewedSequence = read ? sequence : session.ReviewedSequence
                };
    }
}
