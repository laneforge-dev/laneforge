import { createServer, type IncomingMessage, type Server, type ServerResponse } from "node:http";
import type { AgentEvent } from "../src/api/types/agents";
import { liveTextEvent, type World } from "./fixtures/world";

export const benchHostPort = 4184;
export const benchToken = "bench-token";

export interface HostRequest {
  method: string;
  path: string;
  bytes: number;
}

export interface MockHost {
  world: World;
  requests: HostRequest[];
  clients(): number;
  send(type: string, data: unknown): void;
  sendBatch(entries: { type: string; data: unknown }[]): void;
  pushText(sessionId: string, marker: string): AgentEvent;
  setDiffLatency(ms: number): void;
  close(): Promise<void>;
}

const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "Authorization, Content-Type, Last-Event-ID, Accept",
  "Access-Control-Allow-Methods": "GET, POST, PUT, DELETE, OPTIONS"
};

function later(ms: number, respond: () => void): void {
  if (ms > 0) setTimeout(respond, ms);
  else respond();
}

function eventPage(all: AgentEvent[], params: URLSearchParams): AgentEvent[] {
  const limit = Number(params.get("limit") ?? "200");
  if (params.has("before")) {
    const before = Number(params.get("before"));
    return all.filter((event) => event.sequence < before).slice(-limit);
  }
  if (params.has("after")) {
    const after = Number(params.get("after"));
    return all.filter((event) => event.sequence > after).slice(0, limit);
  }
  return all.slice(-limit);
}

export async function startMockHost(world: World, port = benchHostPort): Promise<MockHost> {
  const streams = new Set<ServerResponse>();
  const requests: HostRequest[] = [];
  let eventId = 0;
  let diffLatencyMs = 0;

  const json = (response: ServerResponse, request: IncomingMessage, path: string, body: unknown, status = 200) => {
    const text = JSON.stringify(body);
    requests.push({ method: request.method ?? "GET", path, bytes: Buffer.byteLength(text) });
    response.writeHead(status, { ...corsHeaders, "Content-Type": "application/json" });
    response.end(text);
  };

  const route = (request: IncomingMessage, response: ServerResponse) => {
    const url = new URL(request.url ?? "/", `http://127.0.0.1:${port}`);
    const path = url.pathname;
    const method = request.method ?? "GET";
    if (method === "OPTIONS") {
      response.writeHead(204, corsHeaders);
      response.end();
      return;
    }
    if (request.headers.authorization !== `Bearer ${benchToken}`) {
      json(response, request, path, { title: "Unauthorized" }, 401);
      return;
    }
    if (path === "/api/events") {
      requests.push({ method, path, bytes: 0 });
      response.writeHead(200, { ...corsHeaders, "Content-Type": "text/event-stream", "Cache-Control": "no-cache", Connection: "keep-alive" });
      response.write(`id: ${++eventId}\nevent: ready\ndata: ${JSON.stringify({ serverTime: new Date().toISOString(), resumed: false })}\n\n`);
      streams.add(response);
      request.on("close", () => streams.delete(response));
      return;
    }
    if (path === "/api/health") return json(response, request, path, { status: "ok", version: "bench" });
    if (path === "/api/repos") return json(response, request, path, world.repositories);
    if (path === "/api/agents") {
      return json(response, request, path, { sessions: world.sessions.map((plan) => plan.session), next: null });
    }
    if (path === "/api/pending-inputs") return json(response, request, path, []);
    if (path === "/api/settings") return json(response, request, path, world.settings);
    if (path === "/api/settings/editors") return json(response, request, path, { editors: [] });
    if (path === "/api/agent-catalog") return json(response, request, path, world.catalog);
    if (path === "/api/usage-limits" || path === "/api/usage-limits/refresh") return json(response, request, path, world.usageLimits);

    const agent = /^\/api\/agents\/([^/]+)(\/.*)?$/.exec(path);
    if (agent) {
      const [, id, rest = ""] = agent;
      const plan = world.sessions.find((entry) => entry.session.id === id);
      if (!plan) return json(response, request, path, { title: "Not found" }, 404);
      if (rest === "") return json(response, request, path, plan.session);
      if (rest === "/events") return json(response, request, path, eventPage(world.events(id), url.searchParams));
      if (rest === "/media") return json(response, request, path, { items: [], nextCursor: null, total: 0 });
      if (rest === "/read") return json(response, request, path, plan.session);
    }

    const radar = /^\/api\/repos\/([^/]+)\/radar$/.exec(path);
    if (radar) {
      const snapshot = world.radar.get(radar[1]);
      return snapshot ? json(response, request, path, snapshot) : json(response, request, path, { title: "Not found" }, 404);
    }
    const branches = /^\/api\/repos\/([^/]+)\/branches$/.exec(path);
    if (branches) return json(response, request, path, { repositoryId: branches[1], baseBranch: "main", branches: [] });

    const lanePath = /^\/api\/repos\/([^/]+)\/lanes\/([^/]+)(\/.*)?$/.exec(path);
    if (lanePath) {
      const [, repositoryId, encodedLane, rest = ""] = lanePath;
      const laneId = decodeURIComponent(encodedLane);
      const lane = world.lanes.find((entry) => entry.id === laneId);
      if (lane) {
        if (rest === "/diff") {
          const body = {
            repositoryId,
            laneId,
            baseBranch: "main",
            mergeBaseCommit: "b".repeat(40),
            headCommit: lane.headCommit,
            changedFiles: lane.changedFiles
          };
          return later(diffLatencyMs, () => json(response, request, path, body));
        }
        if (rest === "/file") {
          const body = world.laneFile(repositoryId, laneId, url.searchParams.get("path") ?? "");
          return later(diffLatencyMs, () => json(response, request, path, body));
        }
        if (rest === "/history") {
          return json(response, request, path, { repositoryId, laneId, commits: [], uncommitted: [], stashes: [] });
        }
        if (rest === "/git") {
          return json(response, request, path, {
            branch: lane.branch,
            baseBranch: "main",
            aheadOfBase: lane.aheadBy,
            behindBase: lane.behindBy,
            upstream: null,
            aheadOfUpstream: 0,
            behindUpstream: 0,
            hasRemote: false,
            uncommittedFiles: [],
            operation: "None",
            conflictedFiles: [],
            conflictMarkersRemain: false,
            agentRunning: false,
            localMergeBlocker: null,
            commitSubjects: []
          });
        }
        if (rest === "/pull-request") return json(response, request, path, { gitHub: "Unavailable", message: null, pullRequest: null });
      }
    }
    json(response, request, path, { title: `Unhandled bench route: ${method} ${path}` }, 404);
  };

  const server: Server = createServer(route);
  await new Promise<void>((resolve, reject) => {
    server.once("error", reject);
    server.listen(port, "127.0.0.1", () => resolve());
  });

  const frame = (type: string, data: unknown) => `id: ${++eventId}\nevent: ${type}\ndata: ${JSON.stringify(data)}\n\n`;
  const write = (text: string) => streams.forEach((stream) => stream.write(text));

  return {
    world,
    requests,
    clients: () => streams.size,
    send: (type, data) => write(frame(type, data)),
    sendBatch: (entries) => write(entries.map((entry) => frame(entry.type, entry.data)).join("")),
    pushText: (sessionId, marker) => {
      const events = world.events(sessionId);
      const event = liveTextEvent(sessionId, (events.at(-1)?.sequence ?? 0) + 1, marker);
      world.appendEvents(sessionId, [event]);
      const plan = world.sessions.find((entry) => entry.session.id === sessionId);
      write(frame("agent.event", { sessionId, laneId: plan?.session.laneId ?? "", event }));
      return event;
    },
    setDiffLatency: (ms) => {
      diffLatencyMs = ms;
    },
    close: () =>
      new Promise<void>((resolve) => {
        streams.forEach((stream) => stream.end());
        server.closeAllConnections();
        server.close(() => resolve());
      })
  };
}
