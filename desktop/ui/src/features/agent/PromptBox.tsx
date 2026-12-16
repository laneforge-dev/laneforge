import { useEffect, useState, type FormEvent, type KeyboardEvent } from "react";
import { toast } from "sonner";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { Kbd } from "@/components/ui/kbd";
import { ChevronDown } from "lucide-react";
import { formatCost } from "../../lib/format";
import { useAutoGrowTextarea } from "../../lib/useAutoGrowTextarea";
import { navigate } from "../../router/useRoute";
import { changeAgentMode, clearAgent, interruptAgent, sendPrompt, stopAgent } from "../../state/actions";
import { agentModes, isAgentMode, modeLabels } from "../agents/modeLabels";
import { isWorking, lastPrompt, usageTotals } from "./agentActivity";
import {
  commandQuery,
  exactCommand,
  findMode,
  matchCommands,
  matchModes,
  modeQuery,
  type ChatCommand
} from "./chatCommands";
import { showUsageLimits } from "../usageLimits/showUsageLimits";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { ChatHelpDialog } from "./ChatHelpDialog";
import { SlashCommandMenu, type SlashMenuItem } from "./SlashCommandMenu";
import type { LaneContext } from "./timeline/laneFiles";
import { AttachButton } from "./attachments/AttachButton";
import { pastedFiles } from "./attachments/attachmentFiles";
import { AttachmentTray } from "./attachments/AttachmentTray";
import type { AttachmentsController } from "./attachments/useAttachments";
import { BusyLabel } from "../../components/BusyLabel";
import { useAgentBlockReason } from "../agentCatalog/agentActionGuard";

export interface PromptBoxProps {
  session: AgentSession;
  events: AgentEvent[];
  context: LaneContext | null;
  attachments: AttachmentsController;
}

function formatTokens(count: number): string {
  return count >= 1000 ? `${(count / 1000).toFixed(1)}k` : String(count);
}

export function PromptBox({ session, events, context, attachments }: PromptBoxProps) {
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const [stopping, setStopping] = useState(false);
  const [helpOpen, setHelpOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(0);
  const [menuDismissed, setMenuDismissed] = useState(false);
  const blocked = useAgentBlockReason(session.agentId);
  const input = useAutoGrowTextarea(text);
  const working = isWorking(session);

  useEffect(() => {
    if (!working) {
      setStopping(false);
    }
  }, [working]);

  const interrupt = async () => {
    if (!working || stopping) {
      return;
    }

    setStopping(true);
    try {
      await interruptAgent(session.id);
    } catch (error) {
      setStopping(false);
      toast.error(error instanceof Error ? error.message : "The agent could not be stopped.");
    }
  };

  const end = async () => {
    try {
      await stopAgent(session.id);
      toast.success("Session ended. Send a message to resume it.");
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The session could not be ended.");
    }
  };

  const clear = async () => {
    try {
      await clearAgent(session.id);
      toast.success("Conversation cleared. The next message starts fresh.");
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The conversation could not be cleared.");
    }
  };

  const switchMode = async (argument: string) => {
    setText("");
    setMenuDismissed(false);
    const mode = findMode(argument);
    if (!mode) {
      toast.error(`Unknown mode "${argument}". Use acceptEdits, plan or default.`);
      return;
    }

    if (mode === session.mode) {
      toast(`Already in mode: ${modeLabels[mode]}.`);
      return;
    }

    try {
      await changeAgentMode(session.id, mode);
      toast.success(`Mode: ${modeLabels[mode]}. Applies from the next turn.`);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The mode could not be changed.");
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

    setText("");
    setMenuDismissed(false);
    switch (command.name) {
      case "clear":
        void clear();
        break;
      case "stop":
        if (working) {
          void interrupt();
        } else {
          toast("The agent isn't working right now.");
        }
        break;
      case "end":
        void end();
        break;
      case "diff":
        if (context) {
          navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: null });
        } else {
          toast("This agent has no lane with changes yet.");
        }
        break;
      case "radar":
        if (session.repositoryId) {
          navigate({ name: "repositories", repositoryId: session.repositoryId });
        } else {
          toast("This agent isn't in a registered repository.");
        }
        break;
      case "cost": {
        const tokens = usageTotals(events);
        toast(`This session: ${formatCost(session.totalCostUsd)} · ${formatTokens(tokens.input)} in, ${formatTokens(tokens.output)} out`);
        break;
      }
      case "usage":
        void showUsageLimits(session.agentId);
        break;
      case "help":
        setHelpOpen(true);
        break;
    }
  };

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    const prompt = text.trim();
    const attachmentIds = attachments.readyIds;
    if ((prompt === "" && attachmentIds.length === 0) || sending || attachments.uploading || blocked) {
      input.current?.focus();
      return;
    }

    const parsed = exactCommand(prompt);
    if (parsed) {
      run(parsed.command, parsed.argument);
      return;
    }

    setSending(true);
    try {
      await sendPrompt(session.id, prompt, attachmentIds);
      setText("");
      attachments.sent();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The message could not be sent.");
    } finally {
      setSending(false);
      input.current?.focus();
    }
  };

  const modeArgument = modeQuery(text);
  const commandArgument = commandQuery(text);
  const matches: SlashMenuItem[] = menuDismissed
    ? []
    : modeArgument !== null
      ? matchModes(modeArgument).map((mode) => ({
          id: `mode-${mode}`,
          label: mode,
          description: modeLabels[mode],
          current: mode === session.mode,
          pick: () => void switchMode(mode)
        }))
      : commandArgument !== null
        ? matchCommands(commandArgument).map((command) => ({
            id: command.name,
            label: `/${command.name}`,
            description: command.description,
            pick: () => run(command)
          }))
        : [];
  const menuOpen = matches.length > 0;
  const menuIndex = Math.min(activeIndex, matches.length - 1);

  useEffect(() => {
    const onMenu =(event: Event) => {
      switch ((event as CustomEvent<string>).detail) {
        case "send-prompt":
          void submit();
          break;
        case "stop-agent":
          void interrupt();
          break;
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
          setMenuDismissed(true);
          return;
      }
    }

    switch (event.key) {
      case "Enter":
        if (!event.shiftKey) {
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
          void interrupt();
        }
        break;
    }
  };

  return (
    <form
      onSubmit={submit}
      className="relative z-[4] mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none rounded-[var(--r-md)] border border-line-strong bg-raised p-3 shadow-[0_-12px_30px_color-mix(in_srgb,var(--bg)_82%,transparent)] focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring"
    >
      {menuOpen && (
        <SlashCommandMenu
          label={modeArgument !== null ? "Modes" : "Commands"}
          items={matches}
          activeIndex={menuIndex}
          onHover={setActiveIndex}
        />
      )}
      <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
      <label htmlFor="prompt-box-input" className="sr-only">
        Message the agent
      </label>
      <textarea
        id="prompt-box-input"
        ref={input}
        rows={1}
        value={text}
        placeholder={working ? "Message the agent (it will read it after this turn)" : "Message the agent"}
        autoCapitalize="none"
        autoCorrect="off"
        spellCheck={false}
        aria-autocomplete="list"
        aria-controls={menuOpen ? "slash-command-menu" : undefined}
        aria-activedescendant={menuOpen ? `slash-command-${matches[menuIndex].id}` : undefined}
        className="block max-h-60 min-h-[58px] w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint"
        onChange={(event) => {
          setText(event.target.value);
          setActiveIndex(0);
          setMenuDismissed(false);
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
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <AttachButton onFiles={attachments.add} />
          <span className="relative inline-flex">
            <select
              aria-label="Permission mode"
              value={isAgentMode(session.mode) ? session.mode : "default"}
              onChange={(event) => void switchMode(event.target.value)}
              className="min-h-[30px] cursor-pointer appearance-none rounded-[6px] border-0 bg-transparent py-1 pr-7 pl-2 text-muted-foreground hover:text-text"
            >
              {agentModes.map((mode) => (
                <option key={mode} value={mode}>
                  {modeLabels[mode]}
                </option>
              ))}
            </select>
            <ChevronDown className="pointer-events-none absolute top-1/2 right-2 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
          </span>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={() => {
              setText("/");
              setMenuDismissed(false);
              input.current?.focus();
            }}
          >
            / Commands
          </Button>
        </div>
        <div className="ml-auto flex flex-none items-center gap-2">
          <UsageLimitsIndicator agentId={session.agentId} />
          {working ? (
            <Button type="button" variant="quietDanger" size="sm" className="min-w-20" onClick={() => void interrupt()} disabled={stopping}>
              <BusyLabel busy={stopping} label="Stop" busyLabel="Stopping…" />
              <Kbd>esc</Kbd>
            </Button>
          ) : (
            <Button type="submit" variant="default" size="sm" className="min-w-20" title={blocked ?? undefined} disabled={Boolean(blocked) || sending || attachments.uploading || (text.trim() === "" && attachments.readyIds.length === 0)}>
              <BusyLabel busy={sending} label="Send ↑" busyLabel="Sending…" />
            </Button>
          )}
        </div>
      </div>
      <ChatHelpDialog open={helpOpen} onOpenChange={setHelpOpen} />
    </form>
  );
}
