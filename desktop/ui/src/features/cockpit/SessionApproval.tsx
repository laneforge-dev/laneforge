import { useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import type { AnswerPendingInputRequest, PendingInput, PendingInputKind } from "../../api/types/pendingInputs";
import { Eyebrow } from "../../components/Eyebrow";
import { navigate } from "../../router/useRoute";
import { resolvePendingInput } from "../../state/pendingInputs";

interface SessionApprovalProps {
  input: PendingInput;
}

const kindLabels: Record<PendingInputKind, string> = {
  Approval: "Command approval",
  Question: "Question",
  Plan: "Plan review",
  Elicitation: "Input request",
  Idle: "Ready for a reply"
};

function approvalDetail(input: PendingInput): string | null {
  if (!input.toolInput) {
    return input.detail;
  }

  try {
    const parsed = JSON.parse(input.toolInput) as Record<string, unknown>;
    const value = parsed.command ?? parsed.file_path ?? parsed.path;
    return typeof value === "string" ? value : input.detail;
  } catch {
    return input.toolInput;
  }
}

export function SessionApproval({ input }: SessionApprovalProps) {
  const [working, setWorking] = useState(false);
  const detail = approvalDetail(input);

  const submit = async (answer: AnswerPendingInputRequest) => {
    setWorking(true);
    try {
      await resolvePendingInput(input.id, answer);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The request could not be answered.");
    } finally {
      setWorking(false);
    }
  };

  return (
    <section className="grid flex-none gap-2 rounded-sm border border-[color-mix(in_srgb,var(--accent)_55%,var(--line))] border-l-[3px] border-l-brand bg-[color-mix(in_srgb,var(--accent-soft)_42%,var(--surface))] p-3">
      <Eyebrow>{kindLabels[input.kind]}</Eyebrow>
      <strong>{input.title}</strong>
      {detail && <code className="rounded-[5px] bg-surface p-2 text-xs [overflow-wrap:anywhere]">{detail}</code>}
      <div className="flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">
        {input.kind === "Approval" ? (
          <>
            <Button disabled={working} onClick={() => void submit({ decision: "Deny" })}>
              Deny
            </Button>
            {input.canAllowForSession && (
              <Button disabled={working} onClick={() => void submit({ decision: "AllowForSession" })}>
                Allow for session
              </Button>
            )}
            <Button variant="default" disabled={working} onClick={() => void submit({ decision: "Allow" })}>
              Allow once
            </Button>
          </>
        ) : (
          <>
            <Button onClick={() => navigate({ name: "agent", id: input.sessionId })}>Inspect</Button>
            <Button variant="default" onClick={() => navigate({ name: "needs-you" })}>
              Answer
            </Button>
          </>
        )}
      </div>
    </section>
  );
}
