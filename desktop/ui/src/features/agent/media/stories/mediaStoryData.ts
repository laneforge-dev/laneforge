import type { ApiClient } from "../../../../api/apiClient";
import type { AgentMedia, AgentMediaQuery } from "../../../../api/types/media";
import { hostStore } from "../../../../state/stores";
import { agentMedia } from "../mediaFixtures";

export const markdownNotes = `# Quarterly notes

Revenue grew in **Q3**, mostly from the new self-serve plan.

## Next steps

- Share the chart with the team
- Re-run the forecast with \`--weekly\`

| Quarter | Revenue |
| --- | ---: |
| Q1 | 120 |
| Q2 | 135 |
| Q3 | 162 |
`;

export const codeSample = `import { useEffect, useState } from "react";

export function useClock(intervalMs = 1000): Date {
  const [now, setNow] = useState(() => new Date());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), intervalMs);
    return () => window.clearInterval(timer);
  }, [intervalMs]);

  return now;
}
`;

export const jsonSample = JSON.stringify({ quarter: "Q3", revenue: 162, growth: [0.12, 0.2], regions: { eu: 71, us: 91 } });

export const csvSample = "quarter,region,revenue\nQ1,EU,52\nQ1,US,68\nQ2,EU,60\nQ2,US,75\nQ3,EU,71\nQ3,US,91\n";

function pdfSample(): string {
  const stream = "BT /F1 24 Tf 72 720 Td (Quarterly report) Tj ET";
  const objects = [
    "<< /Type /Catalog /Pages 2 0 R >>",
    "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
    `<< /Length ${stream.length} >>\nstream\n${stream}\nendstream`,
    "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
  ];
  let body = "%PDF-1.4\n";
  const offsets = objects.map((object, index) => {
    const offset = body.length;
    body += `${index + 1} 0 obj\n${object}\nendobj\n`;
    return offset;
  });
  const xref = body.length;
  body += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n${offsets.map((offset) => `${String(offset).padStart(10, "0")} 00000 n \n`).join("")}`;
  body += `trailer\n<< /Size ${objects.length + 1} /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`;
  return body;
}

export interface MediaStoryFile {
  media: AgentMedia;
  content?: string;
  pending?: boolean;
}

export function storyFile(name: string, mediaType: string, content?: string, overrides: Partial<AgentMedia> = {}): MediaStoryFile {
  return {
    media: agentMedia({
      id: name,
      kind: "File",
      name,
      mediaType,
      sources: ["Written"],
      sizeBytes: content === undefined ? 48_000 : new Blob([content]).size,
      path: `/Users/dev/lanes/reports/out/${name}`,
      ...overrides
    }),
    content
  };
}

export const pdfFile = (): MediaStoryFile => storyFile("report.pdf", "application/pdf", pdfSample());

export const chartSvg = `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="360" viewBox="0 0 640 360"><rect width="640" height="360" fill="#f4f5f7"/><rect x="80" y="200" width="80" height="120" fill="#5b8def"/><rect x="200" y="150" width="80" height="170" fill="#5b8def"/><rect x="320" y="90" width="80" height="230" fill="#5b8def"/><rect x="440" y="60" width="80" height="260" fill="#3f6fd1"/></svg>`;

export interface MediaListOptions {
  listPending?: boolean;
  listError?: string;
}

export function seedMedia(files: MediaStoryFile[], options: MediaListOptions = {}) {
  const byId = new Map(files.map((file) => [file.media.id, file]));
  const client = {
    getAgentMedia: (_sessionId: string, query: AgentMediaQuery = {}) => {
      if (options.listPending) {
        return new Promise(() => undefined);
      }
      if (options.listError) {
        return Promise.reject(new Error(options.listError));
      }
      const search = query.search?.toLowerCase();
      const items = files
        .map((file) => file.media)
        .filter(
          (item) =>
            (!query.kind || item.kind === query.kind) &&
            (!query.sources?.length || item.sources.some((source) => query.sources!.includes(source))) &&
            (!search || item.name.toLowerCase().includes(search))
        );
      return Promise.resolve({ items: query.limit === 1 ? items.slice(0, 1) : items, nextCursor: null, total: items.length });
    },
    getAgentMediaContent: (_sessionId: string, mediaId: string) => {
      const file = byId.get(mediaId);
      return file?.pending ? new Promise<Blob>(() => undefined) : Promise.resolve(new Blob([file?.content ?? ""], { type: file?.media.mediaType }));
    },
    openAgentMedia: () => Promise.resolve(),
    revealAgentMedia: () => Promise.resolve()
  } as unknown as ApiClient;
  hostStore.set({ kind: "connected", client, streamConnected: true });
}

export function resetMedia() {
  hostStore.set({ kind: "starting" });
}
