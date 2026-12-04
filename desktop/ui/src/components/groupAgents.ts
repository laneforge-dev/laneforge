import type { AgentSession } from "../api/types/agents";
import type { Repository } from "../api/types/repositories";
import { baseName, isUnder, pathBefore, segments, segmentsAfter, trimSeparators } from "../lib/paths";
import { isRunningAgent, recentAgents } from "./recentAgents";

export interface AgentGroup {
  key: string;
  name: string;
  sessions: AgentSession[];
}

export const groupLimit = 5;
export const sessionsPerGroup = 3;

const claudeWorktrees = [".claude", "worktrees"];
const laneforgeWorktrees = [".laneforge", "worktrees"];

export function repositoryRoot(cwd: string): string {
  const lane = segmentsAfter(cwd, ...laneforgeWorktrees)?.[0];
  if (lane) {
    return `laneforge:${lane}`;
  }

  const inClaudeWorktree = Boolean(segmentsAfter(cwd, ...claudeWorktrees)?.length);
  return (inClaudeWorktree ? pathBefore(cwd, ...claudeWorktrees) : null) ?? trimSeparators(cwd);
}

function repositoryForRoot(root: string, repositories: Map<string, Repository>): Repository | undefined {
  const all = [...repositories.values()];
  if (root.startsWith("laneforge:")) {
    const named = all.filter((repository) => repository.name === root.slice("laneforge:".length));
    return named.length === 1 ? named[0] : undefined;
  }

  return all
    .filter((repository) => isUnder(root, repository.path))
    .sort((a, b) => b.path.length - a.path.length)[0];
}

function groupOf(session: AgentSession, repositories: Map<string, Repository>): { key: string; name: string } {
  const root = repositoryRoot(session.cwd);
  const repository =
    (session.repositoryId ? repositories.get(session.repositoryId) : undefined) ?? repositoryForRoot(root, repositories);
  if (repository) {
    return { key: `repo:${repository.id}`, name: repository.name };
  }

  return { key: `path:${root}`, name: root.startsWith("laneforge:") ? root.slice("laneforge:".length).replace(/-[0-9a-f]{32}$/, "") : baseName(root) };
}

export interface GroupLimits {
  groups: number;
  sessionsPerGroup: number;
}

export const sidebarLimits: GroupLimits = { groups: groupLimit, sessionsPerGroup };

export const noLimits: GroupLimits = { groups: Number.MAX_SAFE_INTEGER, sessionsPerGroup: Number.MAX_SAFE_INTEGER };

export function groupAgents(
  sessions: AgentSession[],
  repositories: Repository[],
  limits: GroupLimits = sidebarLimits,
  pinnedId: string | null = null
): AgentGroup[] {
  const byId = new Map(repositories.map((repository) => [repository.id, repository]));
  const groups = new Map<string, AgentGroup>();
  for (const session of recentAgents(sessions, Number.MAX_SAFE_INTEGER)) {
    const { key, name } = groupOf(session, byId);
    const group = groups.get(key) ?? { key, name, sessions: [] };
    group.sessions.push(session);
    groups.set(key, group);
  }

  const all = [...groups.values()];
  const pinnedGroup = pinnedId ? all.find((group) => group.sessions.some((session) => session.id === pinnedId)) : undefined;
  const shown = all.slice(0, limits.groups);
  if (pinnedGroup && !shown.includes(pinnedGroup)) {
    shown.push(pinnedGroup);
  }

  const limitedGroups = shown.map((group) => {
    const limited = group.sessions.slice(0, limits.sessionsPerGroup);
    const pinned = group.sessions.find((session) => session.id === pinnedId);
    return { ...group, sessions: pinned && !limited.includes(pinned) ? [...limited, pinned] : limited };
  });

  if (limits.groups === Number.MAX_SAFE_INTEGER) {
    return disambiguate(limitedGroups);
  }

  // Sidebar: choose what to show by recency, but present it in a stable order so rows do not jump as agents work.
  const ordered = limitedGroups
    .map((group) => ({ ...group, sessions: [...group.sessions].sort((a, b) => b.createdAt.localeCompare(a.createdAt)) }))
    .sort((a, b) => a.name.localeCompare(b.name, undefined, { sensitivity: "base" }) || a.key.localeCompare(b.key));
  return disambiguate(ordered);
}

function disambiguate(groups: AgentGroup[]): AgentGroup[] {
  const counts = new Map<string, number>();
  for (const group of groups) {
    const name = group.name.toLowerCase();
    counts.set(name, (counts.get(name) ?? 0) + 1);
  }

  return groups.map((group) => {
    if ((counts.get(group.name.toLowerCase()) ?? 0) < 2 || !group.key.startsWith("path:")) {
      return group;
    }

    const root = group.key.slice("path:".length);
    const parent = root.startsWith("laneforge:") ? root : segments(root).at(-2);
    return parent ? { ...group, name: `${group.name} (${parent})` } : group;
  });
}

export function hasRunning(group: AgentGroup): boolean {
  return group.sessions.some(isRunningAgent);
}
