import type { AgentSession } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import { runIsolated } from "../lib/runIsolated";

const resyncHandlers = new Set<() => void>();
const snapshotRefreshHandlers = new Set<() => Promise<void>>();
const initialLoaders = new Set<() => Promise<void>>();
const agentForgottenHandlers = new Set<(sessionId: string) => void>();
const agentChangedHandlers = new Set<(previous: AgentSession | undefined, session: AgentSession) => void>();
const radarChangedHandlers = new Set<(previous: RadarSnapshot | undefined, snapshot: RadarSnapshot) => void>();

function runEach<Arguments extends unknown[]>(
  label: string,
  handlers: ReadonlySet<(...args: Arguments) => void | Promise<void>>,
  ...args: Arguments
): void {
  handlers.forEach((handler) => runIsolated(label, () => handler(...args)));
}

export function registerResync(handler: () => void): void {
  resyncHandlers.add(handler);
}

export function runResync(): void {
  runEach("Resync hook", resyncHandlers);
}

export function registerSnapshotRefresh(handler: () => Promise<void>): void {
  snapshotRefreshHandlers.add(handler);
}

export function runSnapshotRefresh(): void {
  runEach("Snapshot refresh hook", snapshotRefreshHandlers);
}

export function registerInitialLoad(loader: () => Promise<void>): void {
  initialLoaders.add(loader);
}

export function initialLoads(): Promise<void>[] {
  return [...initialLoaders].map(async (loader) => loader());
}

export function registerAgentForgotten(handler: (sessionId: string) => void): void {
  agentForgottenHandlers.add(handler);
}

export function runAgentForgotten(sessionId: string): void {
  runEach("Agent forgotten hook", agentForgottenHandlers, sessionId);
}

export function registerAgentChanged(handler: (previous: AgentSession | undefined, session: AgentSession) => void): void {
  agentChangedHandlers.add(handler);
}

export function runAgentChanged(previous: AgentSession | undefined, session: AgentSession): void {
  runEach("Agent changed hook", agentChangedHandlers, previous, session);
}

export function registerRadarChanged(handler: (previous: RadarSnapshot | undefined, snapshot: RadarSnapshot) => void): void {
  radarChangedHandlers.add(handler);
}

export function runRadarChanged(previous: RadarSnapshot | undefined, snapshot: RadarSnapshot): void {
  runEach("Radar changed hook", radarChangedHandlers, previous, snapshot);
}
