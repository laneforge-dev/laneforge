// Shared by the screenshot specs: a mocked host with demo data, so captures come from the real UI.
import { test, type Page, type Route } from "@playwright/test";
import * as demo from "./demoData";

const apiBase = "http://127.0.0.1:4176";
const unhandled = new Set<string>();

async function json(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

function laneFromPath(pathname: string) {
  const match = /^\/api\/repos\/([^/]+)\/lanes\/([^/]+)(\/.*)?$/.exec(pathname);
  return match ? { repositoryId: match[1], laneId: decodeURIComponent(match[2]), rest: match[3] ?? "" } : null;
}

function eventsPage(id: string, params: URLSearchParams) {
  const all = demo.events[id] ?? [];
  const limit = Number(params.get("limit") ?? "200");
  const before = Number(params.get("before") ?? "-1");
  if (params.has("before")) {
    const older = before === 0 ? all : all.filter((event) => event.sequence < before);
    return older.slice(-limit);
  }

  const after = Number(params.get("after") ?? "0");
  return all.filter((event) => event.sequence > after).slice(0, limit);
}

export async function mockHost(page: Page) {
  // The event stream stays open so the UI treats the host as connected.
  await page.addInitScript(() => {
    const realFetch = window.fetch.bind(window);
    window.fetch = (input, init) => {
      if (!String(input instanceof Request ? input.url : input).endsWith("/api/events")) {
        return realFetch(input, init);
      }

      const body = new ReadableStream<Uint8Array>({
        start: (controller) => controller.enqueue(new TextEncoder().encode(": connected\n\n"))
      });
      return Promise.resolve(new Response(body, { status: 200, headers: { "Content-Type": "text/event-stream" } }));
    };
  });

  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();

    if (path === "/api/health") return json(route, { status: "ok", version: "0.1.0" });
    if (path === "/api/repos") return json(route, demo.repositories);
    if (path === "/api/agents") return json(route, demo.agents);
    if (path === "/api/pending-inputs") return json(route, url.searchParams.get("state") === "resolved" ? [] : demo.pendingInputs);
    if (path === "/api/usage-limits") return json(route, demo.usageLimits);
    if (path === "/api/plugins") return json(route, { plugins: [{ vendor: "ClaudeCode", status: "Installed" }, { vendor: "Codex", status: "Installed" }] });
    if (path === "/api/settings") return json(route, { defaultMode: "acceptEdits", claudePath: null, codexPath: null, preferredVendor: "ClaudeCode", discoverSessions: false });
    if (path === "/api/settings/tools") return json(route, { claudePath: "/usr/local/bin/claude", codexPath: "/usr/local/bin/codex", codexLogin: "LoggedIn" });
    if (path === "/api/settings/editors") return json(route, { editors: [] });
    if (path === "/api/costs") return json(route, demo.costSummary);
    if (path === "/api/costs/budgets") return json(route, demo.costSummary.budgets);

    const agentMatch = /^\/api\/agents\/([^/]+)(\/.*)?$/.exec(path);
    if (agentMatch) {
      const [, id, rest = ""] = agentMatch;
      const agent = demo.agents.find((entry) => entry.id === id);
      if (rest === "") return agent ? json(route, agent) : json(route, { title: "Not found" }, 404);
      if (rest === "/events") return json(route, eventsPage(id, url.searchParams));
      if (rest === "/media") {
        const items = demo.media.filter((item) => item.sessionId === id);
        return json(route, { items, nextCursor: null, total: items.length });
      }

      const content = /^\/media\/([^/]+)\/content$/.exec(rest);
      if (content && demo.mediaContent[content[1]]) {
        const file = demo.mediaContent[content[1]];
        return route.fulfill({ status: 200, contentType: file.type, body: file.body });
      }
    }

    const radar = /^\/api\/repos\/([^/]+)\/radar$/.exec(path);
    if (radar) return json(route, demo.radarFor(radar[1]));

    const branches = /^\/api\/repos\/([^/]+)\/branches$/.exec(path);
    if (branches) return json(route, { repositoryId: branches[1], baseBranch: "main", branches: [] });

    const lanePath = laneFromPath(path);
    const lane = lanePath && demo.lanes.find((entry) => entry.id === lanePath.laneId);
    if (lanePath && lane) {
      const { repositoryId, laneId, rest } = lanePath;
      if (rest === "/diff") {
        return json(route, { repositoryId, laneId, baseBranch: "main", mergeBaseCommit: demo.baseCommit, headCommit: lane.headCommit, changedFiles: lane.changedFiles });
      }
      if (rest === "/file") {
        const file = url.searchParams.get("path");
        const content = file === demo.diffFile.path ? demo.diffFile : { original: `// ${file}\n`, modified: `// ${file}\nexport {};\n` };
        return json(route, { repositoryId, laneId, path: file, mergeBaseCommit: demo.baseCommit, ...content, isBinary: false, isTooLarge: false });
      }
      if (rest === "/history") {
        return json(route, {
          repositoryId,
          laneId,
          ...demo.history,
          uncommitted: lane.changedFiles.filter((file) => file.uncommitted).map((file) => ({ path: file.path, changeKind: file.changeKind }))
        });
      }
      if (rest === "/git") {
        return json(route, {
          branch: lane.branch,
          baseBranch: "main",
          aheadOfBase: lane.aheadBy,
          behindBase: 0,
          upstream: `origin/${lane.branch}`,
          aheadOfUpstream: 1,
          behindUpstream: 0,
          hasRemote: true,
          uncommittedFiles: lane.changedFiles.filter((file) => file.uncommitted).map((file) => ({ path: file.path, changeKind: file.changeKind })),
          operation: "None",
          conflictedFiles: [],
          conflictMarkersRemain: false,
          agentRunning: false,
          localMergeBlocker: null,
          commitSubjects: demo.history.commits.map((commit) => commit.subject)
        });
      }
      if (rest === "/pull-request") return json(route, { gitHub: "Available", message: null, pullRequest: null });
    }

    unhandled.add(`${method} ${path}`);
    return json(route, { title: `Unhandled screenshot route: ${method} ${path}` }, 404);
  });
}

export type Scheme = "dark" | "light";

export const schemes: Scheme[] = ["dark", "light"];

// A macOS user agent makes the UI show ⌘ shortcuts.
export const macUserAgent = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

export async function open(page: Page, scheme: Scheme, hash: string) {
  await page.clock.setFixedTime(new Date(demo.now));
  await page.emulateMedia({ colorScheme: scheme, reducedMotion: "reduce" });
  await mockHost(page);
  await page.goto(`/${hash}`);
}

export function reportUnhandledRoutes() {
  test.afterAll(() => {
    if (unhandled.size > 0) {
      console.warn(`Unhandled host routes:\n${[...unhandled].join("\n")}`);
    }
  });
}
