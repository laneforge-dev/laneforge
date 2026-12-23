import { ChevronRight } from "lucide-react";
import { useState } from "react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { t } from "@/i18n";
import { prettyJson } from "../../../../domain/timeline/tools/jsonValues";
import { RawSection } from "./RawSection";

interface RawPayloadProps {
  input: string | null;
  result: string | null;
  resultData: string | null;
}

export function RawPayload({ input, result, resultData }: RawPayloadProps) {
  const [open, setOpen] = useState(false);
  if (!input && !result && !resultData) {
    return null;
  }

  return (
    <Collapsible open={open} onOpenChange={setOpen} className="mt-2">
      <CollapsibleTrigger asChild>
        <Button
          variant="ghost"
          size="xs"
          className="min-h-0 gap-1 rounded-md border-0 px-1.5 py-0.5 text-xs font-normal text-muted-foreground hover:bg-raised hover:text-text hover:shadow-none"
        >
          <ChevronRight className={cn("size-3 transition-[rotate] duration-base", open && "rotate-90")} aria-hidden="true" />
          {t("agent.timeline.raw.toggle")}
        </Button>
      </CollapsibleTrigger>
      <CollapsibleContent className="grid gap-2 pt-1">
        {input && <RawSection title={t("agent.timeline.raw.input")} text={prettyJson(input)} />}
        {result && <RawSection title={t("agent.timeline.raw.result")} text={result} />}
        {resultData && <RawSection title={t("agent.timeline.raw.resultData")} text={prettyJson(resultData)} />}
      </CollapsibleContent>
    </Collapsible>
  );
}
