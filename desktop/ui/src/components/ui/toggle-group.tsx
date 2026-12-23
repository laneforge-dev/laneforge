import * as React from "react"
import { cn } from "@/lib/utils"
import { ToggleGroup as ToggleGroupPrimitive } from "radix-ui"
import { SlidingIndicator, useSlidingIndicator } from "@/components/motion"

function ToggleGroup({
  className,
  children,
  ...props
}: React.ComponentProps<typeof ToggleGroupPrimitive.Root>) {
  const root = React.useRef<HTMLDivElement>(null)
  const indicator = useSlidingIndicator(root, { activeSelector: "[data-state=on]", selectionAttribute: "data-state" })

  return (
    <ToggleGroupPrimitive.Root
      ref={root}
      data-slot="toggle-group"
      className={cn(
        "relative inline-grid auto-cols-fr grid-flow-col gap-0.5 rounded-sm bg-surface p-[3px]",
        className
      )}
      {...props}
    >
      <SlidingIndicator state={indicator} variant="pill" />
      {children}
    </ToggleGroupPrimitive.Root>
  )
}

function ToggleGroupItem({
  className,
  ...props
}: React.ComponentProps<typeof ToggleGroupPrimitive.Item>) {
  return (
    <ToggleGroupPrimitive.Item
      data-slot="toggle-group-item"
      className={cn(
        "relative z-10 min-h-[30px] cursor-pointer rounded-sm px-3 py-1 text-[13px] whitespace-nowrap text-muted-foreground outline-none transition-colors hover:text-text focus-ring disabled:cursor-not-allowed disabled:opacity-50 data-[state=on]:text-text",
        className
      )}
      {...props}
    />
  )
}

export { ToggleGroup, ToggleGroupItem }
