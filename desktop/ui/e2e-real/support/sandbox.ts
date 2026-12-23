import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, symlinkSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { fakeTool } from "./paths";

export function serverPath(value: string): string {
  return value.replace(/^\/private(?=\/(var|tmp|etc)\/)/, "");
}

export type AgentInstall = "fake" | "missing";

export class Sandbox {
  readonly root: string;
  readonly home: string;
  readonly repositories: string;
  readonly remotes: string;
  readonly ghLog: string;
  readonly agentArgsLog: string;
  readonly dataDir: string;
  readonly databasePath: string;
  readonly worktreeRoot: string;
  readonly settingsSeed: string;
  readonly claudeProjects: string;
  readonly codexSessions: string;
  readonly toolsBin: string;

  private constructor(root: string) {
    this.root = root;
    this.home = path.join(root, "home");
    this.repositories = path.join(root, "repos");
    this.remotes = path.join(root, "remote", "github.com", "laneforge-e2e");
    this.ghLog = path.join(root, "gh.log");
    this.agentArgsLog = path.join(root, "agent-args.log");
    this.dataDir = path.join(this.home, ".laneforge");
    this.databasePath = path.join(this.dataDir, "laneforge.db");
    this.worktreeRoot = path.join(this.dataDir, "worktrees");
    this.settingsSeed = path.join(root, "settings-seed");
    this.claudeProjects = path.join(this.home, ".claude", "projects");
    this.codexSessions = path.join(this.home, ".codex", "sessions");
    this.toolsBin = path.join(root, "tools-bin");
  }

  static create(): Sandbox {
    const sandbox = new Sandbox(realpathSync.native(mkdtempSync(path.join(tmpdir(), "laneforge-e2e-"))));
    sandbox.createHome();
    sandbox.createToolsBin();
    sandbox.clearPerTestFiles();
    return sandbox;
  }

  static agentSettings(install: AgentInstall, root: string): { agents: Record<string, { executablePath: string; homePath: null }> } {
    const executable = (name: "claude" | "codex") =>
      install === "fake" ? fakeTool(name) : path.join(root, "not-installed", name);
    return {
      agents: {
        "claude-code": { executablePath: executable("claude"), homePath: null },
        codex: { executablePath: executable("codex"), homePath: null }
      }
    };
  }

  useAgentSeed(install: AgentInstall): void {
    writeFileSync(path.join(this.settingsSeed, "agents.json"), JSON.stringify(Sandbox.agentSettings(install, this.root), null, 2));
  }

  clearPerTestFiles(): void {
    for (const folder of [this.repositories, this.path("remote"), this.claudeProjects, this.codexSessions]) {
      rmSync(folder, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 });
      mkdirSync(folder, { recursive: true });
    }
    rmSync(this.ghLog, { force: true });
    rmSync(this.agentArgsLog, { force: true });
  }

  readSettings(group: "general" | "agents"): Record<string, unknown> {
    const file = path.join(this.dataDir, "settings", `${group}.json`);
    return existsSync(file) ? (JSON.parse(readFileSync(file, "utf8")) as Record<string, unknown>) : {};
  }

  readGhLog(): string {
    return existsSync(this.ghLog) ? readFileSync(this.ghLog, "utf8") : "";
  }

  readAgentArgs(): string {
    return existsSync(this.agentArgsLog) ? readFileSync(this.agentArgsLog, "utf8") : "";
  }

  attachmentFiles(): string[] {
    const root = path.join(this.dataDir, "attachments");
    return existsSync(root) ? readdirSync(root, { recursive: true }).map(String) : [];
  }

  dispose(): void {
    rmSync(this.root, { recursive: true, force: true });
  }

  private path(...parts: string[]): string {
    return path.join(this.root, ...parts);
  }

  private createHome(): void {
    mkdirSync(this.settingsSeed, { recursive: true });
    this.useAgentSeed("fake");
    mkdirSync(path.join(this.dataDir, "settings"), { recursive: true });
    cpSync(this.settingsSeed, path.join(this.dataDir, "settings"), { recursive: true });
    writeFileSync(
      path.join(this.home, ".gitconfig"),
      "[user]\n\tname = Laneforge E2E\n\temail = e2e@laneforge.dev\n[commit]\n\tgpgsign = false\n[init]\n\tdefaultBranch = main\n"
    );
  }

  private createToolsBin(): void {
    mkdirSync(this.toolsBin, { recursive: true });
    const gh = fakeTool("gh");
    const launcher = path.join(this.toolsBin, path.basename(gh));
    if (process.platform === "win32") {
      writeFileSync(launcher, `@call "${gh}" %*\r\n`);
    } else {
      symlinkSync(gh, launcher);
    }
  }
}
