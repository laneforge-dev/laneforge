import { ChevronRight } from "lucide-react";
import type { ComponentProps, ReactNode } from "react";
import { Collapsible as CollapsiblePrimitive } from "radix-ui";
import { CollapseTrigger } from "@/components/motion/Collapse";
import { cn } from "@/lib/utils";

interface RepoGroupToggleProps extends Omit<ComponentProps<typeof CollapsiblePrimitive.CollapsibleTrigger>, "children"> {
  name: string;
  meta?: ReactNode;
  band?: boolean;
  children?: ReactNode;
}

export function RepoGroupToggle({ name, meta, band = false, className, children, ...props }: RepoGroupToggleProps) {
  return (
    <CollapseTrigger
      data-slot="repo-group-toggle"
      className={cn(
        "group flex min-h-8 max-w-full cursor-pointer items-center justify-start gap-2 rounded-sm bg-transparent pr-3 pl-2 text-text outline-none focus-ring hover:[&>svg]:text-text",
        band ? "min-h-10 w-full rounded-none bg-raised px-3" : "w-max",
        className
      )}
      {...props}
    >
      <ChevronRight
        className="size-4 flex-none text-muted-foreground transition-transform duration-base group-data-[state=open]:rotate-90"
        strokeWidth={1.8}
        aria-hidden="true"
      />
      <strong className="min-w-0 truncate text-sm" title={name}>{name}</strong>
      {meta && <small className="ml-1 flex-none text-xs text-muted-foreground">{meta}</small>}
      {children}
    </CollapseTrigger>
  );
}
