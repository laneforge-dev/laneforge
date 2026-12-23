import type { Meta, StoryObj } from "@storybook/react-vite";
import { GitPullRequest, Play, Plus, Trash2 } from "lucide-react";
import { useEffect, useRef } from "react";
import { Badge } from "../badge";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Kbd, KbdGroup } from "../kbd";
import { Separator } from "../separator";
import { Matrix, Specimen } from "./Specimen";

const variants = ["default", "destructive", "outline", "secondary", "ghost", "quietDanger", "link"] as const;
const sizes = ["xs", "sm", "default", "lg"] as const;
const iconSizes = ["icon-xs", "icon-sm", "icon", "icon-lg"] as const;

function FocusedButton() {
  const ref = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    ref.current?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return <Button ref={ref}>Focused</Button>;
}

function ActionBar({ children }: { children: React.ReactNode }) {
  return (
    <Card className="w-[400px]">
      <CardFooter className="justify-end gap-2">{children}</CardFooter>
    </Card>
  );
}

const meta = {
  title: "Building blocks/Primitives/Button",
  component: Button,
  args: { children: "Start lane" },
  argTypes: {
    variant: { control: "select", options: variants },
    size: { control: "select", options: [...sizes, ...iconSizes] },
    disabled: { control: "boolean" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Primary action control. Use `default` for the single main action of a view, `outline` for neutral actions, `destructive` for irreversible actions and `ghost` for toolbars. Icon-only buttons need an `aria-label`."
      }
    }
  }
} satisfies Meta<typeof Button>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  parameters: { layout: "centered" },
  render: (args) => (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle>Fix login redirect</CardTitle>
        <CardDescription>Worktree feature/fix-login · 3 files changed</CardDescription>
      </CardHeader>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="outline" size="sm">
          Cancel
        </Button>
        <Button {...args} />
      </CardFooter>
    </Card>
  )
};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      {variants.map((variant) => (
        <Specimen key={variant} label={variant}>
          {sizes.map((size) => (
            <Button key={size} variant={variant} size={size}>
              {size}
            </Button>
          ))}
        </Specimen>
      ))}
    </Matrix>
  )
};

export const Sizes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="text">
        {sizes.map((size) => (
          <Button key={size} size={size}>
            {size}
          </Button>
        ))}
      </Specimen>
      <Specimen label="with icon">
        {sizes.map((size) => (
          <Button key={size} size={size}>
            <Plus />
            {size}
          </Button>
        ))}
      </Specimen>
      <Specimen label="icon only">
        {iconSizes.map((size) => (
          <Button key={size} size={size} aria-label={size}>
            <Plus />
          </Button>
        ))}
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      {(["default", "outline", "destructive", "ghost"] as const).map((variant) => (
        <Specimen key={variant} label={variant}>
          <ActionBar>
            <Button variant={variant}>Default</Button>
            <Button variant={variant} disabled>
              Disabled
            </Button>
            <Button variant={variant} loading loadingLabel="Loading repositories…">
              Loading
            </Button>
          </ActionBar>
        </Specimen>
      ))}
      <Specimen label="focus-visible">
        <FocusedButton />
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[440px]">
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          Fix login redirect
          <Badge variant="good">Ready</Badge>
        </CardTitle>
        <CardDescription>Agent finished on worktree feature/fix-login.</CardDescription>
      </CardHeader>
      <Separator />
      <CardContent className="flex items-center justify-between text-[13px]">
        <span>Review and publish the changes.</span>
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd>Enter</Kbd>
        </KbdGroup>
      </CardContent>
      <Separator />
      <CardFooter className="justify-between">
        <Button variant="quietDanger" size="sm">
          <Trash2 />
          Discard lane
        </Button>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm">
            <Play />
            Resume
          </Button>
          <Button size="sm">
            <GitPullRequest />
            Open pull request
          </Button>
        </div>
      </CardFooter>
    </Card>
  )
};
