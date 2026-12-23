import type { Meta, StoryObj } from "@storybook/react-vite"
import { useState } from "react"
import { expect, userEvent, within } from "storybook/test"
import { UnderlineTabs } from "../underline-tabs"
import { Matrix, Specimen, ThemePair } from "./Specimen"

const usageItems = [
  { value: "spend", label: "Spend" },
  { value: "savings", label: "Savings" },
  { value: "limits", label: "Limits" }
]

function Controlled({ initial = "spend", label = "Usage" }: { initial?: string; label?: string }) {
  const [value, setValue] = useState(initial)
  return <UnderlineTabs label={label} items={usageItems} value={value} onChange={setValue} />
}

const meta = {
  title: "Building blocks/Primitives/UnderlineTabs",
  component: UnderlineTabs,
  args: { label: "Usage", items: usageItems, value: "spend", onChange: () => {} },
  parameters: {
    docs: {
      description: {
        component:
          "Page-level tabs with a neutral underline that slides to the selected tab with the shared motion tokens (260 ms, `--motion-ease`) like `Segmented`. It sits still on first render and on resize, and does not animate under `prefers-reduced-motion`. Keep the tabs mounted while their panels change (see `TabbedPage`) so the underline can slide."
      }
    }
  }
} satisfies Meta<typeof UnderlineTabs>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
  render: () => <Controlled />
}

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="first selected">
        <Controlled label="First selected" />
      </Specimen>
      <Specimen label="last selected">
        <Controlled label="Last selected" initial="limits" />
      </Specimen>
    </Matrix>
  )
}

export const KeyboardNavigation: Story = {
  render: () => <Controlled />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement)
    await userEvent.click(canvas.getByRole("tab", { name: "Spend" }))
    await userEvent.keyboard("{ArrowRight}")
    await expect(canvas.getByRole("tab", { name: "Savings" })).toHaveAttribute("aria-selected", "true")
    await expect(canvas.getByRole("tab", { name: "Savings" })).toHaveFocus()
  }
}

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <Controlled />
    </ThemePair>
  )
}
