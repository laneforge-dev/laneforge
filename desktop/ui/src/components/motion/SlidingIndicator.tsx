import * as React from "react"
import { cn } from "@/lib/utils"
import { prefersReducedMotion } from "@/lib/motion"

interface IndicatorBox {
  left: number
  top: number
  width: number
  height: number
}

interface IndicatorState {
  box: IndicatorBox | null
  animate: boolean
}

interface SlidingIndicatorOptions {
  activeSelector: string
  selectionAttribute: string
}

type SlidingIndicatorVariant = "underline" | "pill" | "bar" | "edge-bar"

function offsetWithin(container: HTMLElement, element: HTMLElement): { left: number; top: number } {
  let left = 0
  let top = 0
  let current: Element | null = element
  while (current instanceof HTMLElement && current !== container) {
    left += current.offsetLeft
    top += current.offsetTop
    current = current.offsetParent
    if (!(current instanceof HTMLElement) || !container.contains(current) || current === container) {
      break
    }
    left += current.clientLeft
    top += current.clientTop
  }
  return { left, top }
}

function measureActive(container: HTMLElement, activeSelector: string): IndicatorBox | null {
  const active = container.querySelector<HTMLElement>(activeSelector)
  if (!active || active.closest("[hidden]")) {
    return null
  }
  return { ...offsetWithin(container, active), width: active.offsetWidth, height: active.offsetHeight }
}

function sameBox(a: IndicatorBox | null, b: IndicatorBox | null): boolean {
  if (a === null || b === null) {
    return a === b
  }
  return a.left === b.left && a.top === b.top && a.width === b.width && a.height === b.height
}

function isIndicator(node: Node): boolean {
  return node instanceof HTMLElement && node.dataset.slot === "sliding-indicator"
}

function touchesOnlyIndicator(record: MutationRecord): boolean {
  const nodes = [...Array.from(record.addedNodes), ...Array.from(record.removedNodes)]
  return nodes.length > 0 && nodes.every(isIndicator)
}

function useSlidingIndicator(
  container: React.RefObject<HTMLElement | null>,
  { activeSelector, selectionAttribute }: SlidingIndicatorOptions
): IndicatorState {
  const [state, setState] = React.useState<IndicatorState>({ box: null, animate: false })

  React.useLayoutEffect(() => {
    const element = container.current
    if (!element) {
      return
    }
    const update = (animate: boolean) => {
      const box = measureActive(element, activeSelector)
      const next = { box, animate: animate && !prefersReducedMotion() }
      setState((current) => (sameBox(current.box, next.box) && current.animate === next.animate ? current : next))
    }

    update(false)

    const mutations = new MutationObserver((records) => {
      const relevant = records.filter((record) => record.type === "attributes" || !touchesOnlyIndicator(record))
      if (relevant.length > 0) {
        update(relevant.some((record) => record.type === "attributes"))
      }
    })
    mutations.observe(element, { attributes: true, attributeFilter: [selectionAttribute], childList: true, subtree: true })
    const knownSizes = new WeakMap<Element, string>()
    const sizes =
      typeof ResizeObserver === "undefined"
        ? null
        : new ResizeObserver((entries) => {
            let resized = false
            for (const entry of entries) {
              const size = `${entry.contentRect.width}x${entry.contentRect.height}`
              const previous = knownSizes.get(entry.target)
              if (previous !== undefined && previous !== size) {
                resized = true
              }
              knownSizes.set(entry.target, size)
            }
            if (resized) {
              update(false)
            }
          })
    if (sizes) {
      sizes.observe(element)
      for (const child of Array.from(element.children)) {
        sizes.observe(child)
      }
    }

    return () => {
      mutations.disconnect()
      sizes?.disconnect()
    }
  }, [container, activeSelector, selectionAttribute])

  return state
}

const barHeight = 16
const barOffset = 10

const barClass = "top-0 h-4 w-[3px] rounded-r-[3px] bg-brand"

const variantClasses: Record<SlidingIndicatorVariant, string> = {
  pill: "top-0 rounded-sm bg-soft",
  underline: "-bottom-px h-0.5 rounded-full bg-text",
  bar: barClass,
  "edge-bar": barClass
}

function barTop({ top, height }: IndicatorBox): number {
  return top + (height - barHeight) / 2
}

function indicatorStyle(variant: SlidingIndicatorVariant, box: IndicatorBox): React.CSSProperties {
  switch (variant) {
    case "pill":
      return { width: box.width, height: box.height, transform: `translate(${box.left}px, ${box.top}px)` }
    case "bar":
      return { transform: `translate(${box.left - barOffset}px, ${barTop(box)}px)` }
    case "edge-bar":
      return { transform: `translate(0px, ${barTop(box)}px)` }
    case "underline":
      return { width: box.width, transform: `translateX(${box.left}px)` }
  }
}

interface SlidingIndicatorProps {
  state: IndicatorState
  variant: SlidingIndicatorVariant
  className?: string
}

function SlidingIndicator({ state, variant, className }: SlidingIndicatorProps) {
  if (!state.box) {
    return null
  }
  return (
    <span
      aria-hidden="true"
      data-slot="sliding-indicator"
      data-variant={variant}
      data-animated={state.animate || undefined}
      style={indicatorStyle(variant, state.box)}
      className={cn(
        "pointer-events-none absolute left-0",
        variantClasses[variant],
        state.animate && "transition-[transform,width,height] duration-slow ease-quiet motion-reduce:transition-none",
        className
      )}
    />
  )
}

function SlidingNavList({ className, children, ...props }: React.ComponentProps<"div">) {
  const list = React.useRef<HTMLDivElement>(null)
  const indicator = useSlidingIndicator(list, { activeSelector: '[aria-current="page"]', selectionAttribute: "aria-current" })
  return (
    <div ref={list} data-slot="sliding-nav-list" className={cn("relative", className)} {...props}>
      <SlidingIndicator state={indicator} variant="bar" />
      {children}
    </div>
  )
}

const SlidingIndicatorScopeContext = React.createContext(false)

function SlidingIndicatorScope({ children }: { children: React.ReactNode }) {
  return <SlidingIndicatorScopeContext.Provider value={true}>{children}</SlidingIndicatorScopeContext.Provider>
}

function useInSlidingIndicatorScope(): boolean {
  return React.useContext(SlidingIndicatorScopeContext)
}

export { SlidingIndicator, SlidingIndicatorScope, SlidingNavList, useInSlidingIndicatorScope, useSlidingIndicator }
export type { IndicatorBox, IndicatorState, SlidingIndicatorVariant }
