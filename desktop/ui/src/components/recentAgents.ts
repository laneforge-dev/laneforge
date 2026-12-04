import type { AgentSession } from "../api/types/agents";

export const recentAgentLimit = 5;

export function isRunningAgent(session: AgentSession): boolean {
  return session.status === "Running" || session.status === "Starting";
}

export function recentAgents(sessions: AgentSession[], limit: number = recentAgentLimit): AgentSession[] {
  return [...sessions]
    .sort((left, right) => {
      const running = Number(isRunningAgent(right)) - Number(isRunningAgent(left));
      return running !== 0 ? running : Date.parse(right.updatedAt) - Date.parse(left.updatedAt);
    })
    .slice(0, limit);
}
