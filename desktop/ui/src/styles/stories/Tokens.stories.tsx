import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Presence } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const surfaces = [
  { name: "bg", className: "bg-bg" },
  { name: "surface", className: "bg-surface" },
  { name: "raised", className: "bg-raised" },
  { name: "soft", className: "bg-soft" },
  { name: "muted", className: "bg-muted" },
  { name: "popover", className: "bg-popover" }
] as const;

const lines = [
  { name: "divider", className: "bg-divider" },
  { name: "line", className: "bg-line" },
  { name: "line-strong", className: "bg-line-strong" },
  { name: "faint", className: "bg-faint" }
] as const;

const signals = [
  { name: "brand", className: "bg-brand" },
  { name: "brand-soft", className: "bg-brand-soft" },
  { name: "good", className: "bg-good" },
  { name: "good-soft", className: "bg-good-soft" },
  { name: "warn", className: "bg-warn" },
  { name: "warn-soft", className: "bg-warn-soft" },
  { name: "info", className: "bg-info" },
  { name: "caution", className: "bg-caution" },
  { name: "destructive", className: "bg-destructive" }
] as const;

const texts = [
  { name: "text", className: "text-text" },
  { name: "muted-foreground", className: "text-muted-foreground" },
  { name: "brand-ink", className: "text-brand-ink" },
  { name: "destructive", className: "text-destructive" }
] as const;

function Swatches({ items }: { items: readonly { name: string; className: string }[] }) {
  return (
    <ul className="m-0 grid list-none grid-cols-3 gap-3 p-0">
      {items.map((item) => (
        <li key={item.name} className="flex items-center gap-2 text-xs">
          <span aria-hidden="true" className={`size-8 flex-none rounded-md border border-line ${item.className}`} />
          <code className="font-mono text-[11px] text-text">{item.name}</code>
        </li>
      ))}
    </ul>
  );
}

function Palette() {
  return (
    <div className="grid w-[560px] gap-5">
      <Specimen label="surfaces">
        <Swatches items={surfaces} />
      </Specimen>
      <Specimen label="lines">
        <Swatches items={lines} />
      </Specimen>
      <Specimen label="signals">
        <Swatches items={signals} />
      </Specimen>
      <Specimen label="text">
        <ul className="m-0 grid list-none gap-1 p-0 text-[13px]">
          {texts.map((item) => (
            <li key={item.name} className={item.className}>
              <code className="font-mono text-[11px]">{item.name}</code> The lane is ready to merge
            </li>
          ))}
        </ul>
      </Specimen>
    </div>
  );
}

const typeScale = [
  { name: "Page title · 20 / semibold", className: "text-xl font-semibold" },
  { name: "Section heading · 15 / semibold", className: "text-[15px] font-semibold" },
  { name: "Body · 13 / regular", className: "text-[13px]" },
  { name: "Small · 12 / regular", className: "text-xs text-muted-foreground" },
  { name: "Eyebrow · 11 / bold caps", className: "text-[11px] font-bold tracking-[0.12em] text-muted-foreground uppercase" },
  { name: "Code · 12 / mono", className: "font-mono text-xs" }
] as const;

function Typography() {
  return (
    <div className="grid w-[560px] gap-3">
      {typeScale.map((item) => (
        <div key={item.name} className="grid gap-0.5">
          <span className="text-[11px] text-muted-foreground">{item.name}</span>
          <span className={item.className}>Fix OAuth token refresh after provider timeouts</span>
        </div>
      ))}
    </div>
  );
}

function FocusRing() {
  return (
    <div className="flex items-center gap-3">
      <Button variant="outline">Commit</Button>
      <Button>Create lane</Button>
      <Input aria-label="Branch name" defaultValue="lf/oauth-refresh" className="w-56" />
    </div>
  );
}

const durations = [
  { name: "fast · 120 ms", className: "duration-fast" },
  { name: "base · 180 ms", className: "duration-base" },
  { name: "slow · 260 ms", className: "duration-slow" }
] as const;

function Motion() {
  const [shown, setShown] = useState(true);
  return (
    <div className="grid w-[420px] gap-4 text-[13px]">
      <ul className="m-0 grid list-none gap-2 p-0">
        {durations.map((item) => (
          <li key={item.name} className="flex items-center gap-3">
            <span className="w-28 text-muted-foreground">{item.name}</span>
            <span className="relative h-2 flex-1 overflow-hidden rounded-full bg-raised">
              <span aria-hidden="true" className={`absolute inset-y-0 left-0 rounded-full bg-brand transition-[width] ease-quiet ${item.className} ${shown ? "w-full" : "w-0"}`} />
            </span>
          </li>
        ))}
      </ul>
      <p className="m-0 text-xs text-muted-foreground">Easing: cubic-bezier(0.32, 0.72, 0, 1); exits use cubic-bezier(0.32, 0, 0.67, 0). Reduced motion keeps everything still.</p>
      <div className="flex items-center gap-3">
        <Button size="sm" variant="outline" onClick={() => setShown((value) => !value)}>
          {shown ? "Hide" : "Show"}
        </Button>
        <Presence present={shown} variant="rise">
          <span className="rounded-md bg-raised px-2 py-1 text-xs">Rises in, fades out</span>
        </Presence>
      </div>
    </div>
  );
}

const meta = {
  title: "Building blocks/Foundations/Tokens",
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Design tokens from `src/design` and `src/styles`: semantic colors, the type scale, the focus ring and motion durations. Colors resolve per theme, so check both with the theme toolbar or the Themes story."
      }
    }
  }
} satisfies Meta;

export default meta;
type Story = StoryObj<typeof meta>;

export const Colors: Story = { render: () => <Palette /> };

export const ColorsLight: Story = { ...Colors, globals: { theme: "light" } };

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Swatches items={[...surfaces, ...signals]} />
    </ThemePair>
  )
};

export const TypeScale: Story = { render: () => <Typography /> };

export const TypeScaleLight: Story = { ...TypeScale, globals: { theme: "light" } };

export const FocusRingOnKeyboard: Story = {
  render: () => <FocusRing />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    const commit = canvas.getByRole("button", { name: "Commit" });
    await expect(commit).toHaveFocus();
    await expect(getComputedStyle(commit).outlineStyle).toBe("solid");
  }
};

export const FocusRingOnKeyboardLight: Story = { ...FocusRingOnKeyboard, globals: { theme: "light" } };

export const MotionDurations: Story = {
  render: () => <Motion />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByText("Rises in, fades out")).toBeVisible();
    await userEvent.click(canvas.getByRole("button", { name: "Hide" }));
    await expect(await canvas.findByRole("button", { name: "Show" })).toBeVisible();
  }
};

export const MotionDurationsLight: Story = { ...MotionDurations, globals: { theme: "light" } };
