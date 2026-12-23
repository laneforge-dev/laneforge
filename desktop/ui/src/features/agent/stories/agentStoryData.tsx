import { useEffect, useState, type ReactNode } from "react";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentEvent, AgentSession } from "../../../api/types/agents";
import type { AgentCatalogEntry } from "../../../api/types/agentCatalog";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { agentModelsStore } from "../../../domain/agentModels/agentModels";
import { limitWindow, limitsSnapshot } from "../../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../../domain/usageLimits/usageLimitsStore";
import type { ComposerAttachment, AttachmentsController } from "../../../components/attachments/useAttachments";
import { agentEventsStore, agentHistoryStore, agentsStore, hostStore } from "../../../state/stores";
import { agentCatalog, agentModels, catalogAgent, codexAgent, event, session } from "../../../test/fixtures";

const minute = 60_000;
const hour = 60 * minute;

export function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

function inFuture(ms: number): string {
  return new Date(Date.now() + ms).toISOString();
}

const screenshotSvg = `<svg xmlns="http://www.w3.org/2000/svg" width="320" height="200" viewBox="0 0 320 200"><rect width="320" height="200" fill="#1c2128"/><rect x="16" y="16" width="288" height="28" rx="4" fill="#2d333b"/><rect x="16" y="60" width="180" height="12" rx="3" fill="#444c56"/><rect x="16" y="82" width="240" height="12" rx="3" fill="#444c56"/><rect x="16" y="104" width="120" height="12" rx="3" fill="#444c56"/><rect x="16" y="150" width="96" height="30" rx="4" fill="#d29922"/></svg>`;

const screenshotUrl = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(screenshotSvg)}`;

export const oauthSession = session({
  id: "agent-oauth",
  repositoryId: "repo-api",
  laneId: "lane-oauth-refresh",
  cwd: "/Users/dev/lanes/oauth-refresh",
  title: "Fix OAuth token refresh after provider timeouts",
  agentId: "claude-code",
  model: "opus",
  effort: "high",
  status: "Idle",
  mode: "acceptEdits",
  totalCostUsd: 0.42,
  createdAt: ago(45 * minute),
  updatedAt: ago(3 * minute)
});

export const runningSession: AgentSession = { ...oauthSession, status: "Running", updatedAt: ago(0) };

export const codexSession = session({
  ...oauthSession,
  id: "agent-retry",
  agentId: "codex",
  model: "gpt-6.3-astra",
  effort: "medium",
  laneId: "lane-retry-policy",
  cwd: "/Users/dev/lanes/retry-policy",
  title: "Add jittered retry to the HTTP client"
});

export function chat(sessionId: string, lines: Partial<AgentEvent>[]): AgentEvent[] {
  return lines.map((line, index) => event(index + 1, { sessionId, createdAt: ago((lines.length - index) * minute), ...line }));
}

export function toolCall(id: string, name: string, input: object, result: string | null, extra: Partial<AgentEvent> = {}): Partial<AgentEvent>[] {
  const use: Partial<AgentEvent> = { kind: "ToolUse", toolName: name, toolUseId: id, toolInput: JSON.stringify(input) };
  return result === null ? [use] : [use, { kind: "ToolResult", toolUseId: id, text: result, ...extra }];
}

const oauthConversation: Partial<AgentEvent>[] = [
  { kind: "Prompt", text: "API-12: Fix OAuth token refresh after provider timeouts. Start with the UTC bug." },
  { kind: "Thinking", text: "The refresh window is computed from expires_at. If the provider sends local time, the window shifts by the UTC offset." },
  ...toolCall("t1", "Read", { file_path: "/Users/dev/lanes/oauth-refresh/src/auth/tokenRefresh.ts", offset: 1, limit: 48 }, "1\timport { clock } from \"../time\";\n2\t\n3\texport function refreshAt(expiresAt: string) {\n4\t  return Date.parse(expiresAt) - 60_000;\n5\t}", { toolResultData: JSON.stringify({ file: { startLine: 1, numLines: 48, totalLines: 112 } }) }),
  ...toolCall("t2", "Edit", { file_path: "/Users/dev/lanes/oauth-refresh/src/auth/tokenRefresh.ts", old_string: "  return Date.parse(expiresAt) - 60_000;", new_string: "  return toUtc(expiresAt).getTime() - 60_000;" }, "The file has been updated."),
  ...toolCall("t3", "Bash", { command: "pnpm vitest run src/auth", description: "Run auth tests" }, " ✓ src/auth/tokenRefresh.test.ts (6 tests) 41ms\n ✓ src/auth/errors.test.ts (3 tests) 12ms\n\n Test Files  2 passed (2)\n      Tests  9 passed (9)"),
  { kind: "FileChange", filePath: "/Users/dev/lanes/oauth-refresh/src/auth/tokenRefresh.ts" },
  { kind: "Text", text: "The expiry comes back in local time from the provider, so the refresh window was off by the UTC offset. I normalized it to UTC and added one retry on timeout. All 9 auth tests pass." },
  { kind: "Usage", costUsd: 0.18, inputTokens: 18_400, outputTokens: 2_150, costSource: "Reported" }
];

export const oauthEvents = chat(oauthSession.id, oauthConversation);

export const runningEvents = chat(runningSession.id, [
  { kind: "Prompt", text: "Also cover the refresh path when the provider returns 503." },
  { kind: "Status", status: "Running" },
  ...toolCall("r1", "Grep", { pattern: "refreshToken\\(", path: "src", output_mode: "files_with_matches" }, "src/auth/tokenRefresh.ts\nsrc/http/client.ts\nsrc/auth/session.ts", { toolResultData: JSON.stringify({ mode: "files_with_matches", numFiles: 3 }) }),
  ...toolCall("r2", "Bash", { command: "pnpm vitest run src/auth --reporter=dot" }, null)
]);

export const earlierRun = session({
  ...oauthSession,
  id: "agent-oauth-first",
  title: "Reproduce the refresh timeout",
  status: "Stopped",
  isLive: false,
  createdAt: ago(5 * hour),
  updatedAt: ago(4 * hour)
});

export const earlierEvents = chat(earlierRun.id, [
  { kind: "Prompt", text: "Reproduce the token refresh timeout against the sandbox provider." },
  ...toolCall("e1", "Bash", { command: "pnpm tsx scripts/refresh-loop.ts --provider sandbox" }, "Exit code 1\nrefresh #14 timed out after 30000 ms", { isError: true }),
  { kind: "Text", text: "Reproduced it: refresh #14 times out after 30 s once the token is within the last minute." },
  { kind: "Usage", costUsd: 0.07, inputTokens: 6_100, outputTokens: 540, costSource: "Reported" }
]);

function attachment(overrides: Partial<ComposerAttachment>): ComposerAttachment {
  return {
    localId: "local-1",
    name: "login-error.png",
    mediaType: "image/png",
    sizeBytes: 182_400,
    kind: "Image",
    previewUrl: screenshotUrl,
    status: "ready",
    error: null,
    uploadedId: "upload-1",
    ...overrides
  };
}

export const composerAttachments: ComposerAttachment[] = [
  attachment({}),
  attachment({ localId: "local-2", name: "provider-trace.har", mediaType: "application/json", kind: "File", previewUrl: null, sizeBytes: 1_240_000, uploadedId: "upload-2" }),
  attachment({ localId: "local-3", name: "refresh-log.txt", mediaType: "text/plain", kind: "File", previewUrl: null, sizeBytes: 8_200, status: "uploading", uploadedId: null }),
  attachment({ localId: "local-4", name: "session.mov", mediaType: "video/quicktime", kind: "File", previewUrl: null, sizeBytes: 0, status: "rejected", error: "session.mov is empty.", uploadedId: null })
];

export function staticAttachments(items: ComposerAttachment[] = []): AttachmentsController {
  return {
    items,
    readyIds: items.filter((item) => item.status === "ready" && item.uploadedId).map((item) => item.uploadedId!),
    uploading: items.some((item) => item.status === "uploading"),
    add: () => undefined,
    remove: () => undefined,
    sent: () => undefined
  };
}

export interface AgentScenario {
  sessions?: AgentSession[];
  events?: Record<string, AgentEvent[]>;
  agents?: AgentCatalogEntry[];
}

function buildClient(scenario: AgentScenario): ApiClient {
  const methods: Record<string, (...args: never[]) => Promise<unknown>> = {
    getAgent: async (id: string) => scenario.sessions?.find((candidate) => candidate.id === id),
    getAgentEventTail: async (id: string) => scenario.events?.[id] ?? [],
    getAgentEvents: async () => [],
    getAgentAttachment: async () => new Blob([screenshotSvg], { type: "image/svg+xml" }),
    getAgentMedia: async () => ({ items: [], total: 0 }),
    getUsageLimits: async () => ({ agents: [] })
  };
  return new Proxy({} as ApiClient, { get: (_, name: string) => methods[name] ?? (async () => []) });
}

function seed(scenario: AgentScenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: scenario.agents ?? [catalogAgent(), codexAgent()] }) });
  agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  usageLimitsStore.set({
    ...initialUsageLimitsState,
    loaded: true,
    agents: [
      limitsSnapshot({ fetchedAt: ago(2 * minute), refreshedAt: ago(2 * minute), windows: [limitWindow({ usedPercent: 36, resetsAt: inFuture(2 * hour) }), limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: inFuture(71 * hour), windowMinutes: 10080 })] }),
      limitsSnapshot({ agentId: "codex", fetchedAt: ago(2 * minute), refreshedAt: ago(2 * minute), windows: [limitWindow({ id: "codex-session", usedPercent: 82, resetsAt: inFuture(95 * minute) })] })
    ]
  });
  agentsStore.set(Object.fromEntries((scenario.sessions ?? []).map((entry) => [entry.id, entry])));
  agentEventsStore.set(scenario.events ?? {});
  agentHistoryStore.set(Object.fromEntries(Object.keys(scenario.events ?? {}).map((id) => [id, { hasOlder: false }])));
}

function reset() {
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  agentModelsStore.set({ agents: null, loading: false, refreshing: false });
  usageLimitsStore.set(initialUsageLimitsState);
  agentsStore.set({});
  agentEventsStore.set({});
  agentHistoryStore.set({});
}

export function SeededAgent({ scenario = {}, children }: { scenario?: AgentScenario; children: ReactNode }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return <>{children}</>;
}
