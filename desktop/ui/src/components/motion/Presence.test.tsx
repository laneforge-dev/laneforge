import { act, render, screen } from "@testing-library/react"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { motionDuration } from "@/lib/motion"
import { Presence, PresenceList } from "./Presence"

const originalAnimate = Element.prototype.animate

beforeEach(() => {
  vi.useFakeTimers()
  Element.prototype.animate = vi.fn() as unknown as typeof Element.prototype.animate
  vi.stubGlobal("matchMedia", () => ({ matches: false, addEventListener() {}, removeEventListener() {} }))
})

afterEach(() => {
  vi.useRealTimers()
  Element.prototype.animate = originalAnimate
  vi.unstubAllGlobals()
})

describe("Presence", () => {
  it("enters_with_its_variant_and_keeps_a_hidden_copy_while_leaving", () => {
    const view = render(
      <Presence present variant="rise">
        <span>Saved</span>
      </Presence>
    )
    expect(screen.getByText("Saved").parentElement).toHaveClass("animate-rise-in")

    view.rerender(
      <Presence present={false} variant="rise">
        <span>Saved</span>
      </Presence>
    )
    const leaving = screen.getByText("Saved").parentElement
    expect(leaving).toHaveClass("animate-rise-out", "pointer-events-none")
    expect(leaving).toHaveAttribute("aria-hidden", "true")
    expect(leaving).toHaveAttribute("data-presence", "leaving")

    act(() => vi.advanceTimersByTime(motionDuration.fast))
    expect(screen.queryByText("Saved")).not.toBeInTheDocument()
  })

  it("merges_its_motion_into_the_child_with_as_child", () => {
    render(
      <Presence present asChild>
        <p className="note">Loading</p>
      </Presence>
    )
    expect(screen.getByText("Loading")).toHaveClass("note", "animate-fade-in")
  })
})

describe("PresenceList", () => {
  it("keeps_removed_items_in_place_until_their_exit_ends", () => {
    const view = render(
      <ul>
        <PresenceList items={["a", "b", "c"]} keyOf={(item) => item} as="li">
          {(item) => item}
        </PresenceList>
      </ul>
    )

    view.rerender(
      <ul>
        <PresenceList items={["a", "c"]} keyOf={(item) => item} as="li">
          {(item) => item}
        </PresenceList>
      </ul>
    )
    expect(screen.getAllByRole("listitem", { hidden: true }).map((item) => item.textContent)).toEqual(["a", "b", "c"])
    expect(screen.getByText("b")).toHaveAttribute("data-presence", "leaving")

    act(() => vi.advanceTimersByTime(motionDuration.fast))
    expect(screen.getAllByRole("listitem").map((item) => item.textContent)).toEqual(["a", "c"])
  })
})
