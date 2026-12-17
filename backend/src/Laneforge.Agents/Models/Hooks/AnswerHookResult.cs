namespace Laneforge.Agents.Models.Hooks;

public sealed record AnswerHookResult(PendingInputAnswer? Answer, ShareFileAnswer? ShareFile) : AgentHookResult
{
    public AnswerHookResult(PendingInputAnswer answer) : this(answer, null)
    {
    }

    public AnswerHookResult(ShareFileAnswer answer) : this(null, answer)
    {
    }
}
