import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { MarkdownText } from "../MarkdownText";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const sample = `# Heading one

## Heading two

Paragraph with **bold**, *italic*, \`inline code\` and a [link](https://example.com).

- First item
- Second item
  - Nested item

1. Step one
2. Step two

> Quoted note from the agent.

\`\`\`ts
const lane = createLane("lf/login");
\`\`\`

| Name | Status |
| ---- | ------ |
| api  | Idle   |
| web  | Busy   |

![diagram](https://example.com/a.png)
`;

const meta = {
  title: "Building blocks/Components/Markdown/MarkdownText",
  component: MarkdownText,
  args: { text: sample },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Renders GitHub-flavoured Markdown from agents. Raw HTML is skipped, links are shown as inert text and images as `[alt]` placeholders."
      }
    }
  },
  decorators: [(Story) => <div className="w-[560px]">{Story()}</div>]
} satisfies Meta<typeof MarkdownText>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="plain paragraph">
        <MarkdownText text="Just a short sentence." />
      </Specimen>
      <Specimen label="html skipped">
        <MarkdownText text={"Before <script>alert(1)</script> after"} />
      </Specimen>
      <Specimen label="image without alt">
        <MarkdownText text="![](https://example.com/a.png)" />
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  decorators: [(Story) => <div>{Story()}</div>],
  render: () => (
    <Card className="w-[480px]">
      <CardHeader>
        <CardTitle>Agent response</CardTitle>
      </CardHeader>
      <CardContent>
        <MarkdownText text={"I fixed the **login redirect**.\n\n- Updated `session.ts`\n- Added a regression test\n\n```ts\nawait signIn(user);\n```\n\n> Run the tests before merging."} />
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  decorators: [(Story) => <div className="w-[1040px]">{Story()}</div>],
  render: () => (
    <ThemePair>
      <MarkdownText text={sample} />
    </ThemePair>
  )
};
