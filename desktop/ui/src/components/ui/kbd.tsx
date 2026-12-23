import * as React from "react"
import { cn } from "@/lib/utils"

function Kbd({ className, ...props }: React.ComponentProps<"kbd">) {
  return (
    <kbd
      data-slot="kbd"
      className={cn(
        "pointer-events-none inline-flex min-h-5 w-fit items-center justify-center gap-0.5 rounded-sm border border-line px-1.5 font-sans text-[11px] leading-none whitespace-nowrap text-muted-foreground select-none",
        "[&_svg:not([class*='size-'])]:size-3",
        "[[data-slot=tooltip-content]_&]:border-bg/30 [[data-slot=tooltip-content]_&]:text-bg",
        "[[data-slot=button][data-variant=default]_&]:border-primary-foreground/30 [[data-slot=button][data-variant=default]_&]:text-primary-foreground",
        className
      )}
      {...props}
    />
  )
}

function KbdGroup({ className, children, ...props }: React.ComponentProps<"span">) {
  const items = React.Children.toArray(children)

  return (
    <span data-slot="kbd-group" className={cn("inline-flex items-center gap-1", className)} {...props}>
      {items.map((item, index) => (
        <React.Fragment key={index}>
          {index > 0 && (
            <span aria-hidden="true" className="text-[11px] text-faint">
              +
            </span>
          )}
          {item}
        </React.Fragment>
      ))}
    </span>
  )
}

export { Kbd, KbdGroup }
