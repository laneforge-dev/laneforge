import { openLane } from "../../domain/lanes/newLane";
import { parseRoute } from "../../router/route";

export const laneStartPromptId = "lane-start-prompt";

const startPromptLimitMs = 3000;

export function focusLaneStartPrompt(): void {
  const startedAt = performance.now();
  const attempt = () => {
    const dialogOpen = document.querySelector("[role=dialog], [role=alertdialog]") !== null;
    const prompt = document.getElementById(laneStartPromptId);
    if (prompt && !dialogOpen) {
      prompt.focus();
    } else if (performance.now() - startedAt < startPromptLimitMs) {
      requestAnimationFrame(attempt);
    }
  };
  requestAnimationFrame(attempt);
}

export async function openLaneToStart(repositoryId: string, laneId: string): Promise<void> {
  await openLane(repositoryId, laneId);
  const shown = parseRoute(window.location.hash);
  if (shown.name === "lane" && shown.laneId === laneId) {
    focusLaneStartPrompt();
  }
}
