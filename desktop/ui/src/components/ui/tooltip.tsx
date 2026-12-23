import * as React from "react"
import { cn } from "@/lib/utils"
import { focusCameFromKeyboardNavigation } from "@/lib/inputModality"
import { markTooltipEscape } from "@/lib/overlays"
import { Tooltip as TooltipPrimitive } from "radix-ui"

const ProviderPresentContext = React.createContext(false)
const TriggerRegistryContext = React.createContext<((element: HTMLElement | null) => void) | null>(null)

const openPopupSelector = '[aria-expanded="true"]:is([aria-haspopup]:not([aria-haspopup="false"]), [role="combobox"])'
const modifierKeys = new Set(["Shift", "Control", "Alt", "Meta", "CapsLock", "Fn"])

function TooltipProvider({
  delayDuration = 400,
  disableHoverableContent = true,
  ...props
}: React.ComponentProps<typeof TooltipPrimitive.Provider>) {
  return (
    <ProviderPresentContext.Provider value>
      <TooltipPrimitive.Provider
        data-slot="tooltip-provider"
        delayDuration={delayDuration}
        disableHoverableContent={disableHoverableContent}
        {...props}
      />
    </ProviderPresentContext.Provider>
  )
}

function opensPopup(trigger: HTMLElement | null): boolean {
  return trigger !== null && (trigger.matches(openPopupSelector) || trigger.querySelector(openPopupSelector) !== null)
}

const claimedPointerEvents = new WeakSet<Event>()
let pointerTrigger: HTMLElement | null = null

function claimPointer(event: React.PointerEvent<HTMLElement>) {
  if (!claimedPointerEvents.has(event.nativeEvent)) {
    claimedPointerEvents.add(event.nativeEvent)
    pointerTrigger = event.currentTarget
  }
}

function releasePointer(event: React.PointerEvent<HTMLElement>) {
  if (pointerTrigger === event.currentTarget) {
    pointerTrigger = null
  }
}

function hoversInnerTrigger(trigger: HTMLElement | null): boolean {
  return trigger !== null && pointerTrigger !== null && pointerTrigger !== trigger && pointerTrigger.isConnected && trigger.contains(pointerTrigger)
}

function usePopupOpen(trigger: HTMLElement | null): boolean {
  const [popupOpen, setPopupOpen] = React.useState(false)

  React.useEffect(() => {
    if (!trigger) {
      setPopupOpen(false)
      return
    }
    const update = () => setPopupOpen(opensPopup(trigger))
    update()
    const observer = new MutationObserver(update)
    observer.observe(trigger, { attributes: true, attributeFilter: ["aria-expanded", "aria-haspopup", "role"], subtree: true })
    return () => observer.disconnect()
  }, [trigger])

  return popupOpen
}

function Tooltip({
  open,
  defaultOpen = false,
  onOpenChange,
  ...props
}: React.ComponentProps<typeof TooltipPrimitive.Root>) {
  const hasProvider = React.useContext(ProviderPresentContext)
  const [trigger, setTrigger] = React.useState<HTMLElement | null>(null)
  const popupOpen = usePopupOpen(trigger)
  const [uncontrolledOpen, setUncontrolledOpen] = React.useState(defaultOpen)
  const requested = open ?? uncontrolledOpen

  const changeOpen = React.useCallback(
    (next: boolean) => {
      setUncontrolledOpen(next)
      onOpenChange?.(next)
    },
    [onOpenChange]
  )

  const handleOpenChange = (next: boolean) => {
    if (next && (opensPopup(trigger) || hoversInnerTrigger(trigger))) {
      return
    }
    changeOpen(next)
  }

  React.useEffect(() => {
    if (popupOpen && requested) {
      changeOpen(false)
    }
  }, [popupOpen, requested, changeOpen])

  React.useEffect(() => {
    if (!requested) {
      return
    }
    const closeOnKey = (event: KeyboardEvent) => {
      if (!modifierKeys.has(event.key)) {
        changeOpen(false)
      }
    }
    document.addEventListener("keydown", closeOnKey, true)
    return () => document.removeEventListener("keydown", closeOnKey, true)
  }, [requested, changeOpen])

  const root = (
    <TriggerRegistryContext.Provider value={setTrigger}>
      <TooltipPrimitive.Root data-slot="tooltip" open={requested && !popupOpen} onOpenChange={handleOpenChange} {...props} />
    </TriggerRegistryContext.Provider>
  )
  return hasProvider ? root : <TooltipProvider>{root}</TooltipProvider>
}

function assignRef<T>(ref: React.Ref<T> | undefined, value: T | null) {
  if (typeof ref === "function") {
    ref(value)
  } else if (ref) {
    ref.current = value
  }
}

function TooltipTrigger({
  ref,
  onFocus,
  onPointerMove,
  onPointerLeave,
  ...props
}: React.ComponentProps<typeof TooltipPrimitive.Trigger>) {
  const registerTrigger = React.useContext(TriggerRegistryContext)
  const setRef = React.useCallback(
    (element: HTMLButtonElement | null) => {
      registerTrigger?.(element)
      assignRef(ref, element)
    },
    [registerTrigger, ref]
  )

  const openOnlyForKeyboardNavigation = (event: React.FocusEvent<HTMLButtonElement>) => {
    onFocus?.(event)
    if (!focusCameFromKeyboardNavigation()) {
      event.preventDefault()
    }
  }

  const trackPointer = (event: React.PointerEvent<HTMLButtonElement>) => {
    claimPointer(event)
    onPointerMove?.(event)
  }

  const untrackPointer = (event: React.PointerEvent<HTMLButtonElement>) => {
    releasePointer(event)
    onPointerLeave?.(event)
  }

  return (
    <TooltipPrimitive.Trigger
      data-slot="tooltip-trigger"
      ref={setRef}
      onFocus={openOnlyForKeyboardNavigation}
      onPointerMove={trackPointer}
      onPointerLeave={untrackPointer}
      {...props}
    />
  )
}

const layerBelowSelector = '[role="dialog"], [role="alertdialog"], [role="menu"], [role="listbox"]'
const escapeForwardFrames = 30

function forwardEscapeOnceTooltipsAreGone(target: Element, framesLeft = escapeForwardFrames) {
  if (document.querySelector('[data-slot="tooltip-content"]') !== null && framesLeft > 0) {
    requestAnimationFrame(() => forwardEscapeOnceTooltipsAreGone(target, framesLeft - 1))
    return
  }
  const receiver = target.isConnected ? target : document.body
  receiver.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape", code: "Escape", bubbles: true, cancelable: true }))
}

function passEscapeToLayerBelow(event: KeyboardEvent) {
  if (event.defaultPrevented) {
    return
  }
  if (document.querySelector(layerBelowSelector) === null) {
    markTooltipEscape(event)
    return
  }
  const target = event.target instanceof Element ? event.target : document.body
  requestAnimationFrame(() => forwardEscapeOnceTooltipsAreGone(target))
}

function TooltipContent({
  className,
  sideOffset = 4,
  collisionPadding = 8,
  children,
  onEscapeKeyDown,
  ...props
}: React.ComponentProps<typeof TooltipPrimitive.Content>) {
  return (
    <TooltipPrimitive.Portal>
      <TooltipPrimitive.Content
        data-slot="tooltip-content"
        sideOffset={sideOffset}
        collisionPadding={collisionPadding}
        onEscapeKeyDown={(event) => {
          onEscapeKeyDown?.(event)
          passEscapeToLayerBelow(event)
        }}
        className={cn(
          "z-50 w-fit max-w-[280px] rounded-sm bg-text px-2 py-1 text-[11px] leading-[1.35] font-medium text-balance text-bg shadow-overlay data-[state=closed]:animate-tip-out data-[state=delayed-open]:animate-tip-in data-[state=instant-open]:animate-tip-in",
          className
        )}
        {...props}
      >
        {children}
      </TooltipPrimitive.Content>
    </TooltipPrimitive.Portal>
  )
}

export { Tooltip, TooltipTrigger, TooltipContent, TooltipProvider }
