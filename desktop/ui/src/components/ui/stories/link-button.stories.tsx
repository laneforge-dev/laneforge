import type { Meta, StoryObj } from "@storybook/react-vite"
import { expect, userEvent, within } from "storybook/test"
import { Badge } from "../badge"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "../card"
import { Kbd } from "../kbd"
import { LinkButton } from "../link-button"
import { Separator } from "../separator"
import { TooltipProvider } from "../tooltip"
import { Matrix, Specimen } from "./Specimen"

const meta = {
  title: "Building blocks/Primitives/LinkButton",
  component: LinkButton,
  decorators: [
    (Story) => (
      <TooltipProvider delayDuration={100}>
        <Story />
      </TooltipProvider>
    )
  ],
  args: { href: "https://github.com/laneforge-dev/laneforge/pull/128", children: "Open pull request" },
  parameters: {
    layout: "centered",
    docs: {
      description: {
        component:
          "Text link that always shows where it leads. External https links open in the system browser and show their address in a tooltip on hover and keyboard focus. Internal links pass `destination` to name the target view."
      }
    }
  }
} satisfies Meta<typeof LinkButton>

export default meta
type Story = StoryObj<typeof meta>

function LinkCard({ children }: { children: React.ReactNode }) {
  return (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Fix login redirect</CardTitle>
        <CardDescription>Agent finished on worktree feature/fix-login.</CardDescription>
      </CardHeader>
      <Separator />
      <CardContent className="flex items-center text-[13px]">{children}</CardContent>
    </Card>
  )
}

const lanes = [
  { title: "Fix login redirect", state: "Ready", variant: "good", pr: 128 },
  { title: "Storybook primitives", state: "Running", variant: "secondary", pr: 131 }
] as const

export const External: Story = {
  render: (args) => (
    <LinkCard>
      <LinkButton {...args} />
    </LinkCard>
  )
}

export const Internal: Story = {
  args: { href: "#/sessions/42", destination: "Session Fix login", children: "Open response" },
  render: (args) => (
    <LinkCard>
      <LinkButton {...args} />
    </LinkCard>
  )
}

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="external">
        <LinkCard>
          <LinkButton href="https://github.com/laneforge-dev/laneforge/pull/128">Open pull request</LinkButton>
        </LinkCard>
      </Specimen>
      <Specimen label="internal with destination">
        <LinkCard>
          <LinkButton href="#/sessions/42" destination="Session Fix login">
            Open response
          </LinkButton>
        </LinkCard>
      </Specimen>
      <Specimen label="internal without hint">
        <LinkCard>
          <LinkButton href="#/repositories">Repositories</LinkButton>
        </LinkCard>
      </Specimen>
    </Matrix>
  )
}

export const Composition: Story = {
  render: () => (
    <Card className="w-[440px]">
      <CardHeader>
        <CardTitle>Lanes</CardTitle>
        <CardDescription>Open lanes in laneforge-dev/laneforge.</CardDescription>
      </CardHeader>
      {lanes.map((lane) => (
        <div key={lane.title}>
          <Separator />
          <div className="flex items-center gap-3 px-4 py-2.5 text-[13px]">
            <Badge variant={lane.variant}>{lane.state}</Badge>
            <span className="flex-1 truncate">{lane.title}</span>
            <LinkButton href={`https://github.com/laneforge-dev/laneforge/pull/${lane.pr}`}>#{lane.pr}</LinkButton>
            <LinkButton href={`#/sessions/${lane.pr}`} destination={`Session ${lane.title}`}>
              Open
            </LinkButton>
          </div>
        </div>
      ))}
      <Separator />
      <CardContent className="flex items-center gap-2 text-[11px] text-muted-foreground">
        Jump to a lane <Kbd>G</Kbd>
      </CardContent>
    </Card>
  )
}

export const ShowsTargetOnFocus: Story = {
  render: (args) => (
    <LinkCard>
      <LinkButton {...args} />
    </LinkCard>
  ),
  play: async ({ canvasElement }) => {
    const link = within(canvasElement).getByRole("link")
    await userEvent.tab()
    await expect(link).toHaveFocus()
  }
}
