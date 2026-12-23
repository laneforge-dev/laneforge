import { createReadStream, existsSync, readFileSync, statSync } from "node:fs";
import { createServer, type Server } from "node:http";
import path from "node:path";
import { freePort } from "./freePort";
import { paths } from "./paths";
import { hostGlobal } from "./uiBuild";

export interface HostTarget {
  port: number;
  token: string;
}

const contentTypes: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json",
  ".svg": "image/svg+xml",
  ".png": "image/png",
  ".woff2": "font/woff2",
  ".woff": "font/woff",
  ".ttf": "font/ttf",
  ".wasm": "application/wasm",
  ".map": "application/json"
};

export class UiServer {
  readonly url: string;
  private readonly server: Server;

  private constructor(server: Server, url: string) {
    this.server = server;
    this.url = url;
  }

  static async reserve(): Promise<string> {
    return `http://127.0.0.1:${await freePort()}`;
  }

  static async start(url: string, target: () => HostTarget): Promise<UiServer> {
    const index = readFileSync(path.join(paths.uiBuild, "index.html"), "utf8");
    const root = path.resolve(paths.uiBuild);
    const server = createServer((request, response) => {
      const pathname = decodeURIComponent(new URL(request.url ?? "/", url).pathname);
      const file = path.resolve(root, `.${pathname}`);
      if (pathname === "/" || pathname === "/index.html" || !file.startsWith(root) || !existsSync(file) || !statSync(file).isFile()) {
        const host = target();
        const script = `<script>globalThis.${hostGlobal} = ${JSON.stringify({ port: host.port, token: host.token })};</script>`;
        response.writeHead(200, { "Content-Type": contentTypes[".html"], "Cache-Control": "no-store" });
        response.end(index.replace("<head>", `<head>${script}`));
        return;
      }

      response.writeHead(200, {
        "Content-Type": contentTypes[path.extname(file)] ?? "application/octet-stream",
        "Cache-Control": "public, max-age=31536000, immutable"
      });
      createReadStream(file).pipe(response);
    });
    const port = Number(new URL(url).port);
    await new Promise<void>((resolve, reject) => {
      server.once("error", reject);
      server.listen(port, "127.0.0.1", () => resolve());
    });
    return new UiServer(server, url);
  }

  async stop(): Promise<void> {
    this.server.closeAllConnections();
    await new Promise<void>((resolve) => this.server.close(() => resolve()));
  }
}
