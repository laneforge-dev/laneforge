import * as React from "react"
import { cn } from "@/lib/utils"
import { useFieldControl } from "./field-context"
import { CheckIcon, ChevronDownIcon } from "lucide-react"
import { Select as SelectPrimitive } from "radix-ui"

const TriggerRefContext = React.createContext<React.RefObject<HTMLButtonElement | null> | null>(null)

function Select({ ...props }: React.ComponentProps<typeof SelectPrimitive.Root>) {
  const trigger = React.useRef<HTMLButtonElement | null>(null)
  return (
    <TriggerRefContext.Provider value={trigger}>
      <SelectPrimitive.Root data-slot="select" {...props} />
    </TriggerRefContext.Provider>
  )
}

function SelectGroup({ ...props }: React.ComponentProps<typeof SelectPrimitive.Group>) {
  return <SelectPrimitive.Group data-slot="select-group" {...props} />
}

function SelectValue({ ...props }: React.ComponentProps<typeof SelectPrimitive.Value>) {
  return <SelectPrimitive.Value data-slot="select-value" {...props} />
}

function SelectTrigger({
  className,
  children,
  ref,
  ...props
}: React.ComponentProps<typeof SelectPrimitive.Trigger>) {
  const triggerRef = React.useContext(TriggerRefContext)
  const setRef = (element: HTMLButtonElement | null) => {
    if (triggerRef) {
      triggerRef.current = element
    }
    if (typeof ref === "function") {
      ref(element)
    } else if (ref) {
      ref.current = element
    }
  }

  return (
    <SelectPrimitive.Trigger
      ref={setRef}
      data-slot="select-trigger"
      className={cn(
        "flex min-h-9 w-full cursor-pointer items-center justify-between gap-2 rounded-md border border-divider bg-raised/60 py-2 pr-3 pl-[11px] text-left text-[13px] text-text outline-none focus-border disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-destructive data-[placeholder]:text-muted-foreground [&>span]:truncate [&>span>[role=img]]:mr-2 [&>span>[role=img]]:inline-block [&>span>[role=img]]:align-[-0.2em] [&>span>svg]:mr-2 [&>span>svg]:inline-block [&>span>svg]:align-[-0.2em]",
        className
      )}
      {...props}
      {...useFieldControl(props)}
    >
      {children}
      <SelectPrimitive.Icon asChild>
        <ChevronDownIcon aria-hidden="true" strokeWidth={1.8} className="size-4 shrink-0 text-muted-foreground" />
      </SelectPrimitive.Icon>
    </SelectPrimitive.Trigger>
  )
}

function SelectContent({
  className,
  children,
  position = "popper",
  sideOffset = 4,
  onCloseAutoFocus,
  ...props
}: React.ComponentProps<typeof SelectPrimitive.Content>) {
  const triggerRef = React.useContext(TriggerRefContext)
  const usedPointer = React.useRef(false)

  return (
    <SelectPrimitive.Portal>
      <SelectPrimitive.Content
        data-slot="select-content"
        onPointerDownCapture={() => {
          usedPointer.current = true
        }}
        onKeyDownCapture={() => {
          usedPointer.current = false
        }}
        onCloseAutoFocus={(event) => {
          onCloseAutoFocus?.(event)
          if (event.defaultPrevented || !usedPointer.current || !triggerRef?.current) {
            return
          }
          event.preventDefault()
          triggerRef.current.focus({ focusVisible: false } as FocusOptions)
        }}
        position={position}
        sideOffset={sideOffset}
        className={cn(
          "relative z-50 max-h-(--radix-select-content-available-height) min-w-[8rem] origin-(--radix-select-content-transform-origin) overflow-x-hidden overflow-y-auto rounded-[var(--r-md)] bg-surface text-text shadow-overlay pop-from-side data-[state=open]:animate-pop-in data-[state=closed]:animate-pop-out",
          position === "popper" && "max-w-(--radix-select-content-available-width) min-w-(--radix-select-trigger-width)",
          className
        )}
        {...props}
      >
        <SelectPrimitive.Viewport className="p-2">{children}</SelectPrimitive.Viewport>
      </SelectPrimitive.Content>
    </SelectPrimitive.Portal>
  )
}

function SelectLabel({ className, ...props }: React.ComponentProps<typeof SelectPrimitive.Label>) {
  return (
    <SelectPrimitive.Label
      data-slot="select-label"
      className={cn("px-2 py-1.5 text-xs text-muted-foreground", className)}
      {...props}
    />
  )
}

function SelectItem({
  className,
  children,
  ...props
}: React.ComponentProps<typeof SelectPrimitive.Item>) {
  return (
    <SelectPrimitive.Item
      data-slot="select-item"
      className={cn(
        "relative flex min-h-8 cursor-pointer items-center rounded-sm py-1.5 pr-8 pl-2 text-[13px] outline-hidden select-none focus:active-row data-[disabled]:pointer-events-none data-[disabled]:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
        className
      )}
      {...props}
    >
      <span className="absolute right-2 flex size-4 items-center justify-center">
        <SelectPrimitive.ItemIndicator>
          <CheckIcon className="size-4" />
        </SelectPrimitive.ItemIndicator>
      </span>
      <SelectPrimitive.ItemText className="flex min-w-0 items-center gap-2">{children}</SelectPrimitive.ItemText>
    </SelectPrimitive.Item>
  )
}

function SelectSeparator({ className, ...props }: React.ComponentProps<typeof SelectPrimitive.Separator>) {
  return (
    <SelectPrimitive.Separator
      data-slot="select-separator"
      className={cn("pointer-events-none -mx-2 my-1 h-px bg-text/10", className)}
      {...props}
    />
  )
}

export {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectLabel,
  SelectSeparator,
  SelectTrigger,
  SelectValue
}
