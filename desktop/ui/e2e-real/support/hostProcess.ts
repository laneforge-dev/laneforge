import { execFileSync, spawn, type ChildProcess } from "node:child_process";
import { createInterface } from "node:readline";
import { existsSync, realpathSync } from "node:fs";
import path from "node:path";
import { fakeTool, paths } from "./paths";
import type { Sandbox } from "./sandbox";

const readyTimeoutMs = 60_000;

export class HostProcess {
  readonly port: number;
  readonly token: string;
  readonly log: string[];
  private readonly child: ChildProcess;

  private constructor(child: ChildProcess, port: number, token: string, log: string[]) {
    this.child = child;
    this.port = port;
    this.token = token;
    this.log = log;
  }

  static async start(sandbox: Sandbox, uiOrigin: string): Promise<HostProcess> {
    const token = crypto.randomUUID().replaceAll("-", "");
    const log: string[] = [];
    const windows = process.platform === "win32";
    const dotnet = locate("dotnet");
    const systemPath = windows ? windowsPath() : "/usr/bin:/bin:/usr/sbin:/sbin";
    const child = spawn(dotnet, [paths.hostAssembly], {
      cwd: sandbox.root,
      stdio: ["pipe", "pipe", "pipe"],
      env: {
        ...(windows ? { SystemRoot: process.env.SystemRoot, TEMP: process.env.TEMP, TMP: process.env.TMP } : {}),
        HOME: sandbox.home,
        USERPROFILE: sandbox.home,
        PATH: `${sandbox.toolsBin}${path.delimiter}${systemPath}`,
        GIT_CONFIG_NOSYSTEM: "1",
        TMPDIR: process.env.TMPDIR ?? "/tmp",
        DOTNET_ROOT: path.dirname(realpathSync(dotnet)),
        DOTNET_NOLOGO: "1",
        DOTNET_CLI_TELEMETRY_OPTOUT: "1",
        LANEFORGE_TOKEN: token,
        LANEFORGE_E2E_GH_LOG: sandbox.ghLog,
        SidecarOptions__AllowedOrigins__0: uiOrigin,
        GitHubCliOptions__ExecutablePath: fakeTool("gh"),
        LANEFORGE_DATA_DIR: path.dirname(sandbox.databasePath),
        LANEFORGE_HOOK_FILE: path.join(path.dirname(sandbox.databasePath), "hook.json"),
        StoreOptions__DatabasePath: sandbox.databasePath,
        LaneOptions__WorktreeRoot: sandbox.worktreeRoot,
        ObservedSessionsOptions__ClaudeHomePath: path.join(sandbox.home, ".claude"),
        ObservedSessionsOptions__ClaudeProjectsPath: sandbox.claudeProjects,
        ObservedSessionsOptions__CodexHomePath: path.join(sandbox.home, ".codex"),
        ObservedSessionsOptions__CodexSessionsPath: sandbox.codexSessions,
        ObservedSessionsOptions__ScanInterval: "00:00:00.500",
        LaneDeletionOptions__QuietWindow: "00:00:02",
        LaneDeletionOptions__CheckInterval: "00:00:00.500",
        RadarOptions__PollInterval: "00:00:02",
        RadarOptions__WatchDebounce: "00:00:00.200",
        Logging__LogLevel__Default: "Warning"
      }
    });
    child.stderr?.setEncoding("utf8").on("data", (chunk: string) => log.push(chunk));
    const port = await readHandshake(child, log);
    return new HostProcess(child, port, token, log);
  }

  async stop(): Promise<void> {
    if (this.child.exitCode !== null) {
      return;
    }

    const exited = new Promise<void>((resolve) => this.child.once("exit", () => resolve()));
    this.child.stdin?.end();
    const timer = setTimeout(() => this.child.kill("SIGKILL"), 8_000);
    await exited;
    clearTimeout(timer);
  }
}

function locate(command: string): string {
  const finder = process.platform === "win32" ? "where.exe" : "/usr/bin/which";
  return execFileSync(finder, [command], { encoding: "utf8" }).split(/\r?\n/)[0].trim();
}

function windowsPath(): string {
  let gitRoot = path.dirname(locate("git"));
  while (!existsSync(path.join(gitRoot, "usr", "bin", "sh.exe")) && path.dirname(gitRoot) !== gitRoot) {
    gitRoot = path.dirname(gitRoot);
  }
  const systemRoot = process.env.SystemRoot ?? "C:\\Windows";
  return [
    path.join(gitRoot, "cmd"),
    path.join(gitRoot, "bin"),
    path.join(gitRoot, "usr", "bin"),
    path.join(systemRoot, "System32"),
    systemRoot
  ].join(path.delimiter);
}

function readHandshake(child: ChildProcess, log: string[]): Promise<number> {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => {
      child.kill("SIGKILL");
      reject(new Error(`Laneforge.Host was not ready after ${readyTimeoutMs} ms.\n${log.join("")}`));
    }, readyTimeoutMs);
    child.once("exit", (code) => {
      clearTimeout(timer);
      reject(new Error(`Laneforge.Host exited with ${code} before it was ready.\n${log.join("")}`));
    });
    const lines = createInterface({ input: child.stdout! });
    lines.on("line", (line) => {
      const match = /^\{"port":(\d+)\}/.exec(line);
      if (match) {
        clearTimeout(timer);
        resolve(Number(match[1]));
      } else {
        log.push(`${line}\n`);
      }
    });
  });
}
