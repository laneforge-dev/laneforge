import { useEffect, useId, useMemo, useRef, useState, type ReactNode, type Ref } from "react";
import { formatProblem, t, type MessageKey } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import type { AgentMode } from "../../api/types/agents";
import type { AnswerPendingInputRequest, PendingInput, PendingInputAction, PendingInputKind } from "../../api/types/pendingInputs";
import { ClampedPreview } from "../ClampedPreview";
import { MarkdownText } from "../MarkdownText";
import { relativeTime } from "../../lib/format";
import { resolvePendingInput } from "../../domain/pendingInputs/pendingInputs";
import { inputDraftKey } from "../../domain/drafts/drafts";
import { useComposer } from "../composer/useComposer";
import { PendingQuestionField, selectedAnswer, type QuestionSelection } from "./PendingQuestionField";
import { PathText } from "../PathText";
import { agentModeLabel } from "../../domain/lanes/modeLabels";
import { useStore } from "../../state/createStore";
import { agentEventsStore, agentsStore, radarStore } from "../../state/stores";
import { isLaneRoot, relativeToRoot } from "../../domain/timeline/laneFiles";
import { baseName } from "../../lib/paths";
import { ShieldQuestion } from "lucide-react";
import { Hint } from "../Hint";
import { StatusIcon } from "../StatusIcon";
import { ScrollableText } from "./ScrollableText";
import { useSettledActions } from "./useSettledActions";

interface PendingInputCardProps {
  input: PendingInput;
  headingRef?: Ref<HTMLHeadingElement>;
  shortcuts?: boolean;
  compact?: boolean;
  windowShortcuts?: boolean;
}

interface ShortcutKey {
  key: string;
  shiftKey: boolean;
  metaKey: boolean;
  ctrlKey: boolean;
  altKey: boolean;
  target: EventTarget | null;
  defaultPrevented: boolean;
  preventDefault: () => void;
}

function overlayOpen(): boolean {
  return document.querySelector("[role=dialog],[role=alertdialog],[role=menu],[role=listbox]") !== null;
}

interface ActionShortcut {
  parts: string[];
  keys: string;
}

const kindLabelKeys: Record<PendingInputKind, MessageKey> = {
  Approval: "pending.kind.Approval",
  Question: "pending.kind.Question",
  Plan: "pending.kind.Plan",
  Elicitation: "pending.kind.Elicitation"
};

const fileActions: ReadonlySet<PendingInputAction> = new Set(["EditFile", "WriteFile"]);

function useLaneRoot(input: PendingInput): string | null {
  const radar = useStore(radarStore);
  const cwd = useStore(agentsStore)[input.sessionId]?.cwd ?? null;
  return useMemo(
    () => Object.values(radar).flatMap((snapshot) => snapshot.lanes).find((lane) => lane.id === input.laneId)?.worktreePath ?? cwd,
    [radar, input.laneId, cwd]
  );
}

const allowOnceShortcut: ActionShortcut = { parts: ["A"], keys: "A" };
const allowForSessionShortcut: ActionShortcut = { parts: ["⇧", "A"], keys: "Shift+A" };
const denyShortcut: ActionShortcut = { parts: ["D"], keys: "D" };

function isTextEntry(target: EventTarget | null): boolean {
  return target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement || (target instanceof HTMLElement && target.isContentEditable);
}

function sameText(left: string, right: string): boolean {
  return left.trim().toLowerCase() === right.trim().toLowerCase();
}

const emptySelection: QuestionSelection = { selected: [], other: "" };
const planPreviewHeight = 240;

function useRepeatedApprovals(input: PendingInput): number {
  const events = useStore(agentEventsStore)[input.sessionId];
  return useMemo(() => {
    if (input.kind !== "Approval" || !input.canAllowForSession) {
      return 0;
    }

    return (events ?? []).filter(
      (event) =>
        event.kind === "InputResolved" &&
        event.inputResolution?.kind === "Approval" &&
        event.inputResolution.action === input.action &&
        event.inputResolution.decision === "Allow"
    ).length;
  }, [events, input.kind, input.canAllowForSession, input.action]);
}

export function PendingInputCard({ input, headingRef, shortcuts = false, windowShortcuts = false, compact = false }: PendingInputCardProps) {
  const id = useId();
  const root = useLaneRoot(input);
  const repeated = useRepeatedApprovals(input);
  const filePath = fileActions.has(input.action) && input.detail ? input.detail : null;
  const shownFile = filePath ? (relativeToRoot(root, filePath) ?? filePath) : null;
  const showFile = shownFile !== null && shownFile !== baseName(shownFile);
  const directory = input.workingDirectory && !isLaneRoot(root, input.workingDirectory) ? (relativeToRoot(root, input.workingDirectory) ?? input.workingDirectory) : null;
  const settled = useSettledActions(input);
  const [error, setError] = useState("");
  const composer = useComposer<AnswerPendingInputRequest>({
    draftKey: inputDraftKey(input.id),
    acceptsEmpty: true,
    send: ({ text }, answer) => resolvePendingInput(input.id, answer.decision === "Deny" && text ? { ...answer, message: text } : answer),
    onFailure: (failure) => setError(failure instanceof ApiError ? formatProblem(failure) : t("pending.updateFailed"))
  });
  const working = composer.sending;
  const [planMode, setPlanMode] = useState<AgentMode>("acceptEdits");
  const [selections, setSelections] = useState<Record<number, QuestionSelection>>({});
  const [detailOpen, setDetailOpen] = useState(false);
  const dense = compact && input.kind === "Approval";
  const detailLong = isLongDetail(input.detail);

  const submit = (answer: AnswerPendingInputRequest) => {
    if (!settled) {
      return;
    }

    setError("");
    void composer.submit(answer);
  };

  const allowOnce = () => submit({ decision: "Allow" });
  const allowForSession = () => submit({ decision: "AllowForSession" });
  const deny = () => submit({ decision: "Deny" });

  const action = (label: string, handler: () => void, variant: "default" | "outline" | "ghost" = "outline", shortcut?: ActionShortcut, hint?: string) => {
    const button = (
      <Button type="button" variant={variant} size={compact ? "sm" : "default"} disabled={working} aria-disabled={!settled || undefined} onClick={handler} aria-keyshortcuts={shortcuts && shortcut ? shortcut.keys : undefined}>
        {label}
      </Button>
    );
    const keys = shortcuts && shortcut ? shortcut.parts : undefined;
    if (!hint && !keys) {
      return button;
    }
    return (
      <Hint label={hint ? <span className="block max-w-72">{hint}</span> : null} keys={keys}>
        {button}
      </Hint>
    );
  };
  const sessionHint = dense && repeated > 0 ? t("pending.allowForSessionHint", { count: repeated }) : undefined;

  const handleShortcut = (event: ShortcutKey) => {
    if (!shortcuts || event.defaultPrevented || input.kind !== "Approval" || working || event.metaKey || event.ctrlKey || event.altKey || isTextEntry(event.target)) {
      return;
    }

    const key = event.key.toLowerCase();
    if (key === "a" && event.shiftKey && input.canAllowForSession) {
      allowForSession();
    } else if (key === "a" && !event.shiftKey) {
      allowOnce();
    } else if (key === "d" && !event.shiftKey) {
      deny();
    } else {
      return;
    }
    event.preventDefault();
  };

  const latestShortcut = useRef(handleShortcut);
  latestShortcut.current = handleShortcut;
  useEffect(() => {
    if (!windowShortcuts) {
      return;
    }

    const onKeyDown = (event: globalThis.KeyboardEvent) => {
      if (!event.isComposing && !overlayOpen()) {
        latestShortcut.current(event);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [windowShortcuts]);

  const actionsRef = useRef<HTMLDivElement>(null);
  const keepActionsInView = () => requestAnimationFrame(() => actionsRef.current?.scrollIntoView?.({ block: "nearest" }));

  const messageField = (label: string, placeholder: string) => (
    <label className="grid gap-1.5 text-xs font-medium text-muted-foreground">
      {label}
      <Textarea disabled={working} value={composer.text} placeholder={placeholder} onChange={(event) => composer.setText(event.target.value)} />
    </label>
  );

  let fields: ReactNode;
  let actions: ReactNode;
  switch (input.kind) {
    case "Approval":
      fields = null;
      actions = (
        <>
          {action(t("pending.deny"), deny, "ghost", denyShortcut)}
          {input.canAllowForSession && action(t("pending.allowForSession"), allowForSession, "outline", allowForSessionShortcut, sessionHint)}
          {action(t("pending.allowOnce"), allowOnce, "default", allowOnceShortcut)}
        </>
      );
      break;
    case "Question":
    case "Elicitation": {
      const questionAnswers = input.questions.map((question, index) => [
        question.question,
        selectedAnswer(question, selections[index] ?? emptySelection)
      ]);
      const canSubmit = questionAnswers.every(([, answer]) => answer);
      fields = input.questions.map((question, index) => (
        <PendingQuestionField
          key={index}
          question={question}
          questionShownAbove={input.questions.length === 1 && sameText(question.question, input.title)}
          value={selections[index] ?? emptySelection}
          onChange={(value) => setSelections((current) => ({ ...current, [index]: value }))}
        />
      ));
      actions = (
        <>
          {action(t("pending.decline"), deny, "ghost")}
          <Button
            type="button"
            variant="default"
            disabled={working || !canSubmit}
            aria-disabled={!settled || undefined}
            onClick={() => submit({ decision: "Allow", answers: Object.fromEntries(questionAnswers) })}
          >
            {input.questions.length > 0 ? t("pending.sendAnswers") : t("pending.accept")}
          </Button>
        </>
      );
      break;
    }
    case "Plan":
      fields = (
        <>
          {messageField(t("pending.revisionNotes"), t("pending.revisionPlaceholder"))}
          <div className="flex flex-wrap items-center justify-between gap-2 text-xs font-medium text-muted-foreground">
            <label htmlFor={`${id}-plan-mode`}>{t("pending.modeAfterApproval")}</label>
            <Select value={planMode} onValueChange={(value) => setPlanMode(value === "default" ? "default" : "acceptEdits")}>
              <SelectTrigger id={`${id}-plan-mode`} className="w-[220px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="acceptEdits">{agentModeLabel("acceptEdits")}</SelectItem>
                <SelectItem value="default">{agentModeLabel("default")}</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </>
      );
      actions = (
        <>
          {action(t("pending.keepPlanning"), deny, "ghost")}
          {action(t("pending.approvePlan"), () => submit({ decision: "Allow", planMode }), "default")}
        </>
      );
      break;
  }

  const sourceBadges = (
    <>
      {input.isSubagent && <Badge variant="secondary">{t("pending.subagent")}</Badge>}
      {input.source === "Hook" && <Badge variant="secondary">{t("pending.terminal")}</Badge>}
    </>
  );

  return (
    <article
      aria-labelledby={id}
      aria-busy={working}
      data-dense={dense || undefined}
      onKeyDown={windowShortcuts ? undefined : handleShortcut}
      className={cn("grid min-w-0 grid-cols-[minmax(0,1fr)] rounded-lg bg-raised/60", compact ? "gap-2 p-3" : "gap-3 p-3.5")}
    >
      {dense ? (
        <div className="flex min-w-0 items-center gap-2">
          <StatusIcon tone="warning" icon={ShieldQuestion} />
          <Hint label={<time dateTime={input.createdAt}>{relativeTime(input.createdAt)}</time>}>
            <h3 ref={headingRef} id={id} tabIndex={-1} className="min-w-0 max-w-full flex-none truncate font-medium">
              {input.title}
            </h3>
          </Hint>
          {input.reason && (
            <span data-pending-reason="" title={input.reason} className="min-w-0 shrink truncate text-muted-foreground">
              {`· ${input.reason}`}
            </span>
          )}
          {sourceBadges}
        </div>
      ) : (
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant="secondary">{t(kindLabelKeys[input.kind])}</Badge>
          {sourceBadges}
          <time className="ml-auto text-xs text-muted-foreground" dateTime={input.createdAt}>
            {relativeTime(input.createdAt)}
          </time>
        </div>
      )}
      {(!dense || showFile || directory) && (
      <div className="grid min-w-0 gap-1">
        {!dense && (
          <h3 ref={headingRef} id={id} tabIndex={-1} title={filePath ?? undefined} className="[overflow-wrap:anywhere]">
            {input.title}
          </h3>
        )}
        {showFile && (
          <p className="flex min-w-0 text-xs text-muted-foreground">
            <PathText path={shownFile} fullPath={filePath ?? undefined} />
          </p>
        )}
        {directory && (
          <p className="flex min-w-0 items-baseline gap-1 text-xs text-muted-foreground">
            <span className="flex-none">{t("pending.workingDirectoryLabel")}</span>
            <PathText path={directory} fullPath={input.workingDirectory ?? undefined} />
          </p>
        )}
      </div>
      )}
      {input.detail &&
        !filePath &&
        (input.kind === "Plan" ? (
          <ClampedPreview maxHeight={planPreviewHeight} moreLabel={t("pending.showFullPlan")}>
            <MarkdownText text={input.detail} />
          </ClampedPreview>
        ) : dense ? (
          <div className="grid min-w-0 justify-items-start gap-0.5">
            <div id={`${id}-detail`} className="w-full rounded-md bg-surface px-2.5 py-1.5">
              {detailOpen ? (
                <ScrollableText text={input.detail} />
              ) : (
                <code
                  data-clamped={detailLong ? "" : undefined}
                  className="selectable line-clamp-2 block max-h-10 overflow-hidden font-mono text-xs leading-5 whitespace-pre-wrap [overflow-wrap:anywhere]"
                >
                  {clampedDetail(input.detail)}
                </code>
              )}
            </div>
            {detailLong && (
              <Button
                type="button"
                variant="ghost"
                size="xs"
                className="h-auto min-h-0 px-0 py-0 text-xs font-normal text-muted-foreground hover:bg-transparent hover:text-text hover:shadow-none"
                aria-expanded={detailOpen}
                aria-controls={`${id}-detail`}
                onClick={() => setDetailOpen((open) => !open)}
              >
                {detailOpen ? t("common.showLess") : t("pending.showFullCommand")}
              </Button>
            )}
          </div>
        ) : (
          <div className="min-w-0 rounded-md bg-surface p-2.5">
            <ScrollableText text={input.detail} />
          </div>
        ))}
      {input.reason && !dense && <p className="text-muted-foreground [overflow-wrap:anywhere]">{input.reason}</p>}
      {input.kind === "Approval" && input.toolInput && toolInputAddsDetail(input.toolInput, [input.title, input.detail, input.reason, filePath, input.workingDirectory]) && (
        <Collapsible className="text-xs text-muted-foreground" onOpenChange={keepActionsInView}>
          <CollapsibleTrigger className="text-xs text-muted-foreground">{t("pending.toolInput")}</CollapsibleTrigger>
          <CollapsibleContent>
            <div className="mt-1 min-w-0 rounded-md bg-surface p-2.5">
              <ScrollableText text={formatToolInput(input.toolInput)} />
            </div>
          </CollapsibleContent>
        </Collapsible>
      )}
      {repeated > 0 && !dense && (
        <p data-testid="allow-for-session-hint" className="text-xs text-muted-foreground">
          {t("pending.allowForSessionHint", { count: repeated })}
        </p>
      )}
      {fields && (
        <fieldset disabled={working} className="m-0 grid min-w-0 gap-3 border-0 p-0">
          {fields}
        </fieldset>
      )}
      {error && (
        <p role="alert" className="text-warn">
          {error}
        </p>
      )}
      <div ref={actionsRef} className="flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">{actions}</div>
    </article>
  );
}

function toolInputAddsDetail(input: string, shown: ReadonlyArray<string | null | undefined>): boolean {
  let parsed: unknown;
  try {
    parsed = JSON.parse(input);
  } catch {
    return !shown.some((text) => text?.trim() === input.trim());
  }
  if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
    return true;
  }
  const visible = new Set(shown.flatMap((text) => (text ? [text.trim()] : [])));
  return Object.values(parsed).some((value) => !(typeof value === "string" && (value.trim() === "" || visible.has(value.trim()))));
}

const clampedDetailLines = 2;
const clampedDetailCharacters = 160;

function isLongDetail(detail: string | null): boolean {
  return detail !== null && (detail.split("\n").length > clampedDetailLines || detail.length > clampedDetailCharacters);
}

function clampedDetail(detail: string): string {
  const lines = detail.split("\n");
  if (lines.length <= clampedDetailLines) {
    return detail;
  }

  return `${lines.slice(0, clampedDetailLines).join("\n")} …`;
}

function formatToolInput(input: string): string {
  try {
    return JSON.stringify(JSON.parse(input), null, 2);
  } catch {
    return input;
  }
}
