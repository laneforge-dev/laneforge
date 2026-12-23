using Laneforge.Agents.Models.Events;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

internal static class SessionCosts
{
    public static double? OfAgentSession(AgentSessionRecord session) =>
        session.TotalCostUsd - (session.EarlierCostUsd ?? 0);

    public static void StartAgentSession(AgentSessionRecord session) => session.EarlierCostUsd = session.TotalCostUsd;

    public static void AddTurn(AgentSessionRecord session, AgentCost cost)
    {
        if (session.CostEstimated && cost.TotalUsd is > 0 and var replacement)
        {
            ReplaceAgentTotal(session, replacement);
            return;
        }

        var total = (session.TotalCostUsd ?? 0) + (cost.TurnUsd ?? 0);
        session.TotalCostUsd = total;
        session.CostEstimated = cost.Source == AgentCostSource.Estimated;
        if (cost.TotalUsd is > 0 and var agentTotal)
        {
            session.EarlierCostUsd = Math.Max(0, total - agentTotal);
        }
    }

    public static void ReplaceAgentTotal(AgentSessionRecord session, double agentTotal)
    {
        session.TotalCostUsd = (session.EarlierCostUsd ?? 0) + agentTotal;
        session.CostEstimated = false;
    }

    public static void CarryOver(AgentSessionRecord previous, AgentSessionRecord next)
    {
        next.EarlierCostUsd = previous.EarlierCostUsd;
        next.TotalCostUsd = previous.EarlierCostUsd is > 0 ? previous.EarlierCostUsd : null;
    }
}
