import type { Meta, StoryObj } from "@storybook/react-vite"
import { useState } from "react"
import { expect, userEvent, within } from "storybook/test"
import { StatusDot } from "@/components/StatusDot"
import { Segmented } from "@/components/Segmented"
import { Button } from "@/components/ui/button"
import { AnimatedValue, CrossFade } from "@/components/motion"
import { Progress } from "@/components/ui/progress"
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen"

const views = [
  { value: "chat", label: "Chat" },
  { value: "diff", label: "Diff" }
] as const

type View = (typeof views)[number]["value"]

function Switcher() {
  const [view, setView] = useState<View>("chat")
  return (
    <div className="grid w-[320px] gap-3">
      <Segmented label="View" value={view} options={[...views]} onChange={setView} />
      <CrossFade value={view} className="rounded-sm border border-line bg-surface p-4 text-[13px]">
        {view === "chat" ? "Conversation with the agent" : "Changed files in this lane"}
      </CrossFade>
    </div>
  )
}

function Counter() {
  const [count, setCount] = useState(3)
  const [working, setWorking] = useState(true)
  return (
    <div className="grid w-[320px] gap-3 text-[13px]">
      <div className="flex items-center gap-3">
        <StatusDot tone={working ? "live" : "idle"} />
        <AnimatedValue value={working} motion="fade">{working ? "Working" : "Idle"}</AnimatedValue>
        <span className="ml-auto tabular-nums">
          <AnimatedValue value={count}>{count}</AnimatedValue> waiting
        </span>
      </div>
      <Progress value={Math.min(100, count * 10)} aria-label="Usage" />
      <div className="flex gap-2">
        <Button size="sm" onClick={() => setCount((value) => value + 1)}>
          Add one
        </Button>
        <Button size="sm" variant="ghost" onClick={() => setWorking((value) => !value)}>
          Toggle status
        </Button>
      </div>
    </div>
  )
}

const meta = {
  title: "Building blocks/Motion/CrossFade",
  component: CrossFade,
  args: { value: "chat" },
  parameters: {
    docs: {
      description: {
        component:
          "Shared motion building blocks. `CrossFade` fades and lifts its content by 4px when `value` changes; `AnimatedValue` ticks a number or label. Neither animates on first render or on re-renders with the same value, and both stay still under `prefers-reduced-motion`. Tokens live in `src/styles/motion.css`: 120/180/260 ms and `cubic-bezier(0.32, 0.72, 0, 1)`; exits use the fast duration and `--motion-ease-exit`."
      }
    }
  }
} satisfies Meta<typeof CrossFade>

export default meta
type Story = StoryObj<typeof meta>

export const Switching: Story = {
  render: () => <Switcher />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement)
    await userEvent.click(canvas.getByRole("radio", { name: "Diff" }))
    await expect(canvas.getByText("Changed files in this lane")).toBeVisible()
  }
}

export const Values: Story = {
  render: () => <Counter />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement)
    await userEvent.click(canvas.getByRole("button", { name: "Add one" }))
    await expect(canvas.getByText("4")).toBeVisible()
    await userEvent.click(canvas.getByRole("button", { name: "Toggle status" }))
    await expect(canvas.getByText("Idle")).toBeVisible()
  }
}

export const Overview: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="cross-fade">
        <Switcher />
      </Specimen>
      <Specimen label="values and status">
        <Counter />
      </Specimen>
    </Matrix>
  )
}

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <Counter />
    </ThemePair>
  )
}

export const SwitchingLight: Story = { ...Switching, globals: { theme: "light" } }
