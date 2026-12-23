import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, within } from "storybook/test";
import { Card, CardContent } from "@/components/ui/card";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { FileIcon } from "../../../components/FileIcon";
import { HighlightedText } from "../HighlightedText";
import { SearchField } from "../../../components/SearchField";

const files = ["src/index.ts", "src/components/index.tsx", "src/lib/format.ts", "README.md"];

const meta = {
  title: "App/Lane/Changes/Highlighted text",
  component: HighlightedText,
  args: { text: "feature/storybook-primitives", query: "story" },
  parameters: {
    docs: {
      description: {
        component:
          "Emphasises every case-insensitive match of `query` inside `text` with heavier, underlined letters and no background. An empty or non-matching query renders the text unchanged."
      }
    }
  }
} satisfies Meta<typeof HighlightedText>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="match at start">
        <HighlightedText text="Refactor login flow" query="refactor" />
      </Specimen>
      <Specimen label="match in middle">
        <HighlightedText text="Refactor login flow" query="login" />
      </Specimen>
      <Specimen label="multiple matches">
        <HighlightedText text="src/index/index.ts" query="index" />
      </Specimen>
      <Specimen label="no match">
        <HighlightedText text="Refactor login flow" query="zzz" />
      </Specimen>
      <Specimen label="empty query">
        <HighlightedText text="Refactor login flow" query="  " />
      </Specimen>
    </Matrix>
  )
};

export const MultipleMatches: Story = {
  args: { text: "src/index/index.ts", query: "index" },
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getAllByText("index")).toHaveLength(2);
  }
};

function FileSearch() {
  const [query, setQuery] = useState("index");
  return (
    <Card className="w-[360px]">
      <CardContent className="grid gap-3">
        <SearchField value={query} onChange={setQuery} className="w-full" />
        <div className="grid gap-1 text-[13px]">
          {files.map((file) => (
            <div key={file} className="flex items-center gap-2">
              <FileIcon path={file} />
              <span>
                <HighlightedText text={file} query={query} />
              </span>
            </div>
          ))}
        </div>
      </CardContent>
    </Card>
  );
}

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => <FileSearch />
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <HighlightedText text="Refactor login flow" query="login" />
    </ThemePair>
  )
};
