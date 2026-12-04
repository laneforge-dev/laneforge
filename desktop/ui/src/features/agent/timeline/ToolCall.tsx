import { Disclosure } from "./Disclosure";

const codeClass =
  "mt-2 max-h-80 overflow-auto rounded-[5px] bg-bg p-2 font-mono text-xs whitespace-pre-wrap [word-break:break-word]";

interface ToolCallProps {
  name: string;
  input: string | null;
  result: string | null;
  isError: boolean;
}

export function ToolCall({ name, input, result, isError }: ToolCallProps) {
  return (
    <Disclosure
      tone={isError ? "error" : "normal"}
      summary={
        <span className="grid min-w-0 flex-1 gap-0.5">
          <strong className="flex items-center gap-2">
            {name}
            {isError && <small className="font-normal text-warn">failed</small>}
          </strong>
          <small className="truncate font-mono text-muted-foreground">{preview(input)}</small>
        </span>
      }
    >
      {input && <pre className={codeClass}>{pretty(input)}</pre>}
      {result && <pre className={codeClass}>{result}</pre>}
    </Disclosure>
  );
}

function preview(input: string | null): string {
  if (!input) {
    return "";
  }

  try {
    const parsed = JSON.parse(input) as Record<string, unknown>;
    const first = parsed.command ?? parsed.file_path ?? parsed.path ?? parsed.pattern ?? parsed.query ?? Object.values(parsed)[0];
    return typeof first === "string" ? first : "";
  } catch {
    return input.slice(0, 80);
  }
}

function pretty(input: string): string {
  try {
    return JSON.stringify(JSON.parse(input), null, 2);
  } catch {
    return input;
  }
}
