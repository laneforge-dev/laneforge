import { isTauri } from "../../api/hostConnection";
import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { folderName } from "../../lib/format";
import { responseExcerpt } from "./responseExcerpt";

const notificationTitle = "Laneforge · Needs you";
const excerptLength = 120;

export async function notifyPendingInput(input: PendingInput): Promise<void> {
  await notify(input.title);
}

export async function notifyUnreadResponse(session: AgentSession, text: string | null): Promise<void> {
  const name = session.title ?? folderName(session.cwd);
  const excerpt = text ? responseExcerpt(text, excerptLength) : null;
  await notify(excerpt ? `${name} finished: ${excerpt}` : `${name} finished a response`);
}

async function notify(body: string): Promise<void> {
  if (!isTauri() || document.hasFocus()) {
    return;
  }

  const { isPermissionGranted, requestPermission, sendNotification } = await import("@tauri-apps/plugin-notification");
  if (await isPermissionGranted() || await requestPermission() === "granted") {
    sendNotification({ title: notificationTitle, body });
  }
}
