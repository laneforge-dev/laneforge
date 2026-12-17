import { existsSync, mkdirSync, mkdtempSync, readFileSync, realpathSync, rmSync, symlinkSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { git } from "./git";
import { fakeTool } from "./paths";

export function serverPath(value: string): string {
  return value.replace(/^\/private(?=\/(var|tmp|etc)\/)/, "");
}

export class Sandbox {
  readonly root: string;
  readonly home: string;
  readonly repository: string;
  readonly remote: string;
  readonly ghLog: string;
  readonly dataDir: string;
  readonly databasePath: string;
  readonly worktreeRoot: string;
  readonly claudeProjects: string;
  readonly codexSessions: string;
  readonly toolsBin: string;

  private constructor(root: string) {
    this.root = root;
    this.home = path.join(root, "home");
    this.repository = path.join(root, "demo-app");
    this.remote = path.join(root, "remote", "github.com", "laneforge-e2e", "demo-app.git");
    this.ghLog = path.join(root, "gh.log");
    this.dataDir = path.join(this.home, ".laneforge");
    this.databasePath = path.join(this.dataDir, "laneforge.db");
    this.worktreeRoot = path.join(this.dataDir, "worktrees");
    this.claudeProjects = path.join(this.home, ".claude", "projects");
    this.codexSessions = path.join(this.home, ".codex", "sessions");
    this.toolsBin = path.join(root, "tools-bin");
  }

  static readonly gitHubUrl = "https://github.com/laneforge-e2e/demo-app.git";

  static create(): Sandbox {
    const sandbox = new Sandbox(realpathSync.native(mkdtempSync(path.join(tmpdir(), "laneforge-e2e-"))));
    sandbox.createHome();
    sandbox.createToolsBin();
    sandbox.createRepository();
    return sandbox;
  }

  writeRepositoryFile(relativePath: string, content: string): void {
    const fullPath = path.join(this.repository, relativePath);
    mkdirSync(path.dirname(fullPath), { recursive: true });
    writeFileSync(fullPath, content);
  }

  readSettings(group: "general" | "agents"): Record<string, unknown> {
    const file = path.join(this.dataDir, "settings", `${group}.json`);
    return existsSync(file) ? (JSON.parse(readFileSync(file, "utf8")) as Record<string, unknown>) : {};
  }

  dispose(): void {
    rmSync(this.root, { recursive: true, force: true });
  }

  private createHome(): void {
    mkdirSync(path.join(this.dataDir, "settings"), { recursive: true });
    const notInstalled = (name: string) => ({ executablePath: path.join(this.root, "not-installed", name), homePath: null });
    writeFileSync(
      path.join(this.dataDir, "settings", "agents.json"),
      JSON.stringify({ agents: { "claude-code": notInstalled("claude"), codex: notInstalled("codex") } }, null, 2)
    );
    mkdirSync(this.claudeProjects, { recursive: true });
    mkdirSync(this.codexSessions, { recursive: true });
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

  private createRepository(): void {
    mkdirSync(path.dirname(this.remote), { recursive: true });
    git(path.dirname(this.remote), "init", "--quiet", "--bare", "--initial-branch", "main", this.remote);
    mkdirSync(this.repository, { recursive: true });
    git(this.repository, "init", "--quiet", "--initial-branch", "main");
    this.writeRepositoryFile("README.md", "# Demo app\n\nA small app used by the Laneforge E2E suite.\n");
    this.writeRepositoryFile(
      "package.json",
      JSON.stringify({ name: "demo-app", private: true, scripts: { test: "vitest run", lint: "eslint ." } }, null, 2) + "\n"
    );
    this.writeRepositoryFile("src/app.ts", "export function greet(name: string): string {\n  return `Hello ${name}`;\n}\n");
    git(this.repository, "add", "--all");
    git(this.repository, "commit", "--quiet", "--message", "Initial commit");
    git(this.repository, "remote", "add", "origin", Sandbox.gitHubUrl);
    git(this.repository, "config", `url.${this.remote}.insteadOf`, Sandbox.gitHubUrl);
    git(this.repository, "push", "--quiet", "--set-upstream", "origin", "main");
  }
}
