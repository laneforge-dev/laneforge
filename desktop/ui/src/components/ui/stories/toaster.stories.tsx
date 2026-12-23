import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect } from "react";
import { toast } from "sonner";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Toaster } from "../toaster";

type Theme = "light" | "dark";

type ToastSet = "mixed" | "heights" | "action" | "kinds" | "long";

function showToasts(toasterId: string, set: ToastSet) {
  const options = { toasterId, duration: Infinity };
  const ids = toastSets[set](options);
  return () => ids.forEach((id) => toast.dismiss(id));
}

type ToastOptions = { toasterId: string; duration: number };

function heightToasts(options: ToastOptions) {
  return [
    toast.warning("Lane oauth-refresh is 9 commits behind main", {
      ...options,
      description:
        "Update it before you merge so the overlap check compares against the current main. Agents in this lane keep running while the update merges main into lf/oauth-refresh, and any merge conflicts show up on the lane row."
    }),
    toast.success("Created lane retry-policy", { ...options, description: "Agent started with Claude · Sonnet 5.5." }),
    toast.success("Path copied", options)
  ];
}

function actionToasts(options: ToastOptions) {
  return [toast("Moved API-14 to Trash", { ...options, description: "Restore it from Trash within 30 days.", action: { label: "Undo", onClick: () => undefined } })];
}

function kindToasts(options: ToastOptions) {
  return [
    toast.loading("Pushing lf/rate-limit-headers…", options),
    toast.info("Agent hooks installed", { ...options, description: "Claude reports status to Laneforge." }),
    toast.warning("Model list is out of date", { ...options, description: "The previous list stays." }),
    toast.error("The agent could not be stopped. Try again.", options),
    toast.success("Settings saved", options)
  ];
}

function longToasts(options: ToastOptions) {
  return [
    toast.error("Could not remove the worktree /Users/someone/Projects/laneforge/.laneforge/worktrees/feature-rate-limit-headers-with-retry-after-support", {
      ...options,
      description:
        "Git reported: fatal: '/Users/someone/Projects/laneforge/.laneforge/worktrees/feature-rate-limit-headers-with-retry-after-support' contains modified or untracked files, use --force to delete it. Commit or stash the changes in the lane first, then remove it again.",
      action: { label: "Open folder", onClick: () => undefined }
    }),
    toast.warning("The agent in lane oauth-refresh stopped because its usage limit was reached and it will resume automatically after the window resets", {
      ...options,
      action: { label: "Details", onClick: () => undefined },
      cancel: { label: "Hide", onClick: () => undefined }
    }),
    toast.success("Short toast in front", options)
  ];
}

function mixedToasts(options: ToastOptions) {
  return [
    toast.error("Could not push lane feature/fix-login-redirect to origin", {
      ...options,
      description:
        "The remote rejected the push because the branch is behind. Pull the latest changes, resolve any conflicts in the worktree and push again, or force push if you rewrote the history on purpose.",
      action: { label: "Open Git", onClick: () => undefined }
    }),
    toast.info("Agent hooks installed", { ...options, description: "Claude reports status to Laneforge." }),
    toast.success("Settings saved", options)
  ];
}

const toastSets: Record<ToastSet, (options: ToastOptions) => (string | number)[]> = {
  mixed: mixedToasts,
  heights: heightToasts,
  action: actionToasts,
  kinds: kindToasts,
  long: longToasts
};

function ToastStack({ theme, expand, set = "mixed" }: { theme: Theme; expand: boolean; set?: ToastSet }) {
  const toasterId = `story-${theme}`;
  useEffect(() => showToasts(toasterId, set), [toasterId, set]);
  return (
    <div data-theme={theme} className="relative w-[420px] bg-bg text-text [transform:translateZ(0)]" data-testid={`stack-${theme}`} style={{ colorScheme: theme, height: set === "long" ? 640 : 420 }}>
      <Toaster
        id={toasterId}
        theme={theme}
        expand={expand}
        offset={16}
        containerAriaLabel={`Notifications ${theme}`}
        closeButtonAriaLabel="Dismiss"
      />
    </div>
  );
}

function ToastStackPair({ expand, set }: { expand: boolean; set?: ToastSet }) {
  return (
    <div className="flex w-fit overflow-hidden rounded-md border border-line">
      <ToastStack theme="light" expand={expand} set={set} />
      <ToastStack theme="dark" expand={expand} set={set} />
    </div>
  );
}

const meta = {
  title: "App/Shell/Toasts",
  component: Toaster,
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "App toaster on top of sonner. Every story shows the light and dark theme side by side. Collapsed, only the front toast shows its content and the toasts behind show only their edges; hover or keyboard focus expands the stack. Titles and descriptions wrap to their full length, the toast grows with them."
      }
    }
  },
  args: { closeButtonAriaLabel: "Dismiss" },
  render: () => <ToastStackPair expand={false} />
} satisfies Meta<typeof Toaster>;

export default meta;
type Story = StoryObj<typeof meta>;

function backToastTitle(stack: HTMLElement) {
  const title = stack.querySelector<HTMLElement>('[data-sonner-toast][data-front="false"] [data-title]');
  if (!title) throw new Error("No back toast rendered");
  return title;
}

function isShown(element: HTMLElement) {
  const style = getComputedStyle(element);
  return style.visibility === "visible" && style.opacity === "1";
}

function isHidden(element: HTMLElement) {
  const style = getComputedStyle(element);
  return style.visibility === "hidden" && style.opacity === "0";
}

export const Collapsed: Story = {
  render: () => <ToastStackPair expand={false} />,
  play: async ({ canvasElement }) => {
    const stack = await waitFor(() => {
      const element = canvasElement.querySelector<HTMLElement>('[data-testid="stack-light"]');
      if (!element || element.querySelectorAll("[data-sonner-toast]").length < 3) throw new Error("Toasts not rendered");
      return element;
    });
    await waitFor(() => expect(isHidden(backToastTitle(stack))).toBe(true), { timeout: 2000 });
    await userEvent.hover(stack.querySelector<HTMLElement>("[data-sonner-toaster]")!);
    await waitFor(() => expect(isShown(backToastTitle(stack))).toBe(true), { timeout: 2000 });
    await userEvent.unhover(stack.querySelector<HTMLElement>("[data-sonner-toaster]")!);
    await waitFor(() => expect(isHidden(backToastTitle(stack))).toBe(true), { timeout: 2000 });
  }
};

export const Expanded: Story = {
  render: () => <ToastStackPair expand />,
  play: async ({ canvasElement }) => {
    const stack = await waitFor(() => {
      const element = canvasElement.querySelector<HTMLElement>('[data-testid="stack-dark"]');
      if (!element || element.querySelectorAll("[data-sonner-toast]").length < 3) throw new Error("Toasts not rendered");
      return element;
    });
    await waitFor(() => expect(isShown(backToastTitle(stack))).toBe(true), { timeout: 2000 });
  }
};

export const Keyboard: Story = {
  render: () => <ToastStack theme="dark" expand={false} />,
  play: async ({ canvasElement }) => {
    const stack = await waitFor(() => {
      const element = canvasElement.querySelector<HTMLElement>('[data-testid="stack-dark"]');
      if (!element || element.querySelectorAll("[data-sonner-toast]").length < 3) throw new Error("Toasts not rendered");
      return element;
    });
    await waitFor(() => expect(isHidden(backToastTitle(stack))).toBe(true), { timeout: 2000 });
    await userEvent.tab();
    await expect(stack.contains(document.activeElement)).toBe(true);
    await waitFor(() => expect(isShown(backToastTitle(stack))).toBe(true), { timeout: 2000 });
  }
};

async function renderedStack(canvasElement: HTMLElement, theme: Theme, count: number) {
  return waitFor(() => {
    const element = canvasElement.querySelector<HTMLElement>(`[data-testid="stack-${theme}"]`);
    if (!element || element.querySelectorAll("[data-sonner-toast]").length < count) throw new Error("Toasts not rendered");
    return element;
  });
}

export const DifferentHeights: Story = {
  render: () => <ToastStackPair expand set="heights" />,
  play: async ({ canvasElement }) => {
    const stack = await renderedStack(canvasElement, "light", 3);
    await waitFor(() => {
      const heights = [...stack.querySelectorAll<HTMLElement>("[data-sonner-toast]")].map((toastElement) => toastElement.getBoundingClientRect().height);
      expect(new Set(heights.map(Math.round)).size).toBeGreaterThan(1);
    });
  }
};

export const DifferentHeightsCollapsed: Story = {
  render: () => <ToastStackPair expand={false} set="heights" />,
  play: async ({ canvasElement }) => {
    const stack = await renderedStack(canvasElement, "dark", 3);
    await waitFor(() => expect(isHidden(backToastTitle(stack))).toBe(true), { timeout: 2000 });
  }
};

export const ActionToast: Story = {
  render: () => <ToastStackPair expand={false} set="action" />,
  play: async ({ canvasElement }) => {
    const stack = await renderedStack(canvasElement, "light", 1);
    const undo = await within(stack).findByRole("button", { name: "Undo" });
    await waitFor(() => expect(undo).toBeVisible());
    await expect(within(stack).getByRole("button", { name: "Dismiss" })).toBeInTheDocument();
  }
};

export const Kinds: Story = {
  render: () => <ToastStackPair expand set="kinds" />,
  play: async ({ canvasElement }) => {
    const stack = await renderedStack(canvasElement, "dark", 5);
    await expect([...stack.querySelectorAll("[data-sonner-toast]")].map((element) => element.getAttribute("data-type"))).toEqual(
      expect.arrayContaining(["loading", "info", "warning", "error", "success"])
    );
  }
};

function isFullyShown(element: HTMLElement) {
  return element.scrollWidth <= element.clientWidth && element.scrollHeight <= element.clientHeight;
}

function longToast(stack: HTMLElement) {
  const element = [...stack.querySelectorAll<HTMLElement>("[data-sonner-toast]")].find((toastElement) => toastElement.textContent?.includes("Could not remove the worktree"));
  if (!element) throw new Error("Long toast not rendered");
  return element;
}

export const LongText: Story = {
  render: () => <ToastStackPair expand set="long" />,
  play: async ({ canvasElement }) => {
    for (const theme of ["light", "dark"] as const) {
      const stack = await renderedStack(canvasElement, theme, 3);
      const toastElement = longToast(stack);
      const title = toastElement.querySelector<HTMLElement>("[data-title]")!;
      const description = toastElement.querySelector<HTMLElement>("[data-description]")!;
      await waitFor(() => expect(isShown(title)).toBe(true), { timeout: 2000 });
      await expect(isFullyShown(title)).toBe(true);
      await expect(isFullyShown(description)).toBe(true);
      await expect(title.getBoundingClientRect().height).toBeGreaterThan(30);
      await expect(description.getBoundingClientRect().bottom).toBeLessThanOrEqual(toastElement.getBoundingClientRect().bottom);
      await expect(within(toastElement).getByRole("button", { name: "Open folder" })).toBeVisible();
      const close = within(toastElement).getByRole("button", { name: "Dismiss" });
      await expect(close.getBoundingClientRect().top - title.getBoundingClientRect().top).toBeLessThan(4);
    }
  }
};

export const LongTextCollapsed: Story = {
  render: () => <ToastStackPair expand={false} set="long" />,
  play: async ({ canvasElement }) => {
    const stack = await renderedStack(canvasElement, "light", 3);
    await waitFor(() => expect(isHidden(longToast(stack).querySelector<HTMLElement>("[data-title]")!)).toBe(true), { timeout: 2000 });
    await userEvent.hover(stack.querySelector<HTMLElement>("[data-sonner-toaster]")!);
    await waitFor(() => expect(isShown(longToast(stack).querySelector<HTMLElement>("[data-title]")!)).toBe(true), { timeout: 2000 });
    await waitFor(() => {
      const boxes = [...stack.querySelectorAll<HTMLElement>("[data-sonner-toast]")].map((element) => element.getBoundingClientRect());
      boxes.forEach((box, index) => boxes.slice(index + 1).forEach((other) => expect(box.bottom <= other.top + 1 || other.bottom <= box.top + 1).toBe(true)));
    }, { timeout: 2000 });
  }
};
