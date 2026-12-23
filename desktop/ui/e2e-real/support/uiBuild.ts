import { createHash } from "node:crypto";
import { existsSync, readFileSync, readdirSync, statSync, writeFileSync } from "node:fs";
import path from "node:path";
import { paths } from "./paths";

export const hostGlobal = "__LANEFORGE_E2E_HOST__";

const stampFile = () => path.join(paths.uiBuild, ".e2e-stamp");

function* sourceFiles(directory: string): Generator<string> {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      yield* sourceFiles(fullPath);
    } else {
      yield fullPath;
    }
  }
}

function sourceStamp(): string {
  const hash = createHash("sha256");
  const inputs = [...sourceFiles(path.join(paths.uiRoot, "src")), ...sourceFiles(path.join(paths.repoRoot, "locales"))];
  inputs.push(path.join(paths.uiRoot, "index.html"), path.join(paths.uiRoot, "vite.config.ts"), path.join(paths.uiRoot, "pnpm-lock.yaml"));
  for (const file of inputs.sort()) {
    const stat = statSync(file);
    hash.update(`${file}\0${stat.size}\0${stat.mtimeMs}\n`);
  }
  return hash.digest("hex");
}

export async function buildUi(): Promise<void> {
  const stamp = sourceStamp();
  if (existsSync(stampFile()) && readFileSync(stampFile(), "utf8") === stamp && existsSync(path.join(paths.uiBuild, "index.html"))) {
    return;
  }

  const { build } = await import("vite");
  await build({
    root: paths.uiRoot,
    configFile: path.join(paths.uiRoot, "vite.config.ts"),
    logLevel: "warn",
    define: {
      "import.meta.env.VITE_HOST_PORT": `globalThis.${hostGlobal}.port`,
      "import.meta.env.VITE_HOST_TOKEN": `globalThis.${hostGlobal}.token`
    },
    build: { outDir: paths.uiBuild, emptyOutDir: true, sourcemap: true }
  });
  writeFileSync(stampFile(), stamp);
}
