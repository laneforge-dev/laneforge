import { spawn, type ChildProcess } from "node:child_process";
import path from "node:path";
import { freePort } from "./freePort";
import { paths } from "./paths";

const readyTimeoutMs = 60_000;

export class UiServer {
  readonly url: string;
  private readonly child: ChildProcess;

  private constructor(child: ChildProcess, url: string) {
    this.child = child;
    this.url = url;
  }

  static async reserve(): Promise<string> {
    return `http://127.0.0.1:${await freePort()}`;
  }

  static async start(url: string, hostPort: number, hostToken: string): Promise<UiServer> {
    const port = new URL(url).port;
    const log: string[] = [];
    const child = spawn(
      process.execPath,
      [path.join(paths.uiRoot, "node_modules", "vite", "bin", "vite.js"), "--host", "127.0.0.1", "--port", port, "--strictPort"],
      {
        cwd: paths.uiRoot,
        stdio: ["ignore", "pipe", "pipe"],
        env: { ...process.env, VITE_HOST_PORT: String(hostPort), VITE_HOST_TOKEN: hostToken }
      }
    );
    child.stdout?.setEncoding("utf8").on("data", (chunk: string) => log.push(chunk));
    child.stderr?.setEncoding("utf8").on("data", (chunk: string) => log.push(chunk));
    const deadline = Date.now() + readyTimeoutMs;
    while (Date.now() < deadline) {
      if (child.exitCode !== null) {
        throw new Error(`Vite exited with ${child.exitCode}.\n${log.join("")}`);
      }
      try {
        const response = await fetch(url);
        if (response.ok) {
          return new UiServer(child, url);
        }
      } catch {
        await new Promise((resolve) => setTimeout(resolve, 250));
      }
    }
    child.kill("SIGKILL");
    throw new Error(`Vite was not ready after ${readyTimeoutMs} ms.\n${log.join("")}`);
  }

  async stop(): Promise<void> {
    if (this.child.exitCode !== null) {
      return;
    }

    const exited = new Promise<void>((resolve) => this.child.once("exit", () => resolve()));
    this.child.kill("SIGTERM");
    const timer = setTimeout(() => this.child.kill("SIGKILL"), 5_000);
    await exited;
    clearTimeout(timer);
  }
}
