import * as React from "react"
import { cn } from "@/lib/utils"
import { t } from "@/i18n"
import { XIcon } from "lucide-react"
import { Drawer as DrawerPrimitive } from "vaul"
import { iconChipClass, iconChipInteractiveClass } from "./icon-chip"
import { ignoreToasterInteraction, OpenModalMarker } from "./toast-layer"

type SheetSide = "top" | "right" | "bottom" | "left"

const SheetSideContext = React.createContext<SheetSide>("right")

function Sheet({
  side = "right",
  ...props
}: Omit<
  React.ComponentProps<typeof DrawerPrimitive.Root>,
  "direction" | "snapPoints" | "fadeFromIndex" | "activeSnapPoint" | "setActiveSnapPoint"
> & { side?: SheetSide }) {
  return (
    <SheetSideContext.Provider value={side}>
      <DrawerPrimitive.Root data-slot="sheet" direction={side} {...props} />
    </SheetSideContext.Provider>
  )
}

function SheetTrigger({
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Trigger>) {
  return <DrawerPrimitive.Trigger data-slot="sheet-trigger" {...props} />
}

function SheetClose({
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Close>) {
  return <DrawerPrimitive.Close data-slot="sheet-close" {...props} />
}

function SheetContent({
  className,
  children,
  showCloseButton = true,
  closeLabel = t("common.close"),
  onInteractOutside,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Content> & {
  showCloseButton?: boolean
  closeLabel?: string
}) {
  const side = React.useContext(SheetSideContext)

  return (
    <DrawerPrimitive.Portal data-slot="sheet-portal">
      <DrawerPrimitive.Overlay
        data-slot="sheet-overlay"
        className="fixed inset-0 z-50 bg-black/60"
      />
      <DrawerPrimitive.Content
        data-slot="sheet-content"
        data-side={side}
        className={cn(
          "fixed z-50 flex flex-col gap-4 bg-surface p-5 text-text shadow-overlay outline-none",
          side === "right" && "inset-y-0 right-0 h-full w-[min(92vw,420px)]",
          side === "left" && "inset-y-0 left-0 h-full w-[min(92vw,420px)]",
          side === "top" && "inset-x-0 top-0 max-h-[85vh] rounded-b-[var(--r-md)]",
          side === "bottom" && "inset-x-0 bottom-0 max-h-[85vh] rounded-t-[var(--r-md)]",
          className
        )}
        {...props}
        onInteractOutside={ignoreToasterInteraction(onInteractOutside)}
      >
        <OpenModalMarker />
        {children}
        {showCloseButton && (
          <DrawerPrimitive.Close
            data-slot="sheet-close"
            className={cn("absolute top-3 right-3", iconChipClass, iconChipInteractiveClass)}
          >
            <XIcon />
            <span className="sr-only">{closeLabel}</span>
          </DrawerPrimitive.Close>
        )}
      </DrawerPrimitive.Content>
    </DrawerPrimitive.Portal>
  )
}

function SheetHeader({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="sheet-header"
      className={cn("flex flex-col gap-1 pr-8 text-left", className)}
      {...props}
    />
  )
}

function SheetFooter({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="sheet-footer"
      className={cn("mt-auto flex flex-wrap justify-end gap-2 border-t border-divider pt-4", className)}
      {...props}
    />
  )
}

function SheetTitle({
  className,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Title>) {
  return (
    <DrawerPrimitive.Title
      data-slot="sheet-title"
      className={cn("text-[19px] font-bold tracking-[-.02em]", className)}
      {...props}
    />
  )
}

function SheetDescription({
  className,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Description>) {
  return (
    <DrawerPrimitive.Description
      data-slot="sheet-description"
      className={cn("text-muted-foreground", className)}
      {...props}
    />
  )
}

export {
  Sheet,
  SheetTrigger,
  SheetClose,
  SheetContent,
  SheetHeader,
  SheetFooter,
  SheetTitle,
  SheetDescription,
}
