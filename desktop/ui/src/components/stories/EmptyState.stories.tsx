import type { Meta, StoryObj } from "@storybook/react-vite";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { EmptyState } from "../EmptyState";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/EmptyState",
  component: EmptyState,
  args: {
    title: "No lanes yet",
    body: "Create a lane to start an agent in an isolated Git worktree."
  },
  parameters: {
    docs: {
      description: {
        component:
          "Centered placeholder for views without content. Explain what is missing in one sentence and offer the next step through the optional `action`."
      }
    }
  }
} satisfies Meta<typeof EmptyState>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="text only">
        <EmptyState title="No results" body="Nothing matches your search." />
      </Specimen>
      <Specimen label="with inline action">
        <EmptyState
          title="No lanes yet"
          body={
            <>
              <Button variant="link" size="xs" className="min-h-0 px-0">
                Create
              </Button>{" "}
              a lane to start an agent in an isolated Git worktree.
            </>
          }
        />
      </Specimen>
    </Matrix>
  )
};

export const InlineAction: Story = {
  args: {
    body: (
      <>
        <Button variant="link" size="xs" className="min-h-0 px-0">
          Create
        </Button>{" "}
        a lane to start an agent in an isolated Git worktree.
      </>
    )
  }
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[480px]">
      <CardHeader>
        <CardTitle>Lanes</CardTitle>
        <CardDescription>Agents running on isolated worktrees.</CardDescription>
      </CardHeader>
      <CardContent>
        <EmptyState
          title="No lanes yet"
          body={
            <>
              <Button variant="link" size="xs" className="min-h-0 px-0">
                Create
              </Button>{" "}
              a lane to start an agent in an isolated Git worktree.
            </>
          }
        />
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <EmptyState
        title="No lanes yet"
        body={
          <>
            <Button variant="link" size="xs" className="min-h-0 px-0">
              Create
            </Button>{" "}
            a lane to start an agent in an isolated Git worktree.
          </>
        }
      />
    </ThemePair>
  )
};
