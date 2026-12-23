import { t, type MessageKey } from "@/i18n";
import type { PendingInputKind } from "../../api/types/pendingInputs";

interface PendingComposerCopy {
  placeholder: string;
  send: string;
  hint: string;
}

type PendingCopyKeys = Record<keyof PendingComposerCopy, MessageKey>;

const approvalKeys: PendingCopyKeys = {
  placeholder: "cockpit.composer.pendingPlaceholder",
  send: "cockpit.composer.denyAndSend",
  hint: "cockpit.composer.denyAndSendHint"
};

const questionKeys: PendingCopyKeys = {
  placeholder: "cockpit.composer.questionPlaceholder",
  send: "cockpit.composer.sendReply",
  hint: "cockpit.composer.sendReplyHint"
};

const planKeys: PendingCopyKeys = {
  placeholder: "cockpit.composer.planPlaceholder",
  send: "cockpit.composer.sendFeedback",
  hint: "cockpit.composer.sendFeedbackHint"
};

const keysByKind: Record<PendingInputKind, PendingCopyKeys> = {
  Approval: approvalKeys,
  Question: questionKeys,
  Elicitation: questionKeys,
  Plan: planKeys
};

export function pendingComposerCopy(kind: PendingInputKind | null | undefined): PendingComposerCopy | null {
  if (!kind) {
    return null;
  }

  const keys = keysByKind[kind];
  return { placeholder: t(keys.placeholder), send: t(keys.send), hint: t(keys.hint) };
}
