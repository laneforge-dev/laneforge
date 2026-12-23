import type { LaneKind } from "./radar";

export interface LaneTokens {
  laneId: string;
  repositoryId: string;
  repositoryName: string;
  laneName: string;
  branch: string | null;
  kind: LaneKind;
  removed: boolean;
  agentId: string;
  tokens: number;
  costUsd: number | null;
  costEstimated: boolean;
}

export interface GetLaneTokensResponse {
  from: string;
  to: string;
  totalTokens: number;
  lanes: LaneTokens[];
}

export interface LaneTokensQuery {
  from: string;
  to?: string;
  agent?: string;
  repositoryId?: string;
}
