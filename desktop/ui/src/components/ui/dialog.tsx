import * as React from "react"
import { cn } from "@/lib/utils"
import { t } from "@/i18n"
import { useFocusReturn } from "./focus-return"
import { ignoreToasterInteraction, OpenModalMarker } from "./toast-layer"
import { XIcon } from "lucide-react"
import { iconChipClass, iconChipInteractiveClass } from "./icon-chip"
import { DialogLayerMarker, type DialogLayer } from "./dialog-stack"
import { Dialog as DialogPrimitive } from "radix-ui"

import { Button } from "@/components/ui/button"

function Dialog({
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Root>) {
  return <DialogPrimitive.Root data-slot="dialog" {...props} />
}

function DialogTrigger({
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Trigger>) {
  return <DialogPrimitive.Trigger data-slot="dialog-trigger" {...props} />
}

function DialogPortal({
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Portal>) {
  return <DialogPrimitive.Portal data-slot="dialog-portal" {...props} />
}

function DialogClose({
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Close>) {
  return <DialogPrimitive.Close data-slot="dialog-close" {...props} />
}

function DialogOverlay({
  className,
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Overlay>) {
  return (
    <DialogPrimitive.Overlay
      data-slot="dialog-overlay"
      className={cn(
        "fixed inset-0 z-50 bg-black/60 data-[stacked=true]:bg-black/30 transition-[background-color] duration-base data-[state=open]:animate-fade-in data-[state=closed]:animate-fade-out",
        className
      )}
      {...props}
    />
  )
}

const submitScope = "[data-submit-scope], form"

function passSubmitKeyToContent(event: React.KeyboardEvent<HTMLDivElement>) {
  if (event.target !== event.currentTarget || event.key !== "Enter" || !(event.metaKey || event.ctrlKey) || event.defaultPrevented) {
    return
  }
  const { key, code, metaKey, ctrlKey } = event
  const forwarded = new KeyboardEvent("keydown", { key, code, metaKey, ctrlKey, bubbles: true, cancelable: true })
  if (event.currentTarget.querySelector(submitScope)?.dispatchEvent(forwarded) === false) {
    event.preventDefault()
  }
}

function DialogContent({
  className,
  children,
  showCloseButton = true,
  onOpenAutoFocus,
  onCloseAutoFocus,
  onPointerDownCapture,
  onKeyDownCapture,
  onFocusCapture,
  onInteractOutside,
  onKeyDown,
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Content> & {
  showCloseButton?: boolean
}) {
  const focusReturn = useFocusReturn({ onOpenAutoFocus, onCloseAutoFocus, onPointerDownCapture, onKeyDownCapture, onFocusCapture })
  const [layer, setLayer] = React.useState<DialogLayer>({ stacked: false, behind: false })

  return (
    <DialogPortal data-slot="dialog-portal">
      <DialogOverlay data-stacked={layer.stacked || undefined} />
      <DialogPrimitive.Content
        data-slot="dialog-content"
        data-behind={layer.behind || undefined}
        className={cn(
          "transition-[scale] duration-slow data-[behind=true]:scale-[0.96]",
          "fixed top-[50%] left-[50%] z-50 grid grid-cols-[minmax(0,1fr)] max-h-[calc(100vh-40px)] w-full max-w-[calc(100%-2rem)] translate-x-[-50%] translate-y-[-50%] gap-4 overflow-auto rounded-[var(--r-md)] bg-surface p-5 text-text shadow-overlay outline-none data-[state=open]:animate-panel-in data-[state=closed]:animate-panel-out sm:max-w-[450px]",
          className
        )}
        {...props}
        onInteractOutside={ignoreToasterInteraction(onInteractOutside)}
        onKeyDown={(event) => {
          onKeyDown?.(event)
          passSubmitKeyToContent(event)
        }}
        {...focusReturn}
      >
        <OpenModalMarker />
        <DialogLayerMarker onChange={setLayer} />
        {children}
        {showCloseButton && (
          <DialogPrimitive.Close
            data-slot="dialog-close"
            className={cn("absolute top-3 right-3", iconChipClass, iconChipInteractiveClass)}
          >
            <XIcon />
            <span className="sr-only">{t("common.close")}</span>
          </DialogPrimitive.Close>
        )}
      </DialogPrimitive.Content>
    </DialogPortal>
  )
}

function DialogHeader({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="dialog-header"
      className={cn("flex flex-col gap-1 text-left", className)}
      {...props}
    />
  )
}

function DialogFooter({
  className,
  showCloseButton = false,
  divided = false,
  children,
  ...props
}: React.ComponentProps<"div"> & {
  showCloseButton?: boolean
  divided?: boolean
}) {
  return (
    <div
      data-slot="dialog-footer"
      data-divided={divided || undefined}
      className={cn(
        "flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch",
        divided && "mt-1 border-t border-divider pt-4",
        className
      )}
      {...props}
    >
      {children}
      {showCloseButton && (
        <DialogPrimitive.Close asChild>
          <Button variant="outline">{t("common.close")}</Button>
        </DialogPrimitive.Close>
      )}
    </div>
  )
}

function DialogTitle({
  className,
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Title>) {
  return (
    <DialogPrimitive.Title
      data-slot="dialog-title"
      className={cn("text-[19px] font-bold tracking-[-.02em]", className)}
      {...props}
    />
  )
}

function DialogDescription({
  className,
  ...props
}: React.ComponentProps<typeof DialogPrimitive.Description>) {
  return (
    <DialogPrimitive.Description
      data-slot="dialog-description"
      className={cn("text-muted-foreground", className)}
      {...props}
    />
  )
}

export {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogOverlay,
  DialogPortal,
  DialogTitle,
  DialogTrigger,
}
