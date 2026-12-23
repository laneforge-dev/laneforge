import { createStore } from "../../state/createStore";
import type { LaneEntry } from "../lanes/laneModel";

export interface ResolveRequest {
  lane: LaneEntry;
  baseBranch: string;
  fileCount: number | null;
  start: () => Promise<void>;
}

export const resolveRequestStore = createStore<ResolveRequest | null>(null);

export function openResolveRequest(request: ResolveRequest): void {
  resolveRequestStore.set(request);
}

export function closeResolveRequest(): void {
  resolveRequestStore.set(null);
}
