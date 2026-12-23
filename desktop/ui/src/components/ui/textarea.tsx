import * as React from "react"
import { cn } from "@/lib/utils"
import { useFieldControl } from "./field-context"

const maxHeight = 240

function Textarea({
  className,
  ref,
  onInput,
  ...props
}: React.ComponentProps<"textarea">) {
  const innerRef = React.useRef<HTMLTextAreaElement | null>(null)

  const resize = React.useCallback(() => {
    const element = innerRef.current
    if (!element) {
      return
    }
    element.style.height = "auto"
    element.style.height = `${Math.min(element.scrollHeight + 2, maxHeight)}px`
  }, [])

  React.useLayoutEffect(resize, [resize, props.value])

  const setRef = (element: HTMLTextAreaElement | null) => {
    innerRef.current = element
    if (typeof ref === "function") {
      ref(element)
    } else if (ref) {
      ref.current = element
    }
  }

  return (
    <textarea
      ref={setRef}
      autoCapitalize="none"
      autoCorrect="off"
      spellCheck={false}
      data-slot="textarea"
      className={cn(
        "flex min-h-[82px] w-full min-w-0 resize-none rounded-md border border-divider bg-raised/60 px-3 py-2 text-[13px] text-text outline-none placeholder:text-faint focus-border disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-destructive",
        className
      )}
      {...props}
      {...useFieldControl(props)}
      onInput={(event) => {
        resize()
        onInput?.(event)
      }}
    />
  )
}

export { Textarea }
