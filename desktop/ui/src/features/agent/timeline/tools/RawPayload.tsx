import { ChevronRight } from "lucide-react";
import { useId, useState } from "react";
import { cn } from "@/lib/utils";
import { prettyJson } from "./jsonValues";
import { RawSection } from "./RawSection";

interface RawPayloadProps {
  input: string | null;
  result: string | null;
  resultData: string | null;
}

export function RawPayload({ input, result, resultData }: RawPayloadProps) {
  const [open, setOpen] = useState(false);
  const contentId = useId();
  if (!input && !result && !resultData) {
    return null;
  }

  return (
    <div className="mt-2">
      <button
        type="button"
        aria-expanded={open}
        aria-controls={contentId}
        onClick={() => setOpen((current) => !current)}
        className="inline-flex cursor-pointer items-center gap-1 rounded-[5px] px-1.5 py-0.5 text-xs text-muted-foreground hover:bg-raised hover:text-text"
      >
        <ChevronRight className={cn("size-3 transition-[rotate] duration-150", open && "rotate-90")} aria-hidden="true" />
        Raw payload
      </button>
      {open && (
        <div id={contentId} className="mt-1 grid gap-2">
          {input && <RawSection title="Input" text={prettyJson(input)} />}
          {result && <RawSection title="Result" text={result} />}
          {resultData && <RawSection title="Result data" text={prettyJson(resultData)} />}
        </div>
      )}
    </div>
  );
}
