import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent } from "@/components/ui/card";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { FileIcon } from "../FileIcon";

const samples = [
  "src/app.ts",
  "data/items.json",
  "README.md",
  "config/settings.yaml",
  "assets/logo.png",
  "scripts/dev.sh",
  "pnpm-lock.yaml",
  "db/app.sqlite",
  "LICENSE"
];

const meta = {
  title: "Building blocks/Components/FileIcon",
  component: FileIcon,
  args: { path: "src/app.ts" },
  parameters: {
    docs: {
      description: {
        component:
          "Icon for a file or folder. Pass `path` to pick the glyph from the file extension (code, data, doc, config, image, script, lock, database, other), or `folder` with `open` for a closed or open folder. Decorative; always pair it with the name."
      }
    }
  }
} satisfies Meta<typeof FileIcon>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="by file kind">
        <div className="grid gap-2">
          {samples.map((path) => (
            <div key={path} className="flex items-center gap-2 text-sm">
              <FileIcon path={path} />
              <span>{path}</span>
            </div>
          ))}
        </div>
      </Specimen>
      <Specimen label="folder">
        <div className="grid gap-2">
          <div className="flex items-center gap-2 text-sm">
            <FileIcon folder />
            <span>src</span>
          </div>
          <div className="flex items-center gap-2 text-sm">
            <FileIcon folder open />
            <span>src</span>
          </div>
        </div>
      </Specimen>
      <Specimen label="custom className">
        <FileIcon path="src/app.ts" className="size-6 text-text" />
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[320px]">
      <CardContent className="grid gap-1 text-[13px]">
        <div className="flex items-center gap-2">
          <FileIcon folder open />
          <span>src</span>
        </div>
        <div className="flex items-center gap-2 pl-5">
          <FileIcon path="src/app.ts" />
          <span>app.ts</span>
        </div>
        <div className="flex items-center gap-2 pl-5">
          <FileIcon path="src/styles.css" />
          <span>styles.css</span>
        </div>
        <div className="flex items-center gap-2">
          <FileIcon folder />
          <span>docs</span>
        </div>
        <div className="flex items-center gap-2">
          <FileIcon path="README.md" />
          <span>README.md</span>
        </div>
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="flex gap-3">
        <FileIcon folder />
        <FileIcon folder open />
        {samples.map((path) => (
          <FileIcon key={path} path={path} />
        ))}
      </div>
    </ThemePair>
  )
};
