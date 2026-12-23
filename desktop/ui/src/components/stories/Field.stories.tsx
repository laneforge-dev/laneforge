import type { Meta, StoryObj } from "@storybook/react-vite";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Separator } from "@/components/ui/separator";
import { Field } from "../Field";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/Field",
  component: Field,
  args: {
    id: "playground-name",
    label: "Lane name",
    hint: "Used as the branch name.",
    error: null,
    children: <Input id="playground-name" />
  },
  decorators: [
    (Story) => (
      <div className="w-72">
        <Story />
      </div>
    )
  ],
  parameters: {
    docs: {
      description: {
        component:
          "Label, control and message wrapper for forms. The `id` must match the child control's `id`; an `error` replaces the `hint` and is announced as an alert."
      }
    }
  }
} satisfies Meta<typeof Field>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const States: Story = {
  parameters: { layout: "padded" },
  decorators: [],
  render: () => (
    <Matrix>
      <Specimen label="default">
        <div className="w-72">
          <Field id="states-plain" label="Lane name">
            <Input id="states-plain" />
          </Field>
        </div>
      </Specimen>
      <Specimen label="with hint">
        <div className="w-72">
          <Field id="states-hint" label="Lane name" hint="Used as the branch name.">
            <Input id="states-hint" />
          </Field>
        </div>
      </Specimen>
      <Specimen label="invalid">
        <div className="w-72">
          <Field id="states-error" label="Lane name" error="A lane with this name already exists.">
            <Input id="states-error" defaultValue="main" />
          </Field>
        </div>
      </Specimen>
      <Specimen label="disabled">
        <div className="w-72">
          <Field id="states-disabled" label="Lane name">
            <Input id="states-disabled" disabled defaultValue="locked" />
          </Field>
        </div>
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  decorators: [],
  render: () => (
    <ThemePair>
      <div className="grid gap-4">
        <Field id="themes-hint" label="Lane name" hint="Used as the branch name.">
          <Input id="themes-hint" />
        </Field>
        <Field id="themes-error" label="Branch" error="Branch does not exist.">
          <Input id="themes-error" />
        </Field>
      </div>
    </ThemePair>
  )
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  decorators: [],
  render: () => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>New lane</CardTitle>
        <CardDescription>Create an isolated worktree for an agent.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <Field id="composition-name" label="Lane name" hint="Used as the branch name.">
          <Input id="composition-name" defaultValue="fix-login-redirect" />
        </Field>
        <Field id="composition-branch" label="Base branch" error="Branch does not exist.">
          <Input id="composition-branch" defaultValue="feature/missing" />
        </Field>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="ghost" size="sm">
          Cancel
        </Button>
        <Button size="sm">Create lane</Button>
      </CardFooter>
    </Card>
  )
};
