import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Page } from "../Page";
import { Topbar } from "../Topbar";

const meta = {
  title: "App/Shell/Layouts/Page",
  component: Page,
  args: { children: null },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Scrolling content area under a Topbar. It owns the vertical scroll and the responsive padding; wrap the page content in it so every view has the same gutters."
      }
    }
  },
  render: (args) => (
    <div className="flex h-[480px] flex-col bg-bg">
      <Topbar title="Spend" subtitle="Spend by repository, lane and agent" />
      <Page {...args}>
        <div className="grid grid-cols-3 gap-4">
          {Array.from({ length: 9 }, (_, index) => (
            <Card key={index}>
              <CardHeader>
                <CardTitle>Card {index + 1}</CardTitle>
              </CardHeader>
              <CardContent className="text-muted-foreground">Page content scrolls under the sticky topbar.</CardContent>
            </Card>
          ))}
        </div>
      </Page>
    </div>
  )
} satisfies Meta<typeof Page>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};
