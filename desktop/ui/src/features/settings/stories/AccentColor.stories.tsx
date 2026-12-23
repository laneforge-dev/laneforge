import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState, type CSSProperties, type ReactNode } from "react";
import { RotateCcw } from "lucide-react";
import { expect, userEvent, within } from "storybook/test";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Checkbox } from "@/components/ui/checkbox";
import { Progress } from "@/components/ui/progress";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Switch } from "@/components/ui/switch";
import { UnderlineTabs } from "@/components/ui/underline-tabs";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { accentProperties } from "../../../domain/appearance/accentColor";
import { ColorPicker } from "../ColorPicker";
import { AppRail } from "../../../components/shell/AppRail";
import { Segmented } from "../../../components/Segmented";
import { Hint } from "../../../components/Hint";
import { SettingsRow as SettingsRowView } from "../../../components/settings/SettingsRow";

const tabItems = [
  { value: "lanes", label: "Lanes" },
  { value: "overlap", label: "Overlap" },
  { value: "settings", label: "Settings" }
] as const;

const viewOptions = [
  { value: "list", label: "List" },
  { value: "board", label: "Board" }
];

function accentStyle(color: string | null): CSSProperties | undefined {
  if (color === null) {
    return undefined;
  }
  return { ...accentProperties(color), "--focus-ring": color } as CSSProperties;
}

function Showcase({ accent, withRail = true }: { accent: string | null; withRail?: boolean }) {
  const [tab, setTab] = useState<(typeof tabItems)[number]["value"]>("lanes");
  const [view, setView] = useState("list");
  return (
    <div style={accentStyle(accent)} className="flex gap-6 bg-bg text-text">
      {withRail && (
        <div className="flex h-[420px] w-[220px]">
          <AppRail route={{ name: "tasks" }} />
        </div>
      )}
      <Matrix>
        <Specimen label="Tabs">
          <UnderlineTabs label="Repository" items={[...tabItems]} value={tab} onChange={setTab} className="px-0" />
        </Specimen>
        <Specimen label="Segmented">
          <Segmented label="View mode" value={view} options={viewOptions} onChange={setView} />
        </Specimen>
        <Specimen label="Buttons">
          <Button variant="default">Start lane</Button>
          <Button variant="selected" size="sm">Labels · 2</Button>
          <Button variant="ghost" size="sm">Priority</Button>
        </Specimen>
        <Specimen label="Controls">
          <Checkbox defaultChecked aria-label="Checked" />
          <Switch defaultChecked aria-label="Enabled" />
          <RadioGroup defaultValue="one" aria-label="Choice" className="flex gap-3">
            <RadioGroupItem value="one" aria-label="One" />
            <RadioGroupItem value="two" aria-label="Two" />
          </RadioGroup>
        </Specimen>
        <Specimen label="Meter">
          <Progress value={42} aria-label="Usage" className="w-48" />
        </Specimen>
      </Matrix>
    </div>
  );
}

const neutralDefault = "#e6e6e6";

const presets = [
  { value: neutralDefault, label: "Default" },
  ...["#5b8def", "#2a9db0", "#3fa37a", "#b8a03a", "#d9822b", "#d64545", "#c0569a"].map((value) => ({ value, label: value }))
];

function AccentRow({ initial = "#5b8def", defaultOpen = false }: { initial?: string | null; defaultOpen?: boolean }) {
  const [color, setColor] = useState<string | null>(initial);
  const [open, setOpen] = useState(defaultOpen);
  const shown = color ?? neutralDefault;
  return (
    <div style={accentStyle(color)} className="w-[560px] rounded-md border border-line bg-surface px-3">
      <SettingsRowView label="Accent color" info="Highlights the active sidebar item, primary buttons, focus rings, and progress bars.">
        <Popover open={open} onOpenChange={setOpen}>
          <PopoverTrigger asChild>
            <Button size="sm" variant={open ? "selected" : "ghost"} aria-label={`Accent color: ${shown}`} className="font-normal">
              <span aria-hidden="true" className="size-4 rounded-[3px] border border-line-strong" style={{ background: shown }} />
              <span className="font-mono text-text">{shown}</span>
            </Button>
          </PopoverTrigger>
          <PopoverContent align="end" aria-label="Pick accent color" className="w-64 p-3">
            <ColorPicker value={shown} presets={presets} onChange={(next) => setColor(next === neutralDefault ? null : next)} />
          </PopoverContent>
        </Popover>
        <Hint label="Reset to default">
          <Button size="icon-sm" variant="ghost" aria-label="Reset to default" disabled={color === null} onClick={() => setColor(null)}>
            <RotateCcw />
          </Button>
        </Hint>
      </SettingsRowView>
    </div>
  );
}

function PickerPanel({ initial }: { initial: string }) {
  const [color, setColor] = useState(initial);
  return (
    <div className="w-64 rounded-[var(--r-md)] bg-surface p-3 text-[13px] text-text shadow-overlay">
      <ColorPicker value={color} presets={presets} onChange={setColor} />
    </div>
  );
}

function Pair({ children }: { children: ReactNode }) {
  return <div className="grid gap-8">{children}</div>;
}

const meta = {
  title: "Building blocks/Foundations/Accent color",
  component: Showcase,
  args: { accent: "#5b8def" },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Where the accent from Settings › Appearance shows: the active sidebar stripe, primary buttons, checked controls, focus rings and current meters. Selected tabs, segments, filters and rows stay neutral. Without a custom accent the app uses the neutral text color."
      }
    }
  }
} satisfies Meta<typeof Showcase>;

export default meta;
type Story = StoryObj<typeof meta>;

export const CustomAccent: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const active = canvas.getByRole("button", { name: /Tasks/ });
    await expect(active).toHaveAttribute("aria-current", "page");
    const highlight = canvasElement.querySelector<HTMLElement>('[data-slot="sliding-indicator"][data-variant="pill"]');
    await expect(highlight).toBeInstanceOf(HTMLElement);
    await expect(getComputedStyle(highlight as HTMLElement).backgroundColor).not.toBe("rgba(0, 0, 0, 0)");
  }
};

export const NeutralDefault: Story = {
  args: { accent: null }
};

export const Comparison: Story = {
  render: () => (
    <Pair>
      <Showcase accent={null} withRail={false} />
      <Showcase accent="#5b8def" />
      <Showcase accent="#2f9e6e" withRail={false} />
    </Pair>
  )
};

export const SettingsRow: Story = {
  render: () => <AccentRow />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: "Accent color: #5b8def" })).toHaveTextContent("#5b8def");
    await expect(canvas.getByRole("button", { name: "Reset to default" })).toBeEnabled();
    await expect(canvas.getByRole("button", { name: "About Accent color" })).toBeVisible();
  }
};

export const SettingsRowLight: Story = { ...SettingsRow, globals: { theme: "light" } };

export const SettingsRowDefault: Story = {
  render: () => <AccentRow initial={null} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: "Accent color: #e6e6e6" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Reset to default" })).toBeDisabled();
  }
};

export const PickerHex: Story = {
  render: () => <AccentRow defaultOpen />,
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    await expect(await page.findByRole("textbox", { name: "Hex value" })).toHaveValue("#5b8def");
    await expect(page.getByRole("radio", { name: "#5b8def" })).toHaveAttribute("aria-checked", "true");
  }
};

export const PickerRgb: Story = {
  render: () => <AccentRow defaultOpen initial="#d9822b" />,
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click(await page.findByRole("radio", { name: "RGB" }));
    await expect(page.getByRole("textbox", { name: "Red" })).toHaveValue("217");
    await expect(page.getByRole("textbox", { name: "Green" })).toHaveValue("130");
    await expect(page.getByRole("textbox", { name: "Blue" })).toHaveValue("43");
  }
};

export const PickerThemes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <PickerPanel initial="#3fa37a" />
    </ThemePair>
  )
};

export const CustomAccentLight: Story = { ...CustomAccent, globals: { theme: "light" } };

export const NeutralDefaultLight: Story = { ...NeutralDefault, globals: { theme: "light" } };

export const PickerHexLight: Story = { ...PickerHex, globals: { theme: "light" } };

export const PickerRgbLight: Story = { ...PickerRgb, globals: { theme: "light" } };
