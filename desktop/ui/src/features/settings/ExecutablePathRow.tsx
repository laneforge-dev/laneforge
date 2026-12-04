import { useEffect, useState, type KeyboardEvent, type ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { SettingsRow } from "./SettingsRow";
import { pickFile } from "./pickFile";

interface ExecutablePathRowProps {
  id: string;
  label: string;
  executable: string;
  value: string | null;
  detected?: DetectedPath;
  error?: string | null;
  onCommit: (path: string | null) => void;
}

export type DetectedPath = { state: "checking" } | { state: "found"; path: string } | { state: "missing" } | { state: "unavailable" };

function describe(executable: string, value: string | null, detected: DetectedPath | undefined): ReactNode {
  if (value) {
    return "Custom path";
  }

  switch (detected?.state) {
    case "checking":
      return `Looking for ${executable}…`;
    case "found":
      return (
        <>
          Found at <span className="font-mono text-[11px] break-all" title={detected.path}>
            {detected.path}
          </span>
        </>
      );
    case "missing":
      return `Not found. Install ${executable} or choose its path.`;
    default:
      return `Laneforge looks for ${executable} automatically`;
  }
}

export function ExecutablePathRow({ id, label, executable, value, detected, error, onCommit }: ExecutablePathRowProps) {
  const [draft, setDraft] = useState(value ?? "");

  useEffect(() => setDraft(value ?? ""), [value]);

  const commit = (next: string) => {
    const path = next.trim() || null;
    if (path !== (value ?? null)) {
      onCommit(path);
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "Enter") {
      event.currentTarget.blur();
    } else if (event.key === "Escape") {
      setDraft(value ?? "");
    }
  };

  const choose = async () => {
    const path = await pickFile(`Choose the ${executable} executable`);
    if (path) {
      setDraft(path);
      commit(path);
    }
  };

  return (
    <SettingsRow
      label={label}
      htmlFor={id}
      description={describe(executable, value, detected)}
      error={error}
    >
      <Input
        id={id}
        value={draft}
        placeholder="Auto-detect"
        spellCheck={false}
        aria-invalid={error ? true : undefined}
        className="w-64 font-mono text-xs"
        onChange={(event) => setDraft(event.target.value)}
        onBlur={(event) => commit(event.target.value)}
        onKeyDown={onKeyDown}
      />
      <Button variant="outline" onClick={() => void choose()}>
        Choose…
      </Button>
    </SettingsRow>
  );
}
