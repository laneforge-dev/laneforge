import * as React from "react"
import { cn } from "@/lib/utils"
import { useFieldControl } from "./field-context"

function Input({ className, type, ...props }: React.ComponentProps<"input">) {
  return (
    <input
      type={type}
      autoCapitalize="none"
      autoCorrect="off"
      spellCheck={false}
      data-slot="input"
      className={cn(
        "min-h-9 w-full min-w-0 rounded-md border border-divider bg-raised/60 px-3 py-2 text-[13px] text-text outline-none placeholder:text-faint focus-border disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-destructive",
        className
      )}
      {...props}
      {...useFieldControl(props)}
    />
  )
}

export { Input }
