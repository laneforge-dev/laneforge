import type { Meta, StoryObj } from "@storybook/react-vite";
import { SlidersHorizontal } from "lucide-react";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { HeaderAction } from "../../HeaderAction";
import { Page } from "../Page";
import { PageHeader, TabbedPage } from "../TabbedPage";

type Tab = "overview" | "details" | "history";

const tabs: { value: Tab; label: string }[] = [
  { value: "overview", label: "Overview" },
  { value: "details", label: "Details" },
  { value: "history", label: "History" }
];

function Body({ text }: { text: string }) {
  return (
    <Page>
      <p className="text-muted-foreground">{text}</p>
    </Page>
  );
}

function Sample({ initial = "overview" }: { initial?: Tab }) {
  const [value, setValue] = useState<Tab>(initial);
  return (
    <div className="h-[420px]">
      <TabbedPage title="Report" tabsLabel="Report" tabs={tabs} value={value} onChange={setValue} panelLabel={tabs.find((tab) => tab.value === value)!.label}>
        {value === "overview" && (
          <>
            <PageHeader subtitle="Summary of the last seven days" />
            <Body text="Overview body" />
          </>
        )}
        {value === "details" && (
          <>
            <PageHeader subtitle="Every entry, newest first">
              <HeaderAction label="Edit filters" icon={<SlidersHorizontal aria-hidden="true" />} keys={["E"]} onClick={() => {}} />
            </PageHeader>
            <Body text="Details body" />
          </>
        )}
        {value === "history" && <Body text="History body, without a subtitle" />}
      </TabbedPage>
    </div>
  );
}

const meta = {
  title: "App/Shell/Layouts/Tabbed page",
  component: Sample,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Page shell for pages with sub pages. The topbar and the underline tabs mount once, so the underline slides between tabs; only the panel below changes. A sub page adds its subtitle and header actions with `PageHeader`, which portals them into the topbar and removes them when the sub page unmounts."
      }
    }
  }
} satisfies Meta<typeof Sample>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const WithHeaderActions: Story = { args: { initial: "details" } };

export const KeepsHeaderMounted: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const header = canvasElement.querySelector('[data-slot="topbar"]');
    await userEvent.click(canvas.getByRole("tab", { name: "Details" }));
    await expect(canvas.getByRole("button", { name: "Edit filters" })).toBeVisible();
    await expect(canvas.getByText("Every entry, newest first")).toBeVisible();
    await userEvent.click(canvas.getByRole("tab", { name: "History" }));
    await expect(canvas.queryByRole("button", { name: "Edit filters" })).toBeNull();
    await expect(canvasElement.querySelector('[data-slot="topbar"]')).toBe(header);
  }
};
