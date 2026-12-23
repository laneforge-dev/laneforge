import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { PageTransition } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { runViewTransition, transitionRegionAttribute } from "@/lib/motion";

const pages = [
  { id: "home", title: "Home", body: "5 lanes · 2 need you" },
  { id: "tasks", title: "Tasks", body: "12 open tasks across 2 repositories" },
  { id: "repositories", title: "Repositories", body: "api-gateway and web-app" }
] as const;

type PageId = (typeof pages)[number]["id"];

function Shell() {
  const [current, setCurrent] = useState<PageId>("home");
  const page = pages.find((candidate) => candidate.id === current) ?? pages[0];
  const go = (next: PageId) => {
    const from = pages.findIndex((candidate) => candidate.id === current);
    const to = pages.findIndex((candidate) => candidate.id === next);
    runViewTransition(() => setCurrent(next), { direction: to >= from ? "forward" : "back", region: "outer", sharedElement: null });
  };

  return (
    <div className="grid w-[560px] grid-cols-[140px_1fr] overflow-hidden rounded-lg border border-line bg-surface text-[13px]">
      <nav aria-label="Pages" className="grid content-start gap-0.5 border-r border-line p-2">
        {pages.map((candidate) => (
          <Button key={candidate.id} variant="ghost" size="sm" className="justify-start" aria-current={candidate.id === current ? "page" : undefined} onClick={() => go(candidate.id)}>
            {candidate.title}
          </Button>
        ))}
      </nav>
      <PageTransition className="grid min-h-[160px] content-start gap-1 p-4">
        <h2 className="m-0 text-[15px] font-semibold">{page.title}</h2>
        <p className="m-0 text-muted-foreground">{page.body}</p>
      </PageTransition>
    </div>
  );
}

const meta = {
  title: "Building blocks/Motion/PageTransition",
  component: PageTransition,
  parameters: {
    docs: {
      description: {
        component:
          "Marks a region that animates when the route changes. `runViewTransition` names every marked region for the View Transitions API, so only the page body cross-fades and slides while the rail stays put. `name` separates nested regions such as the page header. Without View Transitions support, or with reduced motion, the update applies at once."
      }
    }
  }
} satisfies Meta<typeof PageTransition>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Navigation: Story = {
  render: () => <Shell />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("heading", { name: "Home" }).closest(`[${transitionRegionAttribute}]`)).toHaveAttribute(transitionRegionAttribute, "page");
    await userEvent.click(canvas.getByRole("button", { name: "Tasks" }));
    await waitFor(() => expect(canvas.getByRole("heading", { name: "Tasks" })).toBeVisible());
    await expect(canvas.getByRole("button", { name: "Tasks" })).toHaveAttribute("aria-current", "page");
    await userEvent.click(canvas.getByRole("button", { name: "Home" }));
    await waitFor(() => expect(canvas.getByRole("heading", { name: "Home" })).toBeVisible());
  }
};

export const NavigationLight: Story = { ...Navigation, globals: { theme: "light" } };
