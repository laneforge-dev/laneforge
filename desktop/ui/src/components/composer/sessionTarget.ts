import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { sessionDraftKey } from "../../domain/drafts/drafts";
import { sendPrompt } from "../../state/actions";
import type { AttachmentsController } from "../attachments/useAttachments";
import type { ComposerTarget } from "./useComposer";

interface SessionTargetOptions {
  sessionId: string;
  attachments: AttachmentsController;
  blocked: string | null;
  toPrompt?: (text: string) => string;
}

export function sessionTarget({ sessionId, attachments, blocked, toPrompt = (text) => text }: SessionTargetOptions): ComposerTarget {
  return {
    draftKey: sessionDraftKey(sessionId),
    attachments,
    blocked,
    queuesMessages: true,
    send: ({ text, attachmentIds }) => sendPrompt(sessionId, toPrompt(text), attachmentIds),
    onFailure: (error) => {
      toast.error(error instanceof ApiError ? formatProblem(error) : t("cockpit.composer.sendFailed"));
    }
  };
}
