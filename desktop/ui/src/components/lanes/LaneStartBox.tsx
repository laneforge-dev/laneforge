import { isComposerSend } from "@/lib/composerKeys";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import { ReasonHint } from "../IconAction";
import { useMemo, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import type { AgentMode } from "../../api/types/agents";
import type { TaskContract } from "../../api/types/tasks";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { ArrowUp } from "lucide-react";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { displayTextToString } from "@/i18n/DisplayText";
import { useStore } from "../../state/createStore";
import { repositoriesStore, settingsStore } from "../../state/stores";
import { missingAgentReason, useAgentBlockReason } from "../../domain/agentCatalog/agentActionGuard";
import { catalogAgents, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { choiceRequest, useModelChoice } from "../../domain/agentModels/agentModels";
import { AgentModelPicker } from "../agents/AgentModelPicker";
import { AttachButton } from "../attachments/AttachButton";
import { AttachmentTray } from "../attachments/AttachmentTray";
import type { AttachmentsController } from "../attachments/useAttachments";
import { useComposer, type ComposerMessage } from "../composer/useComposer";
import { PermissionModeChip } from "../agents/PermissionModeChip";
import { TaskChipRow } from "../tasks/TaskChipRow";
import { isTaskPickerShortcut } from "../tasks/taskPickerShortcut";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { laneDraftKey, moveDraft, sessionDraftKey } from "../../domain/drafts/drafts";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { startAgentInLane, startErrorMessage, startTasksInLane } from "../../domain/lanes/newLane";
import { useTasks } from "../../domain/tasks/taskStore";
import { laneStartPromptId } from "./laneStartPrompt";

interface LaneStartBoxProps {
  lane: Pick<LaneEntry, "id" | "repositoryId" | "radarLane">;
  attachments: AttachmentsController;
  className?: string;
}

class SessionNotStartedError extends Error {}

function isOpen(task: TaskContract): boolean {
  return task.archivedAt === null && task.deletedAt === null;
}

export function LaneStartBox({ lane, attachments, className }: LaneStartBoxProps) {
  const laneId = lane.id;
  const settings = useStore(settingsStore);
  const repository = useStore(repositoriesStore).find((candidate) => candidate.id === lane.repositoryId);
  const { byId } = useTasks();
  const catalog = useAgentCatalog();
  const agents = catalogAgents(catalog);
  const { choice, setChoice } = useModelChoice();
  const agentId = choice.agentId || null;
  const agentBlocked = useAgentBlockReason(agentId);
  const [chosenMode, setChosenMode] = useState<AgentMode | null>(null);
  const [pickedIds, setPickedIds] = useState<string[] | null>(null);
  const [pickerOpen, setPickerOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const mode = chosenMode ?? settings?.defaultMode ?? "acceptEdits";
  const radarLaneId = lane.radarLane?.id;
  const linkedIds = useMemo(
    () =>
      Object.values(byId)
        .filter((task) => task.repositoryId === lane.repositoryId && isOpen(task) && task.laneIds.some((id) => id === laneId || id === radarLaneId))
        .sort((left, right) => left.number - right.number)
        .map((task) => task.id),
    [byId, lane.repositoryId, laneId, radarLaneId]
  );
  const tasks = (pickedIds ?? linkedIds).flatMap((id) => {
    const task = byId[id];
    return task && isOpen(task) ? [task] : [];
  });
  const startAgentId = agentId ?? agents[0]?.agentId ?? null;
  const blocked = agentBlocked ?? (tasks.length > 0 && !startAgentId ? missingAgentReason(catalog) : null);

  const startSession = async ({ text, attachmentIds }: ComposerMessage): Promise<string | null> => {
    if (tasks.length === 0) {
      const session = await startAgentInLane(laneId, text, { mode, attachmentIds, ...(agentId && { agentId, ...choiceRequest(choice) }) });
      return session.id;
    }

    if (!startAgentId) {
      throw new SessionNotStartedError(missingAgentReason(catalog));
    }

    const started = await startTasksInLane(
      laneId,
      tasks.map((task) => task.id),
      text,
      { agentId: startAgentId, mode, attachmentIds, ...(agentId === startAgentId && choiceRequest(choice)) }
    );
    if (started.error) {
      throw new SessionNotStartedError(displayTextToString(started.error));
    }

    return started.sessionId;
  };

  const composer = useComposer({
    draftKey: laneDraftKey(laneId),
    attachments,
    blocked,
    acceptsEmpty: tasks.length > 0,
    send: async (message) => {
      const sessionId = await startSession(message);
      if (sessionId) {
        moveDraft(laneDraftKey(laneId), sessionDraftKey(sessionId));
      }
      setPickedIds(null);
    },
    onFailure: (failure) => setError(failure instanceof SessionNotStartedError ? failure.message : startErrorMessage(failure))
  });
  const nothingToStart = composer.empty && tasks.length === 0;

  const chooseTasks = (next: readonly TaskContract[]) => {
    setPickedIds(next.map((task) => task.id));
    setError(null);
  };

  const submit = (event?: FormEvent) => {
    event?.preventDefault();
    if (composer.canSubmit && !composer.sending) {
      setError(null);
      void composer.submit();
    }
    input.current?.focus();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    if (isTaskPickerShortcut(event)) {
      event.preventDefault();
      setPickerOpen((current) => !current);
      return;
    }

    if (isComposerSend(event)) {
      event.preventDefault();
      submit();
    }
  };

  return (
    <form
      data-toast-clearance=""
      onSubmit={submit}
      noValidate
      className={cn("@container relative z-[4] flex-none rounded-lg border border-transparent bg-raised/60 p-3 focus-border-within", className ?? "mx-[clamp(16px,2.5vw,32px)] mb-4")}
    >
      <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
      <TaskChipRow
        label={t("repositories.startBox.tasks")}
        repository={repository}
        tasks={tasks}
        onChange={chooseTasks}
        pickerOpen={pickerOpen}
        onPickerOpenChange={setPickerOpen}
        onRemoved={() => input.current?.focus()}
        className="mb-2"
      />
      <label htmlFor={laneStartPromptId} className="sr-only">
        {t("repositories.startBox.label")}
      </label>
      <Textarea
        id={laneStartPromptId}
        ref={input}
        rows={1}
        value={composer.text}
        placeholder={t("repositories.startBox.placeholder")}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? "lane-start-prompt-error" : undefined}
        className="block max-h-60 min-h-[58px] w-full resize-none rounded-none border-0 bg-transparent p-0 text-[13px] text-text outline-none placeholder:text-faint"
        onChange={(event) => {
          composer.setText(event.target.value);
          setError(null);
        }}
        onKeyDown={onKeyDown}
        onPaste={composer.onPaste}
      />
      {error && (
        <p id="lane-start-prompt-error" role="alert" className="mb-2 text-xs text-destructive">
          {error}
        </p>
      )}
      <div className="flex min-w-0 items-center gap-1.5">
        <div className="focus-room flex min-w-0 flex-1 items-center gap-1 overflow-hidden">
          <AttachButton onFiles={attachments.add} />
          {agents.length > 0 && <AgentModelPicker value={choice} onChange={setChoice} shortcut />}
          <PermissionModeChip value={mode} onChange={setChosenMode} agentId={startAgentId} />
        </div>
        <div className="ml-auto flex flex-none items-center gap-2">
          {agentId && (
            <span className="hidden @[460px]:flex">
              <UsageLimitsIndicator agentId={agentId} />
            </span>
          )}
          <ReasonHint label={t("repositories.startBox.submit")} reason={blocked ?? (nothingToStart ? t("repositories.startBox.emptyReason") : null)} keys={keyParts({ key: "↵", mod: true })}>
            <Button
              type="submit"
              variant="default"
              size="icon-sm"
              aria-label={t("repositories.startBox.submit")}
              aria-keyshortcuts={ariaKeyShortcuts(keyParts({ key: "↵", mod: true }))}
              disabled={!composer.canSubmit}
              loading={composer.sending}
              loadingLabel={t("radar.prompt.busy")}
            >
              <ArrowUp aria-hidden="true" />
            </Button>
          </ReasonHint>
        </div>
      </div>
    </form>
  );
}
