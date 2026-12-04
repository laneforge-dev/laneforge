import { useId, useState, type ReactNode, type Ref } from "react";
import { ArrowUpRight } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { Select } from "../../components/Select";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import type { AgentMode } from "../../api/types/agents";
import type { AnswerPendingInputRequest, PendingInput, PendingInputKind } from "../../api/types/pendingInputs";
import { MarkdownText } from "../../components/MarkdownText";
import { relativeTime } from "../../lib/format";
import { formatRoute } from "../../router/route";
import { resolvePendingInput } from "../../state/pendingInputs";
import { PendingQuestionField, selectedAnswer, type QuestionSelection } from "./PendingQuestionField";

interface PendingInputCardProps {
  input: PendingInput;
  sessionName?: string;
  headingRef?: Ref<HTMLHeadingElement>;
}

const kindLabels: Record<PendingInputKind, string> = {
  Approval: "Command approval",
  Question: "Question",
  Plan: "Plan review",
  Elicitation: "Input request",
  Idle: "Ready for a reply"
};

const emptySelection: QuestionSelection = { selected: [], other: "" };

export function PendingInputCard({ input, sessionName, headingRef }: PendingInputCardProps) {
  const id = useId();
  const [working, setWorking] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [planMode, setPlanMode] = useState<AgentMode>("acceptEdits");
  const [selections, setSelections] = useState<Record<number, QuestionSelection>>({});

  const submit = async (answer?: AnswerPendingInputRequest) => {
    if (working) {
      return;
    }

    setWorking(true);
    setError("");
    try {
      await resolvePendingInput(input.id, answer);
    } catch (error) {
      setError(error instanceof Error ? error.message : "The request could not be updated.");
    } finally {
      setWorking(false);
    }
  };

  const answerWithMessage = (decision: AnswerPendingInputRequest["decision"]) => {
    const text = message.trim();
    void submit(text ? { decision, message: text } : { decision });
  };

  const action = (label: string, handler: () => void, variant: "default" | "outline" | "ghost" = "outline") => (
    <Button type="button" variant={variant} disabled={working} onClick={handler}>{label}</Button>
  );

  const messageField = (label: string, placeholder: string) => (
    <label className="grid gap-1.5 text-xs font-medium text-muted-foreground">
      {label}
      <Textarea disabled={working} value={message} placeholder={placeholder} onChange={(event) => setMessage(event.target.value)} />
    </label>
  );

  let fields: ReactNode;
  let actions: ReactNode;
  switch (input.kind) {
    case "Approval":
      fields = messageField("Denial reason (optional)", "Tell the agent why you denied the request");
      actions = (
        <>
          {action("Deny", () => answerWithMessage("Deny"), "ghost")}
          {input.canAllowForSession && action("Allow for session", () => void submit({ decision: "AllowForSession" }), "outline")}
          {action("Allow once", () => void submit({ decision: "Allow" }), "default")}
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
          value={selections[index] ?? emptySelection}
          onChange={(value) => setSelections((current) => ({ ...current, [index]: value }))}
        />
      ));
      actions = (
        <>
          {action("Decline", () => void submit({ decision: "Deny" }), "ghost")}
          <Button
            type="button"
            variant="default"
            disabled={working || !canSubmit}
            onClick={() => void submit({ decision: "Allow", answers: Object.fromEntries(questionAnswers) })}
          >
            {input.questions.length > 0 ? "Send answers" : "Accept"}
          </Button>
        </>
      );
      break;
    }
    case "Plan":
      fields = (
        <>
          {messageField("Revision notes (optional)", "What should the agent change?")}
          <label className="flex flex-wrap items-center justify-between gap-2 text-xs font-medium text-muted-foreground">
            Mode after approval
            <Select
              className="w-[220px]"
              value={planMode}
              onChange={(event) => setPlanMode(event.target.value === "default" ? "default" : "acceptEdits")}
            >
              <option value="acceptEdits">Accept edits</option>
              <option value="default">Ask before edits</option>
            </Select>
          </label>
        </>
      );
      actions = (
        <>
          {action("Keep planning", () => answerWithMessage("Deny"), "ghost")}
          {action("Approve plan", () => void submit({ decision: "Allow", planMode }), "default")}
        </>
      );
      break;
    case "Idle":
      fields = input.source === "Managed" && (
        <Input
          aria-label="Reply to the agent"
          value={message}
          placeholder="Send a follow-up…"
          disabled={working}
          onChange={(event) => setMessage(event.target.value)}
          onKeyDown={(event) => {
            if (event.key === "Enter" && !event.nativeEvent.isComposing && message.trim()) {
              event.preventDefault();
              answerWithMessage("Allow");
            }
          }}
        />
      );
      actions = (
        <>
          {action("Dismiss", () => void submit(), "ghost")}
          {input.source === "Managed" && (
            <Button type="button" variant="default" disabled={working || !message.trim()} onClick={() => answerWithMessage("Allow")}>
              Send reply
            </Button>
          )}
        </>
      );
      break;
  }

  return (
    <article
      aria-labelledby={id}
      aria-busy={working}
      className={cn(
        "grid gap-3 rounded-[var(--r-md)] border border-line bg-surface p-4",
        input.kind === "Approval" && "border-l-[3px] border-l-brand"
      )}
    >
      <div className="flex flex-wrap items-center gap-2">
        <Badge className="uppercase">{kindLabels[input.kind]}</Badge>
        {input.isSubagent && <Badge variant="secondary">Subagent</Badge>}
        {input.source === "Hook" && <Badge variant="secondary">Terminal</Badge>}
        <time className="ml-auto text-xs text-muted-foreground" dateTime={input.createdAt}>
          {relativeTime(input.createdAt)}
        </time>
      </div>
      <div className="grid gap-1">
        <h3 ref={headingRef} id={id} tabIndex={-1} className="[overflow-wrap:anywhere]">
          {input.title}
        </h3>
        {sessionName && (
          <a
            href={formatRoute({ name: "agent", id: input.sessionId })}
            className="flex w-fit max-w-full items-center gap-1 text-muted-foreground hover:text-text"
          >
            <span className="truncate">{sessionName}</span>
            <ArrowUpRight aria-hidden="true" className="size-3 shrink-0" />
          </a>
        )}
      </div>
      {input.detail &&
        (input.kind === "Plan" || input.kind === "Idle" ? (
          <div className="max-h-72 overflow-auto rounded-[var(--r-md)] border border-line bg-raised px-4">
            <MarkdownText text={input.detail} />
          </div>
        ) : (
          <pre className="selectable m-0 max-h-40 overflow-auto rounded-[var(--r-md)] border border-line bg-raised p-4 text-xs whitespace-pre-wrap [overflow-wrap:anywhere]">
            {input.detail}
          </pre>
        ))}
      {input.reason && <p className="text-muted-foreground [overflow-wrap:anywhere]">{input.reason}</p>}
      {input.kind === "Approval" && input.toolInput && (
        <details className="text-xs text-muted-foreground">
          <summary className="cursor-pointer">Tool input</summary>
          <pre className="selectable mt-1 mb-0 max-h-48 overflow-auto rounded-sm border border-line bg-raised p-2.5 whitespace-pre-wrap [overflow-wrap:anywhere]">
            {formatToolInput(input.toolInput)}
          </pre>
        </details>
      )}
      <fieldset disabled={working} className="m-0 grid min-w-0 gap-3 border-0 p-0">
        {fields}
      </fieldset>
      {error && (
        <p role="alert" className="text-warn">
          {error}
        </p>
      )}
      <div className="flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">{actions}</div>
    </article>
  );
}

function formatToolInput(input: string): string {
  try {
    return JSON.stringify(JSON.parse(input), null, 2);
  } catch {
    return input;
  }
}
