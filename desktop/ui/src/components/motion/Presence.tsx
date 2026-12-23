import * as React from "react"
import { Slot } from "radix-ui"
import { firstFocusable } from "@/lib/focusRescue"
import { useLeavingItems } from "@/lib/motion"
import { cn } from "@/lib/utils"

type PresenceVariant = "fade" | "rise" | "panel" | "pop"

const presenceClasses: Record<PresenceVariant, { enter: string; exit: string }> = {
  fade: { enter: "animate-fade-in", exit: "animate-fade-out" },
  rise: { enter: "animate-rise-in", exit: "animate-rise-out" },
  panel: { enter: "animate-panel-in", exit: "animate-panel-out" },
  pop: { enter: "animate-pop-in", exit: "animate-pop-out" }
}

interface PresenceProps {
  className: string
  "data-presence": "leaving" | "present"
  "aria-hidden"?: "true"
  inert?: boolean
}

function presenceProps(variant: PresenceVariant, leaving: boolean, className?: string): PresenceProps {
  return {
    className: cn(className, leaving ? cn("pointer-events-none", presenceClasses[variant].exit) : presenceClasses[variant].enter),
    "data-presence": leaving ? "leaving" : "present",
    "aria-hidden": leaving ? "true" : undefined,
    inert: leaving || undefined
  }
}

type PresenceElement = "div" | "li" | "span"

interface PresenceListProps<T> {
  items: readonly T[]
  keyOf: (item: T) => string
  variant?: PresenceVariant
  as?: PresenceElement
  itemClassName?: string
  children: (item: T, leaving: boolean) => React.ReactNode
}

function PresenceList<T>({ items, keyOf, variant = "panel", as: Element = "div", itemClassName, children }: PresenceListProps<T>) {
  const present = useLeavingItems(items, keyOf)
  return present.map(({ item, leaving }) => (
    <Element key={keyOf(item)} {...presenceProps(variant, leaving, itemClassName)}>
      {children(item, leaving)}
    </Element>
  ))
}

const presentKey = "present"

function presentKeyOf(): string {
  return presentKey
}

interface PresenceOfProps {
  present: boolean
  variant?: PresenceVariant
  asChild?: boolean
  className?: string
  children: React.ReactNode
}

function Presence({ present, variant = "fade", asChild = false, className, children }: PresenceOfProps) {
  const shown = useLeavingItems(present ? [children] : [], presentKeyOf)
  const Element = asChild ? Slot.Root : "div"
  return shown.map(({ item, leaving }) => (
    <Element key={presentKey} {...presenceProps(variant, leaving, className)}>
      {item}
    </Element>
  ))
}

function firstPresentFocusable(container: ParentNode | null | undefined): HTMLElement | null {
  if (!container) {
    return null
  }
  for (const item of container.querySelectorAll<HTMLElement>(":scope > [data-presence=present]")) {
    const target = firstFocusable(item)
    if (target) {
      return target
    }
  }
  return null
}

export { Presence, PresenceList, firstPresentFocusable, presenceProps }
export type { PresenceVariant }
