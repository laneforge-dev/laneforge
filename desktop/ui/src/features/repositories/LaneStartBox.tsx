import { useState, type FormEvent, type KeyboardEvent } from "react";
import { ChevronDown } from "lucide-react";
import type { AgentMode } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { BusyLabel } from "../../components/BusyLabel";
import { useAutoGrowTextarea } from "../../lib/useAutoGrowTextarea";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { useAgentBlockReason } from "../agentCatalog/agentActionGuard";
import { AttachButton } from "../agent/attachments/AttachButton";
import { pastedFiles } from "../agent/attachments/attachmentFiles";
import { AttachmentTray } from "../agent/attachments/AttachmentTray";
import type { AttachmentsController } from "../agent/attachments/useAttachments";
import { agentModes, modeLabels } from "../agents/modeLabels";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { startAgentInLane, startErrorMessage } from "./newLane";

interface LaneStartBoxProps {
  laneId: string;
  attachments: AttachmentsController;
}

export function LaneStartBox({ laneId, attachments }: LaneStartBoxProps) {
  const settings = useStore(settingsStore);
  const agentId = settings?.preferredAgent || null;
  const blocked = useAgentBlockReason(agentId);
  const [text, setText] = useState("");
  const [chosenMode, setChosenMode] = useState<AgentMode | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [starting, setStarting] = useState(false);
  const input = useAutoGrowTextarea(text);
  const mode = chosenMode ?? settings?.defaultMode ?? "acceptEdits";
  const empty = text.trim() === "";

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    const prompt = text.trim();
    if (prompt === "" || starting || attachments.uploading || blocked) {
      input.current?.focus();
      return;
    }

    setStarting(true);
    setError(null);
    try {
      await startAgentInLane(laneId, prompt, { mode, attachmentIds: attachments.readyIds });
      setText("");
      attachments.sent();
    } catch (failure) {
      setError(startErrorMessage(failure));
    } finally {
      setStarting(false);
      input.current?.focus();
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      void submit();
    }
  };

  return (
    <form
      onSubmit={submit}
      noValidate
      className="relative z-[4] mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none rounded-[var(--r-md)] border border-line-strong bg-raised p-3 shadow-[0_-12px_30px_color-mix(in_srgb,var(--bg)_82%,transparent)] focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring"
    >
      <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
      <label htmlFor="lane-start-prompt" className="sr-only">
        Start an agent in this lane
      </label>
      <textarea
        id="lane-start-prompt"
        ref={input}
        rows={1}
        value={text}
        placeholder="Describe the outcome you want, the constraints, and how to verify it"
        autoCapitalize="none"
        autoCorrect="off"
        spellCheck={false}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? "lane-start-prompt-error" : undefined}
        className="block max-h-60 min-h-[58px] w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint"
        onChange={(event) => {
          setText(event.target.value);
          setError(null);
        }}
        onKeyDown={onKeyDown}
        onPaste={(event) => {
          const files = pastedFiles(event);
          if (files.length > 0) {
            event.preventDefault();
            attachments.add(files);
          }
        }}
      />
      {error && (
        <p id="lane-start-prompt-error" role="alert" className="mb-2 text-xs text-warn">
          {error}
        </p>
      )}
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <AttachButton onFiles={attachments.add} />
          <span className="relative inline-flex">
            <select
              aria-label="Permission mode"
              value={mode}
              onChange={(event) => setChosenMode(event.target.value as AgentMode)}
              className="min-h-[30px] cursor-pointer appearance-none rounded-[6px] border-0 bg-transparent py-1 pr-7 pl-2 text-muted-foreground hover:text-text"
            >
              {agentModes.map((candidate) => (
                <option key={candidate} value={candidate}>
                  {modeLabels[candidate]}
                </option>
              ))}
            </select>
            <ChevronDown className="pointer-events-none absolute top-1/2 right-2 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
          </span>
        </div>
        <div className="ml-auto flex flex-none items-center gap-2">
          {agentId && <UsageLimitsIndicator agentId={agentId} />}
          <Button
            type="submit"
            variant="default"
            size="sm"
            className="min-w-20"
            title={blocked ?? undefined}
            disabled={Boolean(blocked) || starting || attachments.uploading || empty}
          >
            <BusyLabel busy={starting} label="Start agent ↑" busyLabel="Starting…" />
          </Button>
        </div>
      </div>
    </form>
  );
}
