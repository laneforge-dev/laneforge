import type { AgentEvent, AgentSession } from "../../src/api/types/agents";
import type { Lane, LaneFile, RadarSnapshot } from "../../src/api/types/radar";
import type { Repository } from "../../src/api/types/repositories";
import { agentCatalog, settings } from "../../src/test/fixtures";
import { hashSeed, seededRandom, type Random } from "./random";

export const benchSeed = 123;
export const bigSessionId = "s-big";
export const markdownSessionId = "s-md";
export const largeDiffPath = "src/large/generated.ts";
export const repositoryCount = 5;
export const lanesPerRepository = 6;
export const runningSessionCount = 10;
export const bigSessionEvents = 10_000;
export const runningSessionEvents = 300;
export const olderSessionCount = 50;
export const olderSessionEvents = 2_000;
export const longMarkdownBytes = 200_000;
export const largeDiffLines = 10_000;

const baseTime = Date.parse("2026-12-01T08:00:00Z");

export interface SessionPlan {
  session: AgentSession;
  eventCount: number;
}

export interface World {
  repositories: Repository[];
  radar: Map<string, RadarSnapshot>;
  lanes: Lane[];
  sessions: SessionPlan[];
  events(sessionId: string): AgentEvent[];
  appendEvents(sessionId: string, events: AgentEvent[]): void;
  laneFile(repositoryId: string, laneId: string, path: string): LaneFile;
  settings: ReturnType<typeof settings>;
  catalog: ReturnType<typeof agentCatalog>;
  usageLimits: unknown;
}

export function repositoryId(index: number): string {
  return `repo-${index + 1}`;
}

export function laneId(repositoryIndex: number, laneIndex: number): string {
  return `lane-${repositoryIndex + 1}-${laneIndex + 1}`;
}

function iso(offsetSeconds: number): string {
  return new Date(baseTime + offsetSeconds * 1000).toISOString();
}

function blankEvent(sessionId: string, sequence: number, createdAt: string): AgentEvent {
  return {
    sessionId,
    sequence,
    kind: "Text",
    createdAt,
    text: null,
    toolName: null,
    toolUseId: null,
    toolInput: null,
    filePath: null,
    status: null,
    externalSessionId: null,
    costUsd: null,
    totalCostUsd: null,
    inputTokens: null,
    outputTokens: null,
    isError: false,
    usage: null,
    costSource: null,
    toolResultData: null
  };
}

const words = [
  "lane", "radar", "session", "worktree", "agent", "commit", "branch", "timeline", "render", "store", "event", "diff",
  "module", "handler", "parser", "budget", "cache", "query", "token", "stream", "layout", "button", "dialog", "screen"
];

function sentence(random: Random, length: number): string {
  const parts = Array.from({ length }, () => random.pick(words));
  const text = parts.join(" ");
  return `${text.charAt(0).toUpperCase()}${text.slice(1)}.`;
}

function codeLines(random: Random, count: number, offset: number): string[] {
  return Array.from({ length: count }, (_, index) => {
    const name = `${random.pick(words)}${offset + index}`;
    return index % 3 === 0
      ? `export function ${name}(value: number): number {`
      : index % 3 === 1
        ? `  return value * ${random.int(97) + 2} + ${JSON.stringify(random.pick(words))}.length;`
        : "}";
  });
}

function mediumMarkdown(random: Random, turn: number): string {
  return [
    `I looked at the ${random.pick(words)} ${random.pick(words)} for step ${turn}.`,
    "",
    sentence(random, 18),
    "",
    `- ${sentence(random, 6)}`,
    `- ${sentence(random, 7)} Uses \`${random.pick(words)}Store\`.`,
    `- ${sentence(random, 5)}`,
    "",
    "```ts",
    ...codeLines(random, 8, turn),
    "```"
  ].join("\n");
}

export function longMarkdown(random: Random, bytes: number): string {
  const sections: string[] = [];
  let size = 0;
  let index = 0;
  while (size < bytes) {
    const section = [
      `## Section ${index + 1}: ${sentence(random, 3)}`,
      "",
      sentence(random, 40),
      "",
      sentence(random, 32),
      "",
      `1. ${sentence(random, 8)}`,
      `2. ${sentence(random, 9)}`,
      `3. ${sentence(random, 7)}`,
      "",
      "| Name | Value | Note |",
      "|---|---:|---|",
      ...Array.from({ length: 5 }, () => `| ${random.pick(words)} | ${random.int(10_000)} | ${sentence(random, 4)} |`),
      "",
      "```ts",
      ...codeLines(random, 12, index * 12),
      "```",
      ""
    ].join("\n");
    sections.push(section);
    size += section.length;
    index++;
  }
  return sections.join("\n");
}

function turnEvents(sessionId: string, random: Random, firstSequence: number, turn: number, count: number): AgentEvent[] {
  const events: AgentEvent[] = [];
  const at = (offset: number) => iso(turn * 60 + offset);
  const push = (overrides: Partial<AgentEvent>) => {
    if (events.length < count) {
      const sequence = firstSequence + events.length;
      events.push({ ...blankEvent(sessionId, sequence, at(events.length)), ...overrides });
    }
  };
  const file = `src/${random.pick(words)}/${random.pick(words)}${turn % 40}.ts`;
  const editId = `${sessionId}-edit-${turn}`;
  const bashId = `${sessionId}-bash-${turn}`;
  const oldLines = codeLines(random, 6, turn);
  const newLines = [...oldLines.slice(0, 3), `  const checked = ${random.pick(words)}(value);`, ...oldLines.slice(3)];
  push({ kind: "Prompt", text: `Step ${turn}: ${sentence(random, 12)}` });
  push({ kind: "Thinking", text: sentence(random, 24) });
  push({ kind: "Text", text: mediumMarkdown(random, turn) });
  push({
    kind: "ToolUse",
    toolName: "Edit",
    toolUseId: editId,
    toolInput: JSON.stringify({ file_path: `/code/${file}`, old_string: oldLines.join("\n"), new_string: newLines.join("\n") })
  });
  push({ kind: "ToolResult", toolUseId: editId, text: `The file /code/${file} has been updated.` });
  push({ kind: "ToolUse", toolName: "Bash", toolUseId: bashId, toolInput: JSON.stringify({ command: "pnpm test", description: "Run the tests" }) });
  push({
    kind: "ToolResult",
    toolUseId: bashId,
    text: Array.from({ length: 20 }, (_, index) => ` ✓ src/${random.pick(words)}.test.ts (${index + 3} tests) ${random.int(400)}ms`).join("\n")
  });
  push({ kind: "FileChange", filePath: `/code/${file}` });
  push({ kind: "Text", text: `Done. ${sentence(random, 14)}` });
  push({
    kind: "Usage",
    costUsd: 0.01 + random.int(100) / 1000,
    costSource: "Reported",
    inputTokens: 2_000 + random.int(8_000),
    outputTokens: 200 + random.int(2_000),
    usage: {
      model: "claude-opus-5-5",
      inputTokens: 2_000,
      cachedInputTokens: 1_000,
      cacheWriteTokens: 0,
      outputTokens: 500,
      reasoningTokens: 0,
      contextTokens: 40_000 + turn * 10,
      contextWindow: 200_000,
      occurredAt: null
    }
  });
  return events;
}

export function generateEvents(sessionId: string, count: number, seed = benchSeed): AgentEvent[] {
  const random = seededRandom(hashSeed(sessionId, seed));
  const events: AgentEvent[] = [];
  let turn = 0;
  while (events.length < count) {
    events.push(...turnEvents(sessionId, random, events.length + 1, turn, count - events.length));
    turn++;
  }
  return events;
}

export function liveTextEvent(sessionId: string, sequence: number, marker: string): AgentEvent {
  return {
    ...blankEvent(sessionId, sequence, new Date().toISOString()),
    kind: "Text",
    text: `${marker} streamed output with \`code\` and a [link](https://example.com).`
  };
}

function largeFile(random: Random, lines: number): { original: string; modified: string } {
  const original = codeLines(random, lines, 0);
  const modified: string[] = [];
  original.forEach((line, index) => {
    if (index % 40 === 7) {
      modified.push(line.replace("return", "return Math.round"));
    } else if (index % 97 === 13) {
      modified.push(line, `  ${random.pick(words)}Count++;`);
    } else if (index % 151 !== 29) {
      modified.push(line);
    }
  });
  return { original: original.join("\n"), modified: modified.join("\n") };
}

function session(id: string, overrides: Partial<AgentSession>): AgentSession {
  return {
    id,
    kind: "Managed",
    agentId: "claude-code",
    repositoryId: "repo-1",
    laneId: "lane-1-1",
    externalSessionId: `external-${id}`,
    cwd: "/code/repo-1",
    mode: "acceptEdits",
    status: "Idle",
    title: `Session ${id}`,
    totalCostUsd: 1.25,
    costEstimated: false,
    isLive: true,
    createdAt: iso(0),
    updatedAt: iso(60),
    isConnected: false,
    queuedMessages: [],
    revision: 1,
    ...overrides
  };
}

export function createWorld(seed = benchSeed): World {
  const random = seededRandom(seed);
  const repositories: Repository[] = Array.from({ length: repositoryCount }, (_, index) => ({
    id: repositoryId(index),
    name: `project-${index + 1}`,
    path: `/code/project-${index + 1}`,
    baseBranch: "main",
    mainLaneId: `main-${index + 1}`,
    registeredAt: iso(0)
  }));

  const lanes: Lane[] = [];
  const radar = new Map<string, RadarSnapshot>();
  repositories.forEach((repository, repositoryIndex) => {
    const repositoryLanes: Lane[] = [
      {
        id: repository.mainLaneId,
        repositoryId: repository.id,
        name: "main",
        kind: "Main",
        branch: "main",
        worktreePath: repository.path,
        baseBranch: "main",
        headCommit: "b".repeat(40),
        aheadBy: 0,
        behindBy: 0,
        hasUncommittedChanges: false,
        changedFiles: [],
        error: null,
        createdAt: iso(0),
        archivedAt: null,
        mergedAt: null,
        deletionPending: false
      }
    ];
    for (let laneIndex = 0; laneIndex < lanesPerRepository; laneIndex++) {
      const name = `${random.pick(words)}-${laneIndex + 1}`;
      repositoryLanes.push({
        id: laneId(repositoryIndex, laneIndex),
        repositoryId: repository.id,
        name,
        kind: "Branch",
        branch: `lf/${name}`,
        worktreePath: `${repository.path}/.laneforge/${name}`,
        baseBranch: "main",
        headCommit: "a".repeat(40),
        aheadBy: 1 + random.int(5),
        behindBy: random.int(3),
        hasUncommittedChanges: true,
        changedFiles: [
          { path: largeDiffPath, changeKind: "Modified", committed: true, uncommitted: false, additions: 320, deletions: 140 },
          ...Array.from({ length: 8 }, (_, index) => ({
            path: `src/${random.pick(words)}/${random.pick(words)}${index}.ts`,
            changeKind: "Modified" as const,
            committed: index % 2 === 0,
            uncommitted: index % 2 === 1,
            additions: random.int(80),
            deletions: random.int(40)
          }))
        ],
        error: null,
        createdAt: iso(0),
        archivedAt: null,
        mergedAt: null,
        deletionPending: false
      });
    }
    lanes.push(...repositoryLanes);
    radar.set(repository.id, {
      repositoryId: repository.id,
      baseBranch: "main",
      baseCommit: "b".repeat(40),
      analyzedAt: iso(30),
      lanes: repositoryLanes,
      overlaps: [],
      error: null
    });
  });

  const branchLanes = lanes.filter((lane) => lane.kind === "Branch");
  const sessions: SessionPlan[] = [];
  for (let index = 0; index < runningSessionCount; index++) {
    const lane = branchLanes[index];
    const id = index === 0 ? bigSessionId : `s-run-${index + 1}`;
    sessions.push({
      session: session(id, {
        repositoryId: lane.repositoryId,
        laneId: lane.id,
        cwd: lane.worktreePath ?? "",
        status: "Running",
        isConnected: true,
        title: index === 0 ? "Long running refactor" : `Running task ${index + 1}`,
        updatedAt: iso(100_000 + index)
      }),
      eventCount: index === 0 ? bigSessionEvents : runningSessionEvents
    });
  }

  const markdownLane = branchLanes[runningSessionCount];
  sessions.push({
    session: session(markdownSessionId, {
      repositoryId: markdownLane.repositoryId,
      laneId: markdownLane.id,
      cwd: markdownLane.worktreePath ?? "",
      title: "Long design write-up",
      updatedAt: iso(90_000)
    }),
    eventCount: 21
  });

  const olderLanes = branchLanes.slice(runningSessionCount + 1);
  for (let index = 0; index < olderSessionCount; index++) {
    const lane = olderLanes[index % olderLanes.length];
    sessions.push({
      session: session(`s-old-${index + 1}`, {
        repositoryId: lane.repositoryId,
        laneId: lane.id,
        cwd: lane.worktreePath ?? "",
        title: `Older session ${index + 1}`,
        updatedAt: iso(50_000 + index)
      }),
      eventCount: olderSessionEvents
    });
  }

  const eventCache = new Map<string, AgentEvent[]>();
  const events = (sessionId: string): AgentEvent[] => {
    const cached = eventCache.get(sessionId);
    if (cached) {
      return cached;
    }
    const plan = sessions.find((entry) => entry.session.id === sessionId);
    if (!plan) {
      return [];
    }
    const generated = generateEvents(sessionId, plan.eventCount - (sessionId === markdownSessionId ? 1 : 0), seed);
    if (sessionId === markdownSessionId) {
      generated.push({
        ...blankEvent(sessionId, generated.length + 1, iso(90_000)),
        kind: "Text",
        text: longMarkdown(seededRandom(hashSeed("markdown", seed)), longMarkdownBytes)
      });
    }
    eventCache.set(sessionId, generated);
    return generated;
  };

  const diff = largeFile(seededRandom(hashSeed("diff", seed)), largeDiffLines);

  return {
    repositories,
    radar,
    lanes,
    sessions,
    events,
    appendEvents: (sessionId, added) => {
      events(sessionId).push(...added);
    },
    laneFile: (repository, lane, path) => ({
      repositoryId: repository,
      laneId: lane,
      path,
      mergeBaseCommit: "b".repeat(40),
      original: path === largeDiffPath ? diff.original : `export const name = ${JSON.stringify(path)};\n`,
      modified: path === largeDiffPath ? diff.modified : `export const name = ${JSON.stringify(path)};\nexport const changed = true;\n`,
      isBinary: false,
      isTooLarge: false
    }),
    settings: settings({ discoverSessions: false }),
    catalog: agentCatalog(),
    usageLimits: {
      agents: [
        {
          agentId: "claude-code",
          state: "Available",
          plan: null,
          windows: [
            { id: "session", kind: "Session", scope: null, label: "5-hour window", usedPercent: 36, resetsAt: "2099-01-01T12:00:00Z", windowMinutes: 300 }
          ],
          credits: null,
          limitReached: false,
          fetchedAt: iso(0),
          refreshedAt: iso(0),
          message: null
        }
      ]
    }
  };
}
