import { isComposerSend } from "@/lib/composerKeys";
import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { toast } from "sonner";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { ArrowUp, Slash } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Hint } from "@/components/Hint";
import { Textarea } from "@/components/ui/textarea";
import { t } from "@/i18n";
import { formatCost } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { changeAgentMode, changeAgentModel, clearAgent, stopAgent } from "../../state/actions";
import { AgentModelPicker } from "../../components/agents/AgentModelPicker";
import { modelName, useAgentModels, type ModelChoice } from "../../domain/agentModels/agentModels";
import { agentModeHint, agentModeLabel, isAgentMode } from "../../domain/lanes/modeLabels";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { AgentModeChip } from "./AgentModeChip";
import { isRunningAgent } from "../../domain/lanes/recentAgents";
import { useStopAgent } from "../../components/agents/useStopAgent";
import { lastPrompt, observedModel, usageTotals } from "./agentActivity";
import {
  commandQuery,
  exactCommand,
  findMode,
  matchCommands,
  matchModes,
  modeQuery,
  agentCommandText,
  type ChatCommand
} from "./chatCommands";
import { openLimitsPanel } from "../../state/limitsPanel";
import { UsageLimitsIndicator } from "../../components/usageLimits/UsageLimitsIndicator";
import { ChatHelpDialog } from "./ChatHelpDialog";
import { IconAction } from "../../components/IconAction";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { SlashCommandMenu, type SlashMenuItem } from "./SlashCommandMenu";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { AttachButton } from "../../components/attachments/AttachButton";
import { AttachmentTray } from "../../components/attachments/AttachmentTray";
import type { AttachmentsController } from "../../components/attachments/useAttachments";
import { sessionTarget } from "../../components/composer/sessionTarget";
import { useComposer } from "../../components/composer/useComposer";
import { readsDuringTurn } from "../../domain/timeline/orderPrompts";
import { useAgentBlockReason } from "../../domain/agentCatalog/agentActionGuard";
import { problemText } from "./problemText";
import type { PendingInputKind } from "../../api/types/pendingInputs";
import { pendingComposerCopy } from "../../domain/pendingInputs/pendingComposer";
import { SendHint } from "./SendHint";
import { sessionDraftKey, writeDraft } from "../../domain/drafts/drafts";
import { useFocusAfterAttach } from "./useFocusAfterAttach";
import { takeOverLostTextFocus } from "@/lib/focusRescue";

export interface PromptBoxProps {
  session: AgentSession;
  events: AgentEvent[];
  context: LaneContext | null;
  attachments: AttachmentsController;
  pending?: PendingInputKind | null;
}

function formatTokens(count: number): string {
  return count >= 1000 ? `${(count / 1000).toFixed(1)}k` : String(count);
}

export function PromptBox({ session, events, context, attachments, pending = null }: PromptBoxProps) {
  const agentLabel = useAgentLabel();
  const pendingCopy = pendingComposerCopy(pending);
  const blocked = useAgentBlockReason(session.agentId);
  const composer = useComposer(sessionTarget({ sessionId: session.id, attachments, blocked, toPrompt: agentCommandText }));
  const { text, setText } = composer;
  const [helpOpen, setHelpOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(0);
  const [menuDismissed, setMenuDismissed] = useState(text !== "");
  const [confirming, setConfirming] = useState<"end" | "clear" | null>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const setAsideDraft = useRef("");
  const working = isRunningAgent(session);
  const { stopping, stop } = useStopAgent(session);
  const models = useAgentModels();
  const observed = observedModel(events);
  const observedName = observed ? modelName({ agentId: session.agentId, model: observed, effort: null }, models) : null;

  useFocusAfterAttach(input, session.id, attachments.items.length);

  useEffect(() => {
    if (input.current) {
      takeOverLostTextFocus(input.current);
    }
  }, []);

  useEffect(
    () => () => {
      if (setAsideDraft.current !== "") {
        writeDraft(sessionDraftKey(session.id), setAsideDraft.current);
        setAsideDraft.current = "";
      }
    },
    [session.id]
  );

  const end = async () => {
    try {
      await stopAgent(session.id);
    } catch (error) {
      toast.error(problemText(error, t("agent.session.endFailed")));
    }
  };

  const clear = async () => {
    try {
      await clearAgent(session.id);
    } catch (error) {
      toast.error(problemText(error, t("agent.prompt.clearFailed")));
    }
  };

  const openCommands = () => {
    if (commandQuery(text) === null && modeQuery(text) === null) {
      setAsideDraft.current = text;
    }
    setText("/");
    setActiveIndex(0);
    setMenuDismissed(false);
    input.current?.focus();
  };

  const takeSetAsideDraft = () => {
    const draft = setAsideDraft.current;
    setAsideDraft.current = "";
    return draft;
  };

  const switchMode = async (argument: string) => {
    setText(takeSetAsideDraft());
    setMenuDismissed(false);
    const mode = findMode(argument);
    if (!mode) {
      toast.error(t("agent.prompt.unknownMode", { mode: argument }));
      return;
    }

    if (mode === session.mode) {
      return;
    }

    try {
      await changeAgentMode(session.id, mode);
    } catch (error) {
      toast.error(problemText(error, t("agent.prompt.modeFailed")));
    }
  };

  const switchModel = async (choice: ModelChoice) => {
    try {
      await changeAgentModel(session.id, { model: choice.model, effort: choice.effort });
    } catch (error) {
      toast.error(problemText(error, t("agentModel.changeFailed")));
    }
  };

  const run = (command: ChatCommand, argument = "") => {
    if (command.name === "mode") {
      if (argument === "") {
        setText("/mode ");
        setActiveIndex(0);
        setMenuDismissed(false);
        input.current?.focus();
      } else {
        void switchMode(argument);
      }
      return;
    }

    setText(takeSetAsideDraft());
    setMenuDismissed(false);
    if (attachments.items.length > 0) {
      toast.message(t("agent.prompt.attachmentsKept"));
    }

    switch (command.name) {
      case "clear":
        setConfirming("clear");
        break;
      case "stop":
        if (working) {
          void stop();
        } else {
          toast.message(t("agent.prompt.notWorking"));
        }
        break;
      case "end":
        setConfirming("end");
        break;
      case "diff":
        if (context) {
          navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: null });
        } else {
          toast.message(t("agent.prompt.noLane"));
        }
        break;
      case "cost": {
        const tokens = usageTotals(events);
        toast.info(t("agent.prompt.cost", { cost: formatCost(session.totalCostUsd), input: formatTokens(tokens.input), output: formatTokens(tokens.output) }), { id: `cost-${session.id}` });
        break;
      }
      case "usage":
        openLimitsPanel();
        break;
      case "help":
        setHelpOpen(true);
        break;
    }
  };

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    if (!composer.canSubmit) {
      input.current?.focus();
      return;
    }

    const parsed = exactCommand(text.trim());
    if (parsed) {
      run(parsed.command, parsed.argument);
      return;
    }

    const delivery = composer.submit();
    const setAside = takeSetAsideDraft();
    if (setAside !== "") {
      setText(setAside);
    }
    input.current?.focus();
    await delivery;
  };

  const modeArgument = modeQuery(text);
  const commandArgument = commandQuery(text);
  const matches: SlashMenuItem[] = menuDismissed
    ? []
    : modeArgument !== null
      ? matchModes(modeArgument).map((mode) => ({
          id: `mode-${mode}`,
          label: agentModeLabel(mode),
          description: agentModeHint(mode, session.agentId),
          current: mode === session.mode,
          pick: () => void switchMode(mode)
        }))
      : commandArgument !== null
        ? matchCommands(commandArgument, working).map((command) => ({
            id: command.name,
            label: `/${command.name}`,
            description: t(command.description),
            pick: () => run(command)
          }))
        : [];
  const menuOpen = matches.length > 0;
  const menuIndex = Math.min(activeIndex, matches.length - 1);

  useEffect(() => {
    const onMenu = (event: Event) => {
      if ((event as CustomEvent<string>).detail === "send-prompt") {
        void submit();
      }
    };
    window.addEventListener("laneforge:menu", onMenu);
    return () => window.removeEventListener("laneforge:menu", onMenu);
  });

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    if (menuOpen) {
      switch (event.key) {
        case "ArrowDown":
          event.preventDefault();
          setActiveIndex((index) => (index + 1) % matches.length);
          return;
        case "ArrowUp":
          event.preventDefault();
          setActiveIndex((index) => (index - 1 + matches.length) % matches.length);
          return;
        case "Enter":
        case "Tab":
          event.preventDefault();
          matches[menuIndex].pick();
          return;
        case "Escape":
          event.preventDefault();
          if (setAsideDraft.current === "") {
            setMenuDismissed(true);
          } else {
            setText(takeSetAsideDraft());
          }
          return;
      }
    }

    switch (event.key) {
      case "Enter":
        if (isComposerSend(event)) {
          event.preventDefault();
          void submit();
        }
        break;
      case "ArrowUp": {
        const previous = text === "" ? lastPrompt(events) : null;
        if (previous) {
          event.preventDefault();
          setText(previous);
        }
        break;
      }
      case "Escape":
        if (working) {
          event.preventDefault();
          void stop();
        }
        break;
    }
  };

  return (
    <form
      data-toast-clearance=""
      onSubmit={submit}
      className="relative z-[4] mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none rounded-lg bg-raised/60 p-3 focus-border-within"
    >
      {menuOpen && (
        <SlashCommandMenu
          label={modeArgument !== null ? t("agent.prompt.modes") : t("agent.prompt.commands")}
          items={matches}
          activeIndex={menuIndex}
          onHover={setActiveIndex}
        />
      )}
      <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
      <label htmlFor="prompt-box-input" className="sr-only">
        {t("agent.prompt.label")}
      </label>
      <Textarea
        id="prompt-box-input"
        ref={input}
        rows={1}
        value={text}
        placeholder={pendingCopy ? pendingCopy.placeholder : working ? t(readsDuringTurn(session.agentId) ? "agent.prompt.placeholderWorkingSteer" : "agent.prompt.placeholderWorking", { agent: agentLabel(session.agentId) }) : t("agent.prompt.placeholder", { agent: agentLabel(session.agentId) })}
        aria-autocomplete="list"
        aria-controls={menuOpen ? "slash-command-menu" : undefined}
        aria-activedescendant={menuOpen ? `slash-command-${matches[menuIndex].id}` : undefined}
        className="block max-h-60 min-h-[58px] w-full resize-none rounded-none border-0 bg-transparent p-0 text-[13.5px] text-text outline-none placeholder:text-faint"
        onChange={(event) => {
          setText(event.target.value === "" && text === "/" ? takeSetAsideDraft() : event.target.value);
          setActiveIndex(0);
          setMenuDismissed(false);
        }}
        onKeyDown={onKeyDown}
        onPaste={composer.onPaste}
      />
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-1">
          <AttachButton onFiles={attachments.add} />
          <AgentModelPicker
            value={{ agentId: session.agentId, model: session.model ?? null, effort: session.effort ?? null }}
            lockedAgentId={session.agentId}
            currentModelName={observedName}
            onChange={(choice) => void switchModel(choice)}
            shortcut
          />
          <AgentModeChip
            agent={agentLabel(session.agentId)}
            agentId={session.agentId}
            mode={isAgentMode(session.mode) ? session.mode : null}
            unknownLabel={session.mode ?? t("agent.mode.unknown")}
            onChange={(mode) => void switchMode(mode)}
            onReturnFocus={() => input.current?.focus()}
          />
          <IconAction
            label={t("agent.prompt.slashTooltip")}
            accessibleLabel={t("agent.prompt.slash")}
            keys={["/"]}
            size="icon-sm"
            onClick={openCommands}
          >
            <Slash aria-hidden="true" />
          </IconAction>
        </div>
        <div className="ml-auto flex flex-none items-center gap-2">
          {blocked && (
            <span className="max-w-72 truncate text-xs text-muted-foreground" title={blocked} data-testid="composer-blocked">
              {blocked}
            </span>
          )}
          <UsageLimitsIndicator agentId={session.agentId} />
          {working && (
            <Hint label={null} keys={[t("agent.prompt.escKey")]}>
              <Button type="button" variant="outline" size="sm" className="min-w-16" aria-keyshortcuts="Escape" onClick={() => void stop()} loading={stopping} loadingLabel={t("agent.prompt.stopping")}>
                {t("agent.prompt.stop")}
              </Button>
            </Hint>
          )}
          <SendHint label={pendingCopy ? pendingCopy.send : t("cockpit.composer.send")} reason={blocked ?? null} hint={pendingCopy ? pendingCopy.hint : working ? t("agent.prompt.sendWhileWorkingHint", { agent: agentLabel(session.agentId) }) : null}>
            <Button
              type="submit"
              variant={working ? "outline" : "default"}
              size="icon-sm"
              className="rounded-full"
              aria-label={pendingCopy ? pendingCopy.send : t("cockpit.composer.send")}
              loading={composer.sending}
              loadingLabel={t("cockpit.composer.sending")}
              disabled={!composer.canSubmit}
            >
              <ArrowUp aria-hidden="true" />
            </Button>
          </SendHint>
        </div>
      </div>
      <ChatHelpDialog open={helpOpen} onOpenChange={setHelpOpen} />
      <ConfirmDialog
        open={confirming !== null}
        title={t(confirming === "clear" ? "agent.prompt.clearConfirmTitle" : "agent.session.endConfirmTitle")}
        body={t(confirming === "clear" ? "agent.prompt.clearConfirmBody" : "agent.session.endConfirmBody")}
        confirmLabel={t(confirming === "clear" ? "agent.prompt.clearConfirm" : "agent.session.end")}
        tone={confirming === "clear" ? "primary" : "danger"}
        onConfirm={() => {
          const action = confirming;
          setConfirming(null);
          void (action === "clear" ? clear() : end());
        }}
        onCancel={() => setConfirming(null)}
      />
    </form>
  );
}
