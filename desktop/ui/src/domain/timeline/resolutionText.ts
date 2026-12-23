import { modeLabel } from "../lanes/modeLabels";
import { relativeToRoot } from "./laneFiles";
import type { PendingInputResolution } from "../../api/types/pendingInputs";

function withMessage(text: string, message: string | null): string {
  return message ? `${text}: ${message}` : text;
}

export function resolutionText(resolution: PendingInputResolution, laneRoot: string | null = null): string {
  const subject = (resolution.subject ? relativeToRoot(laneRoot, resolution.subject) || resolution.subject : null) ?? resolution.toolName ?? "the request";
  const deny = resolution.decision === "Deny";
  switch (resolution.kind) {
    case "Question":
      return deny
        ? `Declined to answer: ${subject}`
        : `Answered: ${Object.entries(resolution.answers ?? {}).map(([question, answer]) => `${question} → ${answer}`).join("; ")}`;
    case "Plan":
      return deny ? withMessage("Kept planning", resolution.message) : `Approved the plan (${modeLabel(resolution.planMode ?? "acceptEdits")})`;
    default:
      if (deny) {
        return withMessage(`Denied ${subject}`, resolution.message);
      }

      return resolution.decision === "AllowForSession" ? `Allowed for this session: ${subject}` : `Allowed ${subject}`;
  }
}
