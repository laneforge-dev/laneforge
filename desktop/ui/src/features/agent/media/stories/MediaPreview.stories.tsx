import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { lane } from "../../../../test/fixtures";
import { MediaPreview } from "../MediaPreview";
import { chartSvg, codeSample, csvSample, jsonSample, markdownNotes, pdfFile, resetMedia, seedMedia, storyFile, type MediaStoryFile } from "./mediaStoryData";

const laneContext: LaneContext = { repositoryId: "repo-1", lane: lane({ worktreePath: "/Users/dev/lanes/reports" }), overlapping: new Map() };

function Seeded({ file }: { file: MediaStoryFile }) {
  useState(() => seedMedia([file]));
  useEffect(() => resetMedia, []);
  return (
    <div className="grid h-[560px] w-[880px] rounded-md border border-line bg-surface p-4">
      <MediaPreview media={file.media} laneContext={laneContext} position={2} total={7} canStepBack canStepForward onStep={() => undefined} onJump={() => undefined} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Chat/Output preview",
  component: MediaPreview,
  parameters: {
    a11y: { context: { exclude: [".monaco-editor"] } },
    docs: {
      description: {
        component:
          "Preview pane of the Outputs dialog: header with navigation, view toggle and icon actions, a read-only body per file type, and a footer with type, size and the path relative to the lane. The host client is mocked. Light variants cover the main file types."
      }
    }
  }
} satisfies Meta<typeof MediaPreview>;

export default meta;
type Story = StoryObj<typeof meta>;

const base = { media: null, laneContext: null, position: 0, total: 0, canStepBack: false, canStepForward: false, onStep: () => undefined, onJump: () => undefined };

export const Markdown: Story = {
  args: base,
  render: () => <Seeded file={storyFile("notes.md", "text/markdown", markdownNotes)} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Quarterly notes" })).toBeVisible();
    await expect(canvas.getByText(/^text\/markdown · .+ · out\/notes\.md$/)).toBeVisible();
  }
};

export const MarkdownSource: Story = {
  args: base,
  render: () => <Seeded file={storyFile("notes.md", "text/markdown", markdownNotes)} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("radio", { name: "Source" }));
    await expect(await canvas.findByRole("region", { name: "Source of notes.md" }, { timeout: 10_000 })).toBeVisible();
  }
};

export const Code: Story = {
  args: base,
  render: () => <Seeded file={storyFile("useClock.ts", "text/plain", codeSample)} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("region", { name: "Source of useClock.ts" }, { timeout: 10_000 })).toBeVisible();
  }
};

export const Json: Story = {
  args: base,
  render: () => <Seeded file={storyFile("metrics.json", "application/json", jsonSample)} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("region", { name: "Source of metrics.json" }, { timeout: 10_000 })).toBeVisible();
  }
};

export const CsvTable: Story = {
  args: base,
  render: () => <Seeded file={storyFile("revenue.csv", "text/csv", csvSample)} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("table", { name: "revenue.csv" })).toBeVisible();
  }
};

export const Pdf: Story = {
  args: base,
  render: () => <Seeded file={pdfFile()} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByTitle("report.pdf")).toBeVisible();
  }
};

export const Video: Story = {
  args: base,
  render: () => <Seeded file={storyFile("demo.mp4", "video/mp4", "")} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByLabelText("demo.mp4")).toBeVisible();
  }
};

export const Image: Story = {
  args: base,
  render: () => <Seeded file={storyFile("revenue-chart.svg", "image/svg+xml", chartSvg, { kind: "Image", sources: ["Generated"] })} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
  }
};

export const Audio: Story = {
  args: base,
  render: () => <Seeded file={storyFile("standup.m4a", "audio/mp4", "")} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByLabelText("standup.m4a")).toBeVisible();
  }
};

export const Unsupported: Story = {
  args: base,
  render: () => <Seeded file={storyFile("slides.pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation")} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("No preview for this file type.")).toBeVisible();
  }
};

export const TooLarge: Story = {
  args: base,
  render: () => <Seeded file={storyFile("build.log", "text/plain", undefined, { sizeBytes: 12 * 1024 * 1024 })} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("Too large to preview.")).toBeVisible();
  }
};

export const Missing: Story = {
  args: base,
  render: () => <Seeded file={storyFile("gone.md", "text/markdown", undefined, { missing: true })} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("The file no longer exists.")).toBeVisible();
  }
};

export const Loading: Story = {
  args: base,
  render: () => <Seeded file={{ ...storyFile("notes.md", "text/markdown", markdownNotes), pending: true }} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("status", { name: "Loading preview…" })).toBeVisible();
  }
};

export const MarkdownLight: Story = { ...Markdown, globals: { theme: "light" } };

export const CodeLight: Story = { ...Code, globals: { theme: "light" } };

export const JsonLight: Story = { ...Json, globals: { theme: "light" } };

export const CsvTableLight: Story = { ...CsvTable, globals: { theme: "light" } };

export const PdfLight: Story = { ...Pdf, globals: { theme: "light" } };

export const ImageLight: Story = { ...Image, globals: { theme: "light" } };

export const AudioLight: Story = { ...Audio, globals: { theme: "light" } };

export const VideoLight: Story = { ...Video, globals: { theme: "light" } };

export const UnsupportedLight: Story = { ...Unsupported, globals: { theme: "light" } };
