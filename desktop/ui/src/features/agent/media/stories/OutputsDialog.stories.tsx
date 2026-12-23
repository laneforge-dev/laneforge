import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { outputMediaSources } from "../../../../api/types/media";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { lane } from "../../../../test/fixtures";
import { MediaDialog } from "../MediaDialog";
import { MediaFileChip } from "../MediaFileChip";
import { OutputsButton } from "../OutputsButton";
import { chartSvg, codeSample, csvSample, jsonSample, markdownNotes, pdfFile, resetMedia, seedMedia, storyFile, type MediaListOptions, type MediaStoryFile } from "./mediaStoryData";

const laneContext: LaneContext = { repositoryId: "repo-1", lane: lane({ worktreePath: "/Users/dev/lanes/reports" }), overlapping: new Map() };

const outputs: MediaStoryFile[] = [
  storyFile("notes.md", "text/markdown", markdownNotes, { eventSequence: 14 }),
  storyFile("revenue-chart.svg", "image/svg+xml", chartSvg, { kind: "Image", sources: ["Generated"], eventSequence: 12 }),
  storyFile("revenue.csv", "text/csv", csvSample, { eventSequence: 10 }),
  storyFile("metrics.json", "application/json", jsonSample, { sources: ["Mentioned"], eventSequence: 8 }),
  { ...pdfFile(), media: { ...pdfFile().media, sources: ["Sent"], eventSequence: 6 } },
  storyFile("useClock.ts", "text/plain", codeSample, { eventSequence: 4 }),
  storyFile("standup.m4a", "audio/mp4", "", { eventSequence: 3 }),
  storyFile("demo.mp4", "video/mp4", "", { eventSequence: 2 })
];

function Seeded({ files, options, around = null }: { files: MediaStoryFile[]; options?: MediaListOptions; around?: string | null }) {
  useState(() => seedMedia(files, options));
  useEffect(() => resetMedia, []);
  return (
    <MediaDialog sessionId="agent-1" around={around} sources={outputMediaSources} title="Outputs" laneContext={laneContext} onClose={() => undefined} onJump={() => undefined} />
  );
}

function SeededButton() {
  const [open, setOpen] = useState(false);
  useState(() => seedMedia(outputs));
  useEffect(() => resetMedia, []);
  return (
    <>
      <OutputsButton sessionId="agent-1" onOpen={() => setOpen(true)} />
      {open && (
        <MediaDialog sessionId="agent-1" around={null} sources={outputMediaSources} title="Outputs" laneContext={laneContext} onClose={() => setOpen(false)} onJump={() => setOpen(false)} />
      )}
    </>
  );
}

function SeededChip() {
  useState(() => seedMedia(outputs));
  useEffect(() => resetMedia, []);
  return <MediaFileChip sessionId="agent-1" media={outputs[0].media} />;
}

const meta = {
  title: "App/Lane/Chat/Outputs",
  component: MediaDialog,
  parameters: {
    layout: "fullscreen",
    a11y: { context: { exclude: [".monaco-editor"] } },
    docs: {
      description: {
        component:
          "Outputs dialog of a lane session: search and type/source filter, the list of files the agent wrote, generated, sent or mentioned, and the preview pane. Opens from the Outputs button in the session header. The host client is mocked."
      }
    }
  },
  args: { sessionId: "agent-1", around: null, sources: outputMediaSources, title: "Outputs", onClose: () => undefined, onJump: () => undefined },
  render: () => <Seeded files={outputs} />
} satisfies Meta<typeof MediaDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

function body(canvasElement: HTMLElement) {
  return within(canvasElement.ownerDocument.body);
}

export const Loaded: Story = {
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const dialog = within(await page.findByRole("dialog", { name: "Outputs" }));
    const list = within(dialog.getByRole("list", { name: "Outputs" }));
    await expect(await list.findByText("notes.md")).toBeVisible();
    await expect(list.getByText("demo.mp4")).toBeInTheDocument();
    await expect(await dialog.findByRole("heading", { name: "Quarterly notes" })).toBeVisible();
    await expect(dialog.getByText("1 / 8")).toBeVisible();
  }
};

export const LoadedLight: Story = { ...Loaded, globals: { theme: "light" } };

export const SelectedImage: Story = {
  render: () => <Seeded files={outputs} around="revenue-chart.svg" />,
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await userEvent.click(await within(dialog.getByRole("list", { name: "Outputs" })).findByText("revenue-chart.svg"));
    await expect(await dialog.findByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
  }
};

export const SelectedImageLight: Story = { ...SelectedImage, globals: { theme: "light" } };

export const FilterMenuOpen: Story = {
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const dialog = within(await page.findByRole("dialog", { name: "Outputs" }));
    await userEvent.click(await dialog.findByRole("button", { name: "Filter (active)" }));
    await expect(await page.findByRole("menuitemcheckbox", { name: "Generated" })).toHaveAttribute("aria-checked", "true");
    await expect(page.getByRole("menuitemradio", { name: "All" })).toHaveAttribute("aria-checked", "true");
  }
};

export const FilterMenuOpenLight: Story = { ...FilterMenuOpen, globals: { theme: "light" } };

export const Searching: Story = {
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await userEvent.type(await dialog.findByRole("searchbox", { name: "Search outputs" }), "revenue");
    const list = within(dialog.getByRole("list", { name: "Outputs" }));
    await waitFor(() => expect(list.queryByText("notes.md")).not.toBeInTheDocument());
    await expect(list.getByText("revenue.csv")).toBeVisible();
  }
};

export const NoMatch: Story = {
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await userEvent.type(await dialog.findByRole("searchbox", { name: "Search outputs" }), "invoice");
    await expect(await dialog.findByText("No outputs match the filter.")).toBeVisible();
  }
};

export const Empty: Story = {
  render: () => <Seeded files={[]} />,
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await expect(await dialog.findByText("No outputs match the filter.")).toBeVisible();
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const Loading: Story = {
  render: () => <Seeded files={outputs} options={{ listPending: true }} />,
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await expect(await dialog.findByText("Loading…")).toBeVisible();
  }
};

export const LoadError: Story = {
  render: () => <Seeded files={outputs} options={{ listError: "The host did not answer." }} />,
  play: async ({ canvasElement }) => {
    const dialog = within(await body(canvasElement).findByRole("dialog", { name: "Outputs" }));
    await expect(await dialog.findByText(/The host did not answer\./)).toBeVisible();
  }
};

export const OpenFromButton: Story = {
  parameters: { layout: "centered" },
  render: () => <SeededButton />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const button = await canvas.findByRole("button", { name: "Outputs (8)" });
    await userEvent.click(button);
    await expect(await body(canvasElement).findByRole("dialog", { name: "Outputs" })).toBeVisible();
  }
};

export const FileChipMenu: Story = {
  parameters: { layout: "centered" },
  render: () => <SeededChip />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "More actions for notes.md" }));
    const menu = within(await body(canvasElement).findByRole("menu"));
    await waitFor(() => expect(menu.getByRole("menuitem", { name: "Show in folder" })).toBeVisible());
    await expect(menu.getByRole("menuitem", { name: "Copy path" })).toBeVisible();
  }
};

export const FileChipMenuLight: Story = { ...FileChipMenu, globals: { theme: "light" } };
