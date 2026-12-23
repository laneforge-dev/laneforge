import { createContext, useContext } from "react";
import type { LaneGitHost } from "../../../domain/laneGit/laneGitRequest";

export const LaneGitHostContext = createContext<LaneGitHost | null>(null);

export function useLaneGitHost(): LaneGitHost | null {
  return useContext(LaneGitHostContext);
}
