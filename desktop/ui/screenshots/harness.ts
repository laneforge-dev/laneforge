import { test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";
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
  if (params.has("before")) {
    const before = Number(params.get("before"));
    const older = before === 0 ? all : all.filter((event) => event.sequence < before);
    return older.slice(-limit);
  }

  if (!params.has("after")) {
    return all.slice(-limit);
  }

  const after = Number(params.get("after"));
  return all.filter((event) => event.sequence > after).slice(0, limit);
}

function sessionsFor(params: URLSearchParams) {
  const laneId = params.get("laneId");
  return { sessions: laneId ? demo.agents.filter((agent) => agent.laneId === laneId) : demo.agents, next: null };
}

function pendingFor(params: URLSearchParams) {
  if (params.get("state") === "resolved") {
    return [];
  }

  const laneId = params.get("laneId");
  return laneId ? demo.pendingInputs.filter((input) => input.laneId === laneId) : demo.pendingInputs;
}

function gitStatus(lane: (typeof demo.lanes)[number]) {
  return {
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
  };
}

export async function mockHost(page: Page) {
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
    if (path === "/api/agents") return json(route, sessionsFor(url.searchParams));
    if (path === "/api/pending-inputs") return json(route, pendingFor(url.searchParams));
    if (path === "/api/usage-limits") return json(route, demo.usageLimits);
    if (path === "/api/settings") return json(route, settings({ discoverSessions: false }));
    if (path === "/api/settings/editors") return json(route, { editors: [] });
    if (path === "/api/agent-catalog") return json(route, agentCatalog());
    if (path === "/api/agent-catalog/models") return json(route, demo.agentModels);
    if (path === "/api/costs/lanes") return json(route, demo.laneTokens);
    if (path === "/api/tasks") {
      const repositoryId = url.searchParams.get("repositoryId");
      return json(route, repositoryId ? demo.tasks.filter((task) => task.repositoryId === repositoryId) : demo.tasks);
    }
    if (path === "/api/tasks/archived" || path === "/api/tasks/trash") return json(route, { items: [], nextCursor: null });
    if (path === "/api/tasks/issue-repositories") return json(route, demo.repositories.map((repository) => repository.id));

    const agentMatch = /^\/api\/agents\/([^/]+)(\/.*)?$/.exec(path);
    if (agentMatch) {
      const [, id, rest = ""] = agentMatch;
      const agent = demo.agents.find((entry) => entry.id === id);
      if (rest === "") return agent ? json(route, agent) : json(route, { title: "Not found" }, 404);
      if (rest === "/events") return json(route, eventsPage(id, url.searchParams));
      if (rest === "/media") return json(route, { items: [], nextCursor: null, total: 0 });
    }

    const repositoryMatch = /^\/api\/repos\/([^/]+)\/([a-z-]+)$/.exec(path);
    if (repositoryMatch) {
      const [, repositoryId, resource] = repositoryMatch;
      if (resource === "radar") return json(route, demo.radarFor(repositoryId));
      if (resource === "branches") return json(route, { repositoryId, baseBranch: "main", branches: [] });
      if (resource === "labels") return json(route, demo.repositoryLabels[repositoryId] ?? []);
      if (resource === "task-prefixes") {
        const repository = demo.repositories.find((entry) => entry.id === repositoryId)!;
        const numbers = demo.tasks.filter((task) => task.repositoryId === repositoryId).map((task) => task.number);
        return json(route, [{ prefix: repository.taskPrefix, isDefault: true, taskCount: numbers.length, firstNumber: Math.min(...numbers), lastNumber: Math.max(...numbers) }]);
      }
    }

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
        return json(route, { repositoryId, laneId, path: file, mergeBaseCommit: demo.baseCommit, original: content.original, modified: content.modified, isBinary: false, isTooLarge: false });
      }
      if (rest === "/history") {
        return json(route, {
          repositoryId,
          laneId,
          ...demo.history,
          uncommitted: lane.changedFiles.filter((file) => file.uncommitted).map((file) => ({ path: file.path, changeKind: file.changeKind }))
        });
      }
      if (rest === "/git") return json(route, gitStatus(lane));
      if (rest === "/pull-request") return json(route, { gitHub: "Available", message: null, pullRequest: null });
    }

    unhandled.add(`${method} ${path}`);
    return json(route, { title: `Unhandled screenshot route: ${method} ${path}` }, 404);
  });
}

export type Scheme = "dark" | "light";

export const schemes: Scheme[] = ["dark", "light"];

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
