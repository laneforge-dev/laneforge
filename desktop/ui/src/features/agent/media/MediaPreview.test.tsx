import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiClient } from "../../../api/apiClient";
import type { AgentMedia } from "../../../api/types/media";
import { hostStore } from "../../../state/stores";
import { agentMedia } from "./mediaFixtures";
import { MediaPreview } from "./MediaPreview";

vi.mock("@/components/code/CodeViewer", () => ({
  default: ({ path, text, label }: { path: string; text: string; label: string }) => (
    <pre role="region" aria-label={label} data-path={path}>
      {text}
    </pre>
  )
}));

interface ContentResponse {
  status?: number;
  body: string | Blob;
  type?: string;
}

function serve(content: Record<string, ContentResponse>) {
  const fetcher = vi.fn(async (input: string | URL | Request) => {
    const id = /media\/([^/]+)\/content$/.exec(new URL(String(input)).pathname)?.[1] ?? "";
    const response = content[id] ?? { status: 404, body: JSON.stringify({ title: "Not found" }), type: "application/json" };
    return new Response(response.body, { status: response.status ?? 200, headers: { "Content-Type": response.type ?? "text/plain" } });
  });
  hostStore.set({ kind: "connected", client: new ApiClient({ port: 4000, token: "test" }, fetcher as unknown as typeof fetch), streamConnected: true });
  return fetcher;
}

function file(overrides: Partial<AgentMedia>): AgentMedia {
  return agentMedia({ kind: "File", sources: ["Written"], path: "/lane/out/file", ...overrides });
}

function renderPreview(media: AgentMedia) {
  render(<MediaPreview media={media} laneContext={null} position={1} total={1} canStepBack={false} canStepForward={false} onStep={vi.fn()} onJump={vi.fn()} />);
  return screen.getByRole("region", { name: "Preview" });
}

describe("MediaPreview", () => {
  const createObjectURL = URL.createObjectURL;
  const revokeObjectURL = URL.revokeObjectURL;

  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => "blob:preview");
    URL.revokeObjectURL = vi.fn();
  });

  afterEach(() => {
    URL.createObjectURL = createObjectURL;
    URL.revokeObjectURL = revokeObjectURL;
  });

  it("markdown_should_render_and_toggle_to_source", async () => {
    serve({ md: { body: "# Release notes\n\n- first" } });
    const preview = renderPreview(file({ id: "md", name: "notes.md", mediaType: "text/markdown" }));

    expect(within(preview).getByRole("status", { name: "Loading preview…" })).toBeInTheDocument();
    expect(await within(preview).findByRole("heading", { name: "Release notes" })).toBeInTheDocument();
    await userEvent.click(within(preview).getByRole("radio", { name: "Source" }));

    expect(await within(preview).findByRole("region", { name: "Source of notes.md" })).toHaveTextContent("# Release notes");
    expect(within(preview).queryByRole("heading", { name: "Release notes" })).not.toBeInTheDocument();
  });

  it("code_should_open_in_the_source_viewer_without_a_toggle", async () => {
    serve({ code: { body: "export const answer = 42;" } });
    const preview = renderPreview(file({ id: "code", name: "answer.ts", mediaType: "text/plain" }));

    const viewer = await within(preview).findByRole("region", { name: "Source of answer.ts" });
    expect(viewer).toHaveTextContent("export const answer = 42;");
    expect(viewer).toHaveAttribute("data-path", "answer.ts");
    expect(within(preview).queryByRole("radio")).not.toBeInTheDocument();
  });

  it("json_should_be_pretty_printed", async () => {
    serve({ json: { body: '{"name":"lane","count":2}', type: "application/json" } });
    const preview = renderPreview(file({ id: "json", name: "data.json", mediaType: "application/json" }));

    const viewer = await within(preview).findByRole("region", { name: "Source of data.json" });
    expect(viewer.textContent).toBe('{\n  "name": "lane",\n  "count": 2\n}');
  });

  it("csv_should_show_a_table_and_toggle_to_source", async () => {
    serve({ csv: { body: 'name,amount\n"Doe, Jane",12\nSmith,7\n', type: "text/csv" } });
    const preview = renderPreview(file({ id: "csv", name: "data.csv", mediaType: "text/csv" }));

    const table = await within(preview).findByRole("table", { name: "data.csv" });
    expect(within(table).getAllByRole("columnheader").map((cell) => cell.textContent)).toEqual(["name", "amount"]);
    expect(within(table).getByRole("cell", { name: "Doe, Jane" })).toBeInTheDocument();
    await userEvent.click(within(preview).getByRole("radio", { name: "Source" }));
    expect(await within(preview).findByRole("region", { name: "Source of data.csv" })).toHaveTextContent("Smith,7");
  });

  it("pdf_should_embed_the_content_url", async () => {
    serve({ pdf: { body: new Blob(["%PDF-1.7"]), type: "application/octet-stream" } });
    const preview = renderPreview(file({ id: "pdf", name: "report.pdf", mediaType: "application/pdf" }));

    expect(await within(preview).findByTitle("report.pdf")).toHaveAttribute("src", "blob:preview");
    const blob = vi.mocked(URL.createObjectURL).mock.calls[0][0] as Blob;
    expect(blob.type).toBe("application/pdf");
  });

  it("video_and_audio_should_use_native_players", async () => {
    serve({ video: { body: new Blob(["v"]), type: "video/mp4" }, audio: { body: new Blob(["a"]), type: "audio/mpeg" } });
    const { unmount } = render(
      <MediaPreview media={file({ id: "video", name: "demo.mp4", mediaType: "video/mp4" })} laneContext={null} position={1} total={2} canStepBack={false} canStepForward onStep={vi.fn()} onJump={vi.fn()} />
    );
    const video = await screen.findByLabelText("demo.mp4");
    expect(video.tagName).toBe("VIDEO");
    expect(video).toHaveAttribute("controls");
    unmount();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith("blob:preview");

    renderPreview(file({ id: "audio", name: "voice.mp3", mediaType: "audio/mpeg" }));
    expect((await screen.findByLabelText("voice.mp3")).tagName).toBe("AUDIO");
  });

  it("unsupported_types_should_say_so_without_loading", () => {
    const fetcher = serve({});
    const preview = renderPreview(file({ id: "zip", name: "bundle.zip", mediaType: "application/zip" }));

    expect(within(preview).getByRole("note")).toHaveTextContent("No preview for this file type.");
    expect(within(preview).getByRole("button", { name: "Open" })).toBeEnabled();
    expect(fetcher).not.toHaveBeenCalled();
  });

  it("too_large_files_should_not_load", () => {
    const fetcher = serve({});
    const preview = renderPreview(file({ id: "big", name: "huge.log", mediaType: "text/plain", sizeBytes: 3 * 1024 * 1024 }));

    expect(within(preview).getByRole("note")).toHaveTextContent("Too large to preview.");
    expect(fetcher).not.toHaveBeenCalled();
  });

  it("a_file_that_disappeared_should_say_so", async () => {
    serve({ gone: { status: 410, body: JSON.stringify({ title: "File no longer exists", errorCode: "Media.FileMissing" }), type: "application/problem+json" } });
    const preview = renderPreview(file({ id: "gone", name: "gone.txt", mediaType: "text/plain" }));

    expect(await within(preview).findByRole("note")).toHaveTextContent("The file no longer exists.");
    expect(within(preview).getByRole("button", { name: "Show in folder" })).toBeEnabled();
    expect(within(preview).getByRole("button", { name: "Copy path" })).toBeEnabled();
  });

  it("other_failures_should_show_the_problem", async () => {
    serve({ broken: { status: 500, body: JSON.stringify({ title: "Disk is not readable" }), type: "application/problem+json" } });
    const preview = renderPreview(file({ id: "broken", name: "broken.txt", mediaType: "text/plain" }));

    expect(await within(preview).findByRole("note")).toHaveTextContent("Disk is not readable");
  });

  it("footer_should_show_type_size_and_full_path_outside_a_lane", () => {
    serve({});
    const preview = renderPreview(file({ id: "zip", name: "bundle.zip", mediaType: "application/zip", path: "/elsewhere/bundle.zip" }));

    expect(within(preview).getByText("application/zip · 2 KB · /elsewhere/bundle.zip")).toBeInTheDocument();
  });
});
