import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef } from "react";
import type { ComponentProps, Ref } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Badge } from "../badge";
import { Card, CardDescription, CardHeader, CardTitle } from "../card";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "../collapsible";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const files = [
  { path: "src/auth/redirect.ts", change: "+24 −6" },
  { path: "src/auth/session.ts", change: "+8 −2" },
  { path: "src/routes/login.tsx", change: "+3 −1" }
];

function FileList() {
  return (
    <ul className="grid gap-1.5 pt-2 pb-1 text-[13px]">
      {files.map((file) => (
        <li key={file.path} className="flex items-center justify-between gap-3">
          <span className="font-mono text-[12px]">{file.path}</span>
          <span className="tabular-nums text-muted-foreground">{file.change}</span>
        </li>
      ))}
    </ul>
  );
}

function Example({ triggerRef, ...props }: ComponentProps<typeof Collapsible> & { triggerRef?: Ref<HTMLButtonElement> }) {
  return (
    <Card className="w-[380px]">
      <CardHeader>
        <CardTitle>fix-login-redirect</CardTitle>
        <CardDescription>Claude on feature/login-redirect</CardDescription>
      </CardHeader>
      <Separator />
      <Collapsible className="px-4" {...props}>
        <CollapsibleTrigger ref={triggerRef}>
          <span>Changed files</span>
          <Badge>3</Badge>
        </CollapsibleTrigger>
        <CollapsibleContent>
          <FileList />
        </CollapsibleContent>
      </Collapsible>
    </Card>
  );
}

function FocusedExample() {
  const ref = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    ref.current?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return <Example triggerRef={ref} />;
}

const meta = {
  title: "Building blocks/Primitives/Collapsible",
  component: Collapsible,
  args: { defaultOpen: false },
  argTypes: {
    defaultOpen: { control: "boolean" },
    disabled: { control: "boolean" }
  },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Shows and hides a region of content. The trigger toggles with Enter and Space and exposes `aria-expanded`. The whole row is the trigger and the chevron turns with the state."
      }
    }
  },
  render: (args) => <Example {...args} />
} satisfies Meta<typeof Collapsible>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => (
    <Matrix>
      <Specimen label="closed">
        <Example />
      </Specimen>
      <Specimen label="open">
        <Example defaultOpen />
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="default">
        <Example />
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedExample />
      </Specimen>
      <Specimen label="disabled">
        <Example disabled />
      </Specimen>
      <Specimen label="invalid">
        <Card className="w-[380px]">
          <Collapsible defaultOpen className="px-4">
            <CollapsibleTrigger>
              <span>Show errors</span>
              <Badge variant="destructive">1</Badge>
            </CollapsibleTrigger>
            <CollapsibleContent className="pt-2 pb-1 text-[13px] text-muted-foreground">
              Branch name is required.
            </CollapsibleContent>
          </Collapsible>
        </Card>
      </Specimen>
    </Matrix>
  )
};

export const Keyboard: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const trigger = canvas.getByRole("button", { name: /Changed files/ });
    await userEvent.tab();
    await expect(trigger).toHaveFocus();
    await expect(trigger).toHaveAttribute("aria-expanded", "false");
    await userEvent.keyboard("{Enter}");
    await expect(trigger).toHaveAttribute("aria-expanded", "true");
    await userEvent.keyboard(" ");
    await expect(trigger).toHaveAttribute("aria-expanded", "false");
  }
};

export const Composition: Story = {
  render: () => (
    <Card className="w-[420px]">
      <CardHeader>
        <CardTitle>fix-login-redirect</CardTitle>
        <CardDescription>Ready for review on pull request #128</CardDescription>
      </CardHeader>
      <Separator />
      <Collapsible defaultOpen className="px-4">
        <CollapsibleTrigger>
          <span>Changed files</span>
          <Badge>3</Badge>
        </CollapsibleTrigger>
        <CollapsibleContent>
          <FileList />
        </CollapsibleContent>
      </Collapsible>
      <Separator />
      <Collapsible className="px-4">
        <CollapsibleTrigger>
          <span>Checks</span>
          <Badge variant="good">Passing</Badge>
        </CollapsibleTrigger>
        <CollapsibleContent className="pt-2 pb-1 text-[13px] text-muted-foreground">
          Build, unit tests and lint passed on the last run.
        </CollapsibleContent>
      </Collapsible>
    </Card>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Example defaultOpen />
    </ThemePair>
  )
};
