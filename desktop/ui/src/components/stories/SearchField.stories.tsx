import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { SearchField } from "../SearchField";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

function Controlled({ initial = "", label }: { initial?: string; label?: string }) {
  const [value, setValue] = useState(initial);
  return <SearchField value={value} onChange={setValue} label={label} />;
}

function Playground(args: React.ComponentProps<typeof SearchField>) {
  const [value, setValue] = useState(args.value);
  return <SearchField {...args} value={value} onChange={setValue} />;
}

const meta = {
  title: "Building blocks/Components/SearchField",
  component: SearchField,
  args: { value: "", onChange: () => {}, label: "Search files" },
  parameters: {
    docs: {
      description: {
        component:
          "Search input with a clear button and a global shortcut that focuses it. Escape clears the value and leaves the field. The `label` is both the placeholder and the accessible name."
      }
    }
  }
} satisfies Meta<typeof SearchField>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: (args) => <Playground {...args} />
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="empty">
        <Controlled label="Search empty" />
      </Specimen>
      <Specimen label="with value">
        <Controlled initial="README" label="Search filled" />
      </Specimen>
    </Matrix>
  )
};

export const KeyboardBehaviour: Story = {
  render: () => <Controlled initial="readme" />,
  play: async ({ canvasElement }) => {
    const input = within(canvasElement).getByRole("textbox", { name: "Search files" });
    await userEvent.click(input);
    await userEvent.keyboard("{Escape}");
    await expect(input).toHaveValue("");
    await expect(input).toHaveFocus();
    await userEvent.keyboard("{Escape}");
    await expect(input).not.toHaveFocus();
  }
};

const files = [
  "src/auth/redirect.ts",
  "src/auth/session.ts",
  "src/routes/login.tsx",
  "src/routes/settings.tsx",
  "README.md"
];

function FilterableFiles() {
  const [query, setQuery] = useState("");
  const visible = files.filter((file) => file.toLowerCase().includes(query.toLowerCase()));
  return (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Changed files</CardTitle>
        <CardDescription>
          {visible.length} of {files.length} files
        </CardDescription>
      </CardHeader>
      <CardContent className="grid gap-3">
        <SearchField value={query} onChange={setQuery} className="w-full" />
        <ul className="grid gap-1 text-[13px]">
          {visible.map((file) => (
            <li key={file} className="min-h-8 content-center">
              {file}
            </li>
          ))}
          {visible.length === 0 && <li className="min-h-8 content-center text-muted-foreground">No files match.</li>}
        </ul>
      </CardContent>
    </Card>
  );
}

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => <FilterableFiles />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(canvas.getByRole("textbox", { name: "Search files" }), "auth");
    await expect(canvas.getAllByRole("listitem")).toHaveLength(2);
  }
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="grid gap-3">
        <Controlled label="Search empty" />
        <Controlled initial="README" label="Search filled" />
      </div>
    </ThemePair>
  )
};
