import { act, fireEvent, render, screen, waitFor } from "@testing-library/react"
import { useState } from "react"
import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, it, vi } from "vitest"
import { Segmented } from "../Segmented"
import { SlidingNavList } from "./SlidingIndicator"
import { UnderlineTabs } from "@/components/ui/underline-tabs"

const unitWidth = { current: 10 }
const measured = ["offsetLeft", "offsetTop", "offsetWidth", "offsetHeight"] as const
const originals = new Map<string, PropertyDescriptor | undefined>()

function isMeasuredItem(element: Element): element is HTMLElement {
  return element instanceof HTMLElement && element.dataset.slot !== "sliding-indicator"
}

function widthOf(element: HTMLElement) {
  return (element.textContent?.length ?? 0) * unitWidth.current
}

function leftOf(element: HTMLElement) {
  let left = 0
  let sibling = element.previousElementSibling
  while (sibling) {
    if (isMeasuredItem(sibling)) {
      left += widthOf(sibling)
    }
    sibling = sibling.previousElementSibling
  }
  return left
}

class FakeResizeObserver {
  static instances: FakeResizeObserver[] = []
  readonly targets: Element[] = []
  constructor(readonly callback: ResizeObserverCallback) {
    FakeResizeObserver.instances.push(this)
  }
  observe(target: Element) {
    this.targets.push(target)
  }
  unobserve() {}
  disconnect() {}
  report() {
    const entries = this.targets.map(
      (target) => ({ target, contentRect: { width: widthOf(target as HTMLElement), height: 20 } }) as unknown as ResizeObserverEntry
    )
    this.callback(entries, this as unknown as ResizeObserver)
  }
}

function indicator() {
  const element = document.querySelector<HTMLElement>('[data-slot="sliding-indicator"]')
  if (!element) {
    throw new Error("indicator missing")
  }
  return element
}

function reducedMotion(matches: boolean) {
  vi.stubGlobal("matchMedia", (query: string) => ({
    matches: matches && query.includes("prefers-reduced-motion"),
    media: query,
    addEventListener() {},
    removeEventListener() {}
  }))
}

const usageTabs = [
  { value: "spend", label: "Spend" },
  { value: "savings", label: "Savings" },
  { value: "limits", label: "Limits" }
] as const

type UsageValue = (typeof usageTabs)[number]["value"]

function Tabs({ initial = "spend" }: { initial?: UsageValue }) {
  const [value, setValue] = useState<UsageValue>(initial)
  return <UnderlineTabs label="Usage" items={[...usageTabs]} value={value} onChange={setValue} />
}

beforeAll(() => {
  for (const property of measured) {
    originals.set(property, Object.getOwnPropertyDescriptor(HTMLElement.prototype, property))
  }
  Object.defineProperty(HTMLElement.prototype, "offsetLeft", { configurable: true, get() { return leftOf(this) } })
  Object.defineProperty(HTMLElement.prototype, "offsetTop", { configurable: true, get: () => 0 })
  Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get() { return widthOf(this) } })
  Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 20 })
})

afterAll(() => {
  for (const [property, descriptor] of originals) {
    if (descriptor) {
      Object.defineProperty(HTMLElement.prototype, property, descriptor)
    }
  }
})

beforeEach(() => {
  unitWidth.current = 10
  FakeResizeObserver.instances = []
  vi.stubGlobal("ResizeObserver", FakeResizeObserver)
  reducedMotion(false)
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

describe("underline tabs indicator", () => {
  it("sits under the active tab on mount without a transition", () => {
    render(<Tabs initial="savings" />)

    expect(indicator().style.transform).toBe("translateX(50px)")
    expect(indicator().style.width).toBe("70px")
    expect(indicator()).not.toHaveAttribute("data-animated")
    expect(indicator().className).not.toContain("transition")
  })

  it("slides to the newly selected tab with a transition", async () => {
    render(<Tabs />)

    fireEvent.click(screen.getByRole("tab", { name: "Limits" }))

    await waitFor(() => expect(indicator().style.transform).toBe("translateX(120px)"))
    expect(indicator().style.width).toBe("60px")
    expect(indicator()).toHaveAttribute("data-animated", "true")
    expect(indicator().className).toContain("duration-slow")
    expect(indicator().className).toContain("motion-reduce:transition-none")
  })

  it("moves without a transition when the user prefers reduced motion", async () => {
    reducedMotion(true)
    render(<Tabs />)

    fireEvent.click(screen.getByRole("tab", { name: "Savings" }))

    await waitFor(() => expect(indicator().style.transform).toBe("translateX(50px)"))
    expect(indicator()).not.toHaveAttribute("data-animated")
  })

  it("follows a resize without a transition", async () => {
    render(<Tabs />)
    fireEvent.click(screen.getByRole("tab", { name: "Savings" }))
    await waitFor(() => expect(indicator()).toHaveAttribute("data-animated", "true"))
    const observer = FakeResizeObserver.instances[0]
    act(() => observer.report())

    unitWidth.current = 12
    act(() => observer.report())

    expect(indicator().style.transform).toBe("translateX(60px)")
    expect(indicator().style.width).toBe("84px")
    expect(indicator()).not.toHaveAttribute("data-animated")
  })

  it("keeps keyboard navigation and tab roles", async () => {
    render(<Tabs />)
    const spend = screen.getByRole("tab", { name: "Spend" })
    spend.focus()

    fireEvent.keyDown(spend, { key: "ArrowRight" })

    expect(screen.getByRole("tab", { name: "Savings" })).toHaveAttribute("aria-selected", "true")
    expect(screen.getByRole("tab", { name: "Savings" })).toHaveFocus()
    await waitFor(() => expect(indicator().style.transform).toBe("translateX(50px)"))
    expect(indicator()).toHaveAttribute("aria-hidden", "true")
  })
})

describe("segmented indicator", () => {
  const options = [
    { value: "all", label: "All agents" },
    { value: "claude", label: "Claude" },
    { value: "codex", label: "Codex" }
  ]

  function Agents() {
    const [value, setValue] = useState("all")
    return <Segmented label="Agent" value={value} options={options} onChange={setValue} />
  }

  it("slides the pill to the selected option and keeps radio semantics", async () => {
    render(<Agents />)
    expect(indicator()).not.toHaveAttribute("data-animated")
    expect(indicator().style.width).toBe("100px")

    fireEvent.click(screen.getByRole("radio", { name: "Codex" }))

    await waitFor(() => expect(indicator().style.transform).toBe("translate(160px)"))
    expect(indicator().style.width).toBe("50px")
    expect(indicator()).toHaveAttribute("data-animated", "true")
    expect(screen.getByRole("radio", { name: "Codex" })).toBeChecked()
  })
})

describe("navigation bar indicator", () => {
  function Nav() {
    const [current, setCurrent] = useState("general")
    return (
      <SlidingNavList>
        {["general", "agents"].map((page) => (
          <button key={page} type="button" aria-current={page === current ? "page" : undefined} onClick={() => setCurrent(page)}>
            {page}
          </button>
        ))}
      </SlidingNavList>
    )
  }

  it("centres the bar beside the current page and slides it on change", async () => {
    render(<Nav />)
    expect(indicator().style.transform).toBe("translate(-10px, 2px)")
    expect(indicator()).not.toHaveAttribute("data-animated")

    fireEvent.click(screen.getByRole("button", { name: "agents" }))

    await waitFor(() => expect(indicator().style.transform).toBe("translate(60px, 2px)"))
    expect(indicator()).toHaveAttribute("data-animated", "true")
  })
})
