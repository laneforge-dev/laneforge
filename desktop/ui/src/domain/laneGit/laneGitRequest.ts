import type { ComponentType } from "react";
import type { LaneEntry } from "../lanes/laneModel";

export type LaneGitCommand = "commit" | "push" | "ship" | "update" | "abort";

export interface LaneGitRequest {
  id: number;
  laneId: string;
  command: LaneGitCommand;
}

export type LaneGitHost = ComponentType<{ entry: LaneEntry; request: LaneGitRequest }>;
