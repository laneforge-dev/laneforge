import { useState } from "react";

export type ExpandedDiffMode = "unified" | "split";

export const expandedDiffModeKey = "laneforge.diff.expandedMode";

function readExpandedDiffMode(): ExpandedDiffMode {
  try {
    return window.localStorage.getItem(expandedDiffModeKey) === "unified" ? "unified" : "split";
  } catch {
    return "split";
  }
}

function rememberExpandedDiffMode(mode: ExpandedDiffMode): void {
  try {
    window.localStorage.setItem(expandedDiffModeKey, mode);
  } catch {
    return;
  }
}

export function useExpandedDiffMode(): [ExpandedDiffMode, (mode: ExpandedDiffMode) => void] {
  const [mode, setMode] = useState(readExpandedDiffMode);
  const change = (next: ExpandedDiffMode) => {
    rememberExpandedDiffMode(next);
    setMode(next);
  };
  return [mode, change];
}
