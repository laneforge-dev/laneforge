import { serverPath } from "./sandbox";
import { execFileSync } from "node:child_process";
import path from "node:path";

export function git(cwd: string, ...args: string[]): string {
  return execFileSync(
    "git",
    ["-c", "user.name=Laneforge E2E", "-c", "user.email=e2e@laneforge.dev", "-c", "commit.gpgsign=false", ...args],
    {
      cwd,
      encoding: "utf8",
      env: { ...process.env, GIT_CONFIG_GLOBAL: "/dev/null", GIT_CONFIG_NOSYSTEM: "1" }
    }
  ).trim();
}

export function branches(cwd: string): string[] {
  return git(cwd, "branch", "--format=%(refname:short)").split("\n").filter(Boolean);
}

export function worktreePaths(cwd: string): string[] {
  return git(cwd, "worktree", "list", "--porcelain")
    .split("\n")
    .filter((line) => line.startsWith("worktree "))
    .map((line) => serverPath(path.normalize(line.slice("worktree ".length))));
}
