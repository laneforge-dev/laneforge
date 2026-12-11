import { useState, type FormEvent, type ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { useAutoGrowTextarea } from "../../lib/useAutoGrowTextarea";
import { startErrorMessage } from "./newLane";
import { BusyLabel } from "../../components/BusyLabel";

interface LanePromptProps {
  id: string;
  label: string;
  placeholder: string;
  submitLabel: string;
  busyLabel: string;
  hint?: ReactNode;
  extra?: (prompt: string) => ReactNode;
  onSubmit: (prompt: string) => Promise<void>;
}

export function LanePrompt({ id, label, placeholder, submitLabel, busyLabel, hint, extra, onSubmit }: LanePromptProps) {
  const [prompt, setPrompt] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const input = useAutoGrowTextarea(prompt);

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    if (busy) {
      return;
    }

    const text = prompt.trim();
    if (text === "") {
      setError("Write a prompt first.");
      return;
    }

    setBusy(true);
    setError(null);
    try {
      await onSubmit(text);
      setPrompt("");
    } catch (failure) {
      setError(startErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  };

  return (
    <form
      onSubmit={submit}
      noValidate
      className="rounded-[var(--r-md)] border border-line-strong bg-raised p-3 text-left focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring"
    >
      <label htmlFor={id} className="sr-only">
        {label}
      </label>
      <textarea
        id={id}
        ref={input}
        rows={1}
        value={prompt}
        placeholder={placeholder}
        autoCapitalize="none"
        autoCorrect="off"
        spellCheck={false}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${id}-error` : undefined}
        className="block max-h-60 min-h-[58px] w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint"
        onChange={(event) => {
          setPrompt(event.target.value);
          setError(null);
        }}
        onKeyDown={(event) => {
          if (event.key === "Enter" && (event.metaKey || event.ctrlKey)) {
            event.preventDefault();
            void submit();
          }
        }}
      />
      {error && (
        <p id={`${id}-error`} role="alert" className="mb-2 text-xs text-warn">
          {error}
        </p>
      )}
      <div className="flex flex-wrap items-center gap-2">
        {hint && <p className="mr-auto text-xs text-muted-foreground">{hint}</p>}
        {extra?.(prompt)}
        <Button type="submit" variant="default" size="sm" className={hint ? undefined : "ml-auto"} disabled={busy}>
          <BusyLabel busy={busy} label={submitLabel} busyLabel={busyLabel} />
        </Button>
      </div>
    </form>
  );
}
