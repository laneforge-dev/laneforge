import * as React from "react"
import { ChevronRight } from "lucide-react"
import { Collapsible as CollapsiblePrimitive } from "radix-ui"
import { CollapseContent, CollapseRoot, CollapseTrigger } from "@/components/motion/Collapse"
import { cn } from "@/lib/utils"
import { iconChipClass } from "./icon-chip"

function Collapsible({
  ...props
}: React.ComponentProps<typeof CollapsiblePrimitive.Root>) {
  return <CollapseRoot data-slot="collapsible" {...props} />
}

function CollapsibleTrigger({
  className,
  children,
  asChild,
  ...props
}: React.ComponentProps<typeof CollapsiblePrimitive.CollapsibleTrigger>) {
  if (asChild) {
    return (
      <CollapseTrigger data-slot="collapsible-trigger" asChild className={className} {...props}>
        {children}
      </CollapseTrigger>
    )
  }

  return (
    <CollapseTrigger
      data-slot="collapsible-trigger"
      className={cn(
        "group flex min-h-8 w-full p-0 cursor-pointer items-center gap-2 rounded-sm text-left text-[13px] text-text outline-none focus-ring disabled:cursor-not-allowed disabled:opacity-50",
        className
      )}
      {...props}
    >
      {children}
      <span className={cn("ml-auto", iconChipClass)}>
        <ChevronRight
          aria-hidden="true"
          className="size-4 transition-transform duration-base group-data-[state=open]:rotate-90"
        />
      </span>
    </CollapseTrigger>
  )
}

function CollapsibleContent({
  className,
  ...props
}: React.ComponentProps<typeof CollapsiblePrimitive.CollapsibleContent>) {
  return <CollapseContent data-slot="collapsible-content" innerClassName={className} {...props} />
}

export { Collapsible, CollapsibleTrigger, CollapsibleContent }
