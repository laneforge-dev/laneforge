import { ChevronRight } from "lucide-react";
import { useState, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";

interface DisclosureProps {
  summary: ReactNode;
  children: ReactNode;
  tone?: "normal" | "error";
  defaultOpen?: boolean;
  trailing?: ReactNode;
  bare?: boolean;
}

export function Disclosure({ summary, children, tone = "normal", defaultOpen = false, trailing, bare = false }: DisclosureProps) {
  const [choice, setChoice] = useState<boolean | null>(null);
  const open = choice ?? defaultOpen;
  return (
    <Collapsible open={open} onOpenChange={setChoice} data-slot="disclosure" data-tone={tone} className="grid w-full min-w-0 gap-1">
      <div data-disclosure-row="" className="-ml-1.5 flex min-w-0 items-center gap-1">
        <CollapsibleTrigger asChild>
          <Button
            variant="ghost"
            className="flex min-h-7 w-full min-w-0 flex-1 items-center justify-start gap-1.5 rounded-md border-0 bg-transparent px-1.5 py-1 text-left text-[13px] font-normal whitespace-nowrap text-muted-foreground hover:bg-raised hover:text-text hover:shadow-none"
          >
            <ChevronRight
              className={cn("size-3.5 flex-none text-muted-foreground transition-[rotate] duration-base", open && "rotate-90")}
              strokeWidth={1.8}
              aria-hidden="true"
            />
            {summary}
          </Button>
        </CollapsibleTrigger>
        {trailing}
      </div>
      <CollapsibleContent className={cn("selectable min-w-0", bare ? "pl-5" : "ml-5 grid gap-2 rounded-lg bg-raised/60 p-3")}>{children}</CollapsibleContent>
    </Collapsible>
  );
}
