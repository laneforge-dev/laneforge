import { t } from "@/i18n";
import type { LanePartner } from "./laneRows";
import { resolvePrompt } from "../laneGit/laneGitActions";

export function resolveConflictsPrompt(baseBranch: string, files: string[]): string {
  return resolvePrompt(baseBranch, files, t("repositories.lane.git.update.title"));
}

export function updateFromBasePrompt(baseBranch: string): string {
  return t("radar.lanes.prompt.update", { base: baseBranch });
}

export function checkOverlapsPrompt(partners: LanePartner[]): string {
  const lanes = partners
    .map((partner) => t("radar.lanes.prompt.checkLane", { lane: partner.label, files: partner.files.map((file) => `\`${file}\``).join(", ") }))
    .join("\n");
  return t("radar.lanes.prompt.check", { lanes });
}
