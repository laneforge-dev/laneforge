import { appendFileSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { gzipSync } from "node:zlib";
import { build } from "vite";

const root = path.resolve(import.meta.dirname, "..");
const artifacts = path.join(root, "benchmarks/artifacts");
const rawFile = path.join(artifacts, "ui-raw.jsonl");
const outDir = mkdtempSync(path.join(tmpdir(), "laneforge-bundle-"));

function record(caseName: string, value: number, unit: string): void {
  appendFileSync(rawFile, `${JSON.stringify({ finding: 8, case: caseName, value, unit, side: process.env.BENCH_SIDE ?? "before", run: 0, at: new Date().toISOString() })}\n`);
  console.log(`#8 ${caseName}: ${Math.round(value * 10) / 10} ${unit}`);
}

function files(directory: string): string[] {
  return readdirSync(directory).flatMap((name) => {
    const full = path.join(directory, name);
    return statSync(full).isDirectory() ? files(full) : [full];
  });
}

try {
  await build({ root, configFile: path.join(root, "vite.config.ts"), logLevel: "warn", build: { outDir, emptyOutDir: true } });
  mkdirSync(artifacts, { recursive: true });
  const html = readFileSync(path.join(outDir, "index.html"), "utf8");
  const entryName = /<script[^>]+src="\/?([^"]+\.js)"/.exec(html)?.[1] ?? "";
  const preloads = [...html.matchAll(/<link[^>]+rel="modulepreload"[^>]+href="\/?([^"]+\.js)"/g)].map((match) => match[1]);
  const scripts = files(outDir).filter((file) => file.endsWith(".js"));
  const sizes = scripts.map((file) => {
    const content = readFileSync(file);
    return { name: path.relative(outDir, file), raw: content.length / 1024, gzip: gzipSync(content).length / 1024 };
  });
  const initial = sizes.filter((entry) => entry.name === entryName || preloads.includes(entry.name));
  const sum = (list: typeof sizes, key: "raw" | "gzip") => list.reduce((total, entry) => total + entry[key], 0);
  record("main script (initial JS), raw", sum(initial, "raw"), "KB");
  record("main script (initial JS), gzip", sum(initial, "gzip"), "KB");
  record("all JS, raw", sum(sizes, "raw"), "KB");
  record("JS files", sizes.length, "files");
  const css = files(outDir).filter((file) => file.endsWith(".css")).map((file) => readFileSync(file).length / 1024);
  record("CSS, raw", css.reduce((total, value) => total + value, 0), "KB");
  sizes
    .sort((left, right) => right.raw - left.raw)
    .slice(0, 8)
    .forEach((entry) => record(`chunk ${entry.name.replace(/-[A-Za-z0-9_-]{8}\.js$/, ".js")}, raw`, entry.raw, "KB"));
} finally {
  rmSync(outDir, { recursive: true, force: true });
}
