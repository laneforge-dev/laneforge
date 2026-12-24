import { appendFileSync, mkdirSync, writeFileSync } from "node:fs";
import path from "node:path";
import { expect } from "@playwright/test";
import type { ApiClient } from "../../src/api/apiClient";
import type { AgentSession, AgentSessionStatus } from "../../src/api/types/agents";
import type { Lane } from "../../src/api/types/radar";
import type { Repository } from "../../src/api/types/repositories";
import type { CreateTaskRequest, TaskContract, TaskLabel } from "../../src/api/types/tasks";
import { git } from "./git";
import type { Sandbox } from "./sandbox";
import { scenario, type AgentId } from "./scenarios";

export const gitHubOwner = "laneforge-e2e";

export interface RepoOptions {
  name?: string;
  files?: Record<string, string>;
  commits?: { message: string; files: Record<string, string> }[];
  prefix?: string;
  labels?: { name: string; color: string }[];
  remote?: boolean;
}

export interface GitRepo {
  name: string;
  path: string;
  remote: string | null;
  gitHubUrl: string | null;
}

export interface TerminalMessage {
  role: "user" | "assistant";
  text: string;
  finished?: boolean;
}

export interface SeededRepo {
  repository: Repository;
  id: string;
  name: string;
  path: string;
  remote: string | null;
  gitHubUrl: string | null;
  labels: TaskLabel[];
  git(...args: string[]): string;
  write(relativePath: string, content: string): void;
  commit(message: string, files: Record<string, string>): string;
}

export interface SeededLane {
  repo: SeededRepo;
  lane: Lane;
  id: string;
  name: string;
  branch: string;
  worktree: string;
  git(...args: string[]): string;
  write(relativePath: string, content: string): void;
  commit(message: string, files: Record<string, string>): string;
}

export interface LaneOptions {
  name?: string;
  branch?: string;
  baseBranch?: string;
}

export interface AgentSessionOptions {
  agent?: AgentId;
  prompt?: string;
  waitFor?: AgentSessionStatus | AgentSessionStatus[] | null;
}

export interface SeededSession {
  lane: SeededLane;
  session: AgentSession;
  id: string;
}

const defaultFiles: Record<string, string> = {
  "README.md": "# Demo app\n\nA small app used by the Laneforge E2E suite.\n",
  "package.json": JSON.stringify({ name: "demo-app", private: true, scripts: { test: "vitest run", lint: "eslint ." } }, null, 2) + "\n",
  "src/app.ts": "export function greet(name: string): string {\n  return `Hello ${name}`;\n}\n"
};

function writeFiles(root: string, files: Record<string, string>): void {
  for (const [relativePath, content] of Object.entries(files)) {
    const fullPath = path.join(root, relativePath);
    mkdirSync(path.dirname(fullPath), { recursive: true });
    writeFileSync(fullPath, content);
  }
}

function claudeLine(cwd: string, sessionId: string, message: TerminalMessage, index: number): string {
  const base = { cwd, sessionId, isSidechain: false, timestamp: new Date().toISOString(), uuid: `${message.role[0]}${index}-${Date.now()}` };
  if (message.role === "user") {
    return JSON.stringify({ ...base, type: "user", message: { role: "user", content: message.text } });
  }
  return JSON.stringify({
    ...base,
    type: "assistant",
    message: {
      role: "assistant",
      model: "claude-sonnet-4-5",
      content: [{ type: "text", text: message.text }],
      ...(message.finished ? { stop_reason: "end_turn" } : {})
    }
  });
}

function commitIn(root: string, message: string, files: Record<string, string>): string {
  writeFiles(root, files);
  git(root, "add", "--all");
  git(root, "commit", "--quiet", "--allow-empty", "--message", message);
  return git(root, "rev-parse", "HEAD");
}

export class Seeder {
  private counter = 0;

  constructor(
    private readonly api: ApiClient,
    private readonly sandbox: Sandbox
  ) {}

  gitRepo(options: Omit<RepoOptions, "prefix" | "labels"> & { parent?: string; empty?: boolean } = {}): GitRepo {
    const name = options.name ?? this.unique("demo-app");
    const root = path.join(options.parent ?? this.sandbox.repositories, name);
    mkdirSync(root, { recursive: true });
    git(root, "init", "--quiet", "--initial-branch", "main");
    if (options.empty) {
      return { name, path: root, remote: null, gitHubUrl: null };
    }

    commitIn(root, "Initial commit", options.files ?? defaultFiles);
    for (const step of options.commits ?? []) {
      commitIn(root, step.message, step.files);
    }

    let remote: string | null = null;
    let gitHubUrl: string | null = null;
    if (options.remote ?? true) {
      remote = path.join(this.sandbox.remotes, `${name}.git`);
      gitHubUrl = `https://github.com/${gitHubOwner}/${name}.git`;
      mkdirSync(path.dirname(remote), { recursive: true });
      git(path.dirname(remote), "init", "--quiet", "--bare", "--initial-branch", "main", remote);
      git(root, "remote", "add", "origin", gitHubUrl);
      git(root, "config", `url.${remote}.insteadOf`, gitHubUrl);
      git(root, "push", "--quiet", "--set-upstream", "origin", "main");
    }
    return { name, path: root, remote, gitHubUrl };
  }

  async repo(options: RepoOptions = {}): Promise<SeededRepo> {
    const { name, path: root, remote, gitHubUrl } = this.gitRepo(options);
    let repository = await this.api.registerRepository({ path: root });
    if (options.prefix) {
      repository = await this.api.addTaskPrefix(repository.id, options.prefix);
    }

    const labels: TaskLabel[] = [];
    for (const label of options.labels ?? []) {
      labels.push(await this.api.createRepositoryLabel(repository.id, label));
    }

    return {
      repository,
      id: repository.id,
      name,
      path: root,
      remote,
      gitHubUrl,
      labels,
      git: (...args) => git(root, ...args),
      write: (relativePath, content) => writeFiles(root, { [relativePath]: content }),
      commit: (message, files) => commitIn(root, message, files)
    };
  }

  async repos(count: number, options: Omit<RepoOptions, "name"> & { names?: string[] } = {}): Promise<SeededRepo[]> {
    const seeded: SeededRepo[] = [];
    for (let index = 0; index < count; index++) {
      seeded.push(await this.repo({ ...options, name: options.names?.[index] ?? this.unique(`repo-${index + 1}`) }));
    }
    return seeded;
  }

  async task(repo: SeededRepo, request: Partial<Omit<CreateTaskRequest, "repositoryId">> = {}): Promise<TaskContract> {
    return this.api.createTask({ repositoryId: repo.id, title: request.title ?? this.unique("Task"), ...request });
  }

  async lane(repo: SeededRepo, options: LaneOptions = {}): Promise<SeededLane> {
    const lane = await this.api.createLane(repo.id, {
      name: options.name ?? this.unique("lane"),
      baseBranch: options.baseBranch ?? null,
      ...(options.branch && { branch: options.branch })
    });
    if (!lane.worktreePath || !lane.branch) {
      throw new Error(`Lane ${lane.name} has no worktree.`);
    }

    const worktree = lane.worktreePath;
    return {
      repo,
      lane,
      id: lane.id,
      name: lane.name,
      branch: lane.branch,
      worktree,
      git: (...args) => git(worktree, ...args),
      write: (relativePath, content) => writeFiles(worktree, { [relativePath]: content }),
      commit: (message, files) => commitIn(worktree, message, files)
    };
  }

  async laneWithChanges(
    repo: SeededRepo,
    options: LaneOptions & { committed?: Record<string, string>; uncommitted?: Record<string, string>; message?: string } = {}
  ): Promise<SeededLane> {
    const lane = await this.lane(repo, options);
    const committed = options.committed ?? (options.uncommitted ? {} : { "CHANGELOG.md": "# Changelog\n\n- A lane change\n" });
    if (Object.keys(committed).length > 0) {
      lane.commit(options.message ?? "Change in the lane", committed);
    }
    if (options.uncommitted) {
      writeFiles(lane.worktree, options.uncommitted);
    }
    await this.radarShows(lane, { uncommitted: Boolean(options.uncommitted) });
    return lane;
  }

  async behindLane(repo: SeededRepo, options: LaneOptions = {}): Promise<SeededLane> {
    const lane = await this.lane(repo, options);
    repo.commit("Move main ahead", { "MAIN.md": "main moved on\n" });
    return lane;
  }

  async conflictingLane(repo: SeededRepo, options: LaneOptions & { file?: string } = {}): Promise<SeededLane> {
    const file = options.file ?? "README.md";
    const lane = await this.lane(repo, options);
    lane.commit("Lane edits the readme", { [file]: "# Lane version\n" });
    repo.commit("Main edits the readme", { [file]: "# Main version\n" });
    await this.radarShows(lane);
    return lane;
  }

  async mergeInProgressLane(repo: SeededRepo, options: LaneOptions & { file?: string } = {}): Promise<SeededLane> {
    const lane = await this.conflictingLane(repo, options);
    try {
      lane.git("merge", "--no-edit", repo.repository.baseBranch);
    } catch {
      return lane;
    }
    throw new Error("Expected the merge to stop on a conflict.");
  }

  async overlappingLanes(repo: SeededRepo, options: { file?: string; names?: [string, string] } = {}): Promise<[SeededLane, SeededLane]> {
    const file = options.file ?? "README.md";
    const [firstName, secondName] = options.names ?? [this.unique("first"), this.unique("second")];
    const first = await this.lane(repo, { name: firstName });
    const second = await this.lane(repo, { name: secondName });
    first.commit("First lane edits the shared file", { [file]: "# First lane\n" });
    second.commit("Second lane edits the shared file", { [file]: "# Second lane\n" });
    return [first, second];
  }

  async radarShows(lane: SeededLane, { uncommitted = false }: { uncommitted?: boolean } = {}): Promise<void> {
    const head = lane.git("rev-parse", "HEAD").trim();
    await expect
      .poll(
        async () => {
          const current = (await this.api.getRadar(lane.repo.id)).lanes.find((candidate) => candidate.id === lane.id);
          return current?.headCommit === head && current.hasUncommittedChanges === uncommitted;
        },
        { message: `radar shows lane ${lane.name} at ${head}`, timeout: 15_000 }
      )
      .toBe(true);
  }

  async agentSession(lane: SeededLane, options: AgentSessionOptions = {}): Promise<SeededSession> {
    const session = await this.api.startAgent({
      laneId: lane.id,
      agentId: options.agent ?? "claude-code",
      prompt: options.prompt ?? scenario.answer("Say hello")
    });
    const waitFor = options.waitFor === undefined ? "Idle" : options.waitFor;
    if (waitFor) {
      const statuses = Array.isArray(waitFor) ? waitFor : [waitFor];
      await expect
        .poll(async () => statuses.includes((await this.api.getAgent(session.id)).status), {
          message: `session ${session.id} reaches ${statuses.join(" or ")}`,
          timeout: 30_000
        })
        .toBe(true);
    }
    return { lane, session: await this.api.getAgent(session.id), id: session.id };
  }

  claudeTranscript(cwd: string, sessionId: string, messages: TerminalMessage[]): string {
    const folder = path.join(this.sandbox.claudeProjects, cwd.replace(/[\\/:]/g, "-"));
    mkdirSync(folder, { recursive: true });
    const file = path.join(folder, `${sessionId}.jsonl`);
    appendFileSync(file, messages.map((message, index) => claudeLine(cwd, sessionId, message, index)).join("\n") + "\n");
    return file;
  }

  codexRollout(cwd: string, threadId: string, messages: TerminalMessage[]): string {
    const now = new Date().toISOString();
    const [year, month, day] = now.slice(0, 10).split("-");
    const folder = path.join(this.sandbox.codexSessions, year, month, day);
    mkdirSync(folder, { recursive: true });
    const file = path.join(folder, `rollout-${now.slice(0, 19).replaceAll(":", "-")}-${threadId}.jsonl`);
    const lines = [
      JSON.stringify({ timestamp: now, type: "session_meta", payload: { id: threadId, cwd, cli_version: "0.171.0", git: { branch: "main" } } }),
      ...messages.map((message) =>
        JSON.stringify({
          timestamp: now,
          type: "response_item",
          payload: { type: "message", role: message.role, content: [{ type: message.role === "user" ? "input_text" : "output_text", text: message.text }] }
        })
      ),
      JSON.stringify({ timestamp: now, type: "event_msg", payload: { type: "task_complete", turn_id: "turn-1" } })
    ];
    writeFileSync(file, lines.join("\n") + "\n");
    return file;
  }

  async importTerminalSessions(keys: { agentId: AgentId; externalSessionId: string }[]): Promise<void> {
    await expect
      .poll(async () => {
        const scan = await this.api.scanSessions();
        return keys.every((key) => JSON.stringify(scan).includes(key.externalSessionId));
      }, { timeout: 30_000 })
      .toBe(true);
    await this.api.importSessions(keys);
  }

  unique(prefix: string): string {
    this.counter += 1;
    return `${prefix}-${this.counter}`;
  }
}
