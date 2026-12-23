import { execFileSync } from "node:child_process";
import { existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from "node:fs";
import os from "node:os";
import path from "node:path";

interface Raw {
  finding: number;
  case: string;
  value: number;
  unit: string;
  side?: string;
}

interface Target {
  finding: number;
  caseName: string;
  value: number;
  unit: string;
  source: string;
  reason: string;
}

const root = path.resolve(import.meta.dirname, "..");
const artifacts = path.join(root, "benchmarks/artifacts");
const results = path.join(root, "benchmarks/results");

const findings: Record<number, { slug: string; title: string; input: string; entry: string }> = {
  1: { slug: "timeline-dom", title: "Timeline DOM growth", input: "one session with 10,000 events, older pages loaded by scrolling up", entry: "bench/scenarios/01-timeline-dom.scenario.ts, bench/unit/timeline.measure.ts" },
  2: { slug: "live-event-render", title: "Live event render cost", input: "100 text events at 10/s into the open session, 200 and 10,000 events loaded", entry: "bench/scenarios/02-live-events.scenario.ts, bench/unit/timeline.measure.ts" },
  3: { slug: "event-merge-and-batching", title: "Event merge and batching", input: "one live event and a 64-event burst in one SSE chunk", entry: "bench/scenarios/02-live-events.scenario.ts, bench/unit/timeline.measure.ts" },
  4: { slug: "cockpit-rerender", title: "Home re-render on agent output", input: "Home (named cockpit in case names) with 10 running agents (300 events each), 100 events round robin at 10/s; event to screen counts the events of the first lane, which the scenario opens in the Home panel", entry: "bench/scenarios/04-cockpit.scenario.ts, bench/unit/timeline.measure.ts" },
  5: { slug: "long-markdown", title: "Long Markdown message", input: "one 196 KB Markdown message, then 30 small events", entry: "bench/scenarios/05-long-markdown.scenario.ts" },
  6: { slug: "large-diff", title: "Large diff in Monaco", input: "a 10,000-line TypeScript file with about 600 changed lines, opened from Home with and without a path and in the expanded diff (Shift+Cmd+Enter), with 0 and 150 ms mock host latency per /diff and /file request", entry: "bench/scenarios/06-large-diff.scenario.ts" },
  7: { slug: "syntax-highlight", title: "Shiki highlighting in tool cards", input: "a session with 200 events (20 Edit cards, which the scenario opens as soon as they appear)", entry: "bench/scenarios/07-syntax-highlight.scenario.ts" },
  8: { slug: "bundle-size", title: "Bundle size", input: "production build of desktop/ui", entry: "bench/bundle-size.ts" },
  9: { slug: "app-start", title: "App start", input: "5 repositories, 30 lanes, 10 running agents, 61 sessions; usable means Home (named cockpit in case names) shows its lane rows", entry: "bench/scenarios/09-app-start.scenario.ts" },
  10: { slug: "open-session", title: "Open a session", input: "recent session (300 events, already loaded because the scenario opens its lane in the Home panel, named cockpit in case names) and older session (2,000 events, first page of 200)", entry: "bench/scenarios/10-open-session.scenario.ts" },
  11: { slug: "typing-latency", title: "Key press to visible letter", input: "40 key presses at 80 ms in the composer, with and without streaming output", entry: "bench/scenarios/11-typing.scenario.ts" },
  12: { slug: "command-menu", title: "Open the command menu", input: "Cmd+K five times, Home (named cockpit in case names) and a long session", entry: "bench/scenarios/12-command-menu.scenario.ts" },
  13: { slug: "idle-cpu", title: "Idle CPU", input: "60 s without output, on Home (named cockpit in case names) and with a running session open", entry: "bench/scenarios/13-idle-cpu.scenario.ts" },
  14: { slug: "refetch", title: "Refetch on appended events and resync", input: "one agent.events-appended event; one resync with Home and one open session", entry: "bench/scenarios/14-refetch.scenario.ts" },
  15: { slug: "memory-growth", title: "Memory growth over opened sessions", input: "50 older sessions opened one after the other, back on Home (named cockpit in case names)", entry: "bench/scenarios/15-memory.scenario.ts" }
};

function readRaw(): Raw[] {
  if (!existsSync(artifacts)) return [];
  return readdirSync(artifacts)
    .filter((name) => name.endsWith(".jsonl"))
    .flatMap((name) => readFileSync(path.join(artifacts, name), "utf8").split("\n"))
    .filter((line) => line.trim().length > 0)
    .map((line) => JSON.parse(line) as Raw);
}

function readTargets(): Target[] {
  const text = readFileSync(path.join(root, "benchmarks/targets.md"), "utf8");
  return text
    .split("\n")
    .filter((line) => /^\| \d+ \|/.test(line))
    .map((line) => {
      const [finding, caseName, target, source, reason] = line.split("|").slice(1, -1).map((cell) => cell.trim());
      const [value, unit] = target.split(" ");
      return { finding: Number(finding), caseName, value: Number(value), unit, source, reason };
    });
}

function median(values: number[]): number {
  const sorted = [...values].sort((left, right) => left - right);
  return sorted.length === 0 ? Number.NaN : sorted[Math.floor((sorted.length - 1) / 2)];
}

function format(value: number, unit: string): string {
  if (Number.isNaN(value)) return "—";
  const digits = Math.abs(value) < 1 ? 3 : Math.abs(value) < 10 ? 2 : Math.abs(value) < 100 ? 1 : 0;
  return `${value.toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits })} ${unit}`;
}

function indicator(share: number): string {
  return Number.isNaN(share) ? "" : share < 0.5 ? "🟢" : share <= 1 ? "🟡" : "🔴";
}

function change(before: number, after: number): string {
  if (Number.isNaN(before) || Number.isNaN(after) || before === 0) return "";
  const delta = (after - before) / before;
  const mark = Math.abs(delta) <= 0.05 ? "➖" : delta < 0 ? "✅" : "❌";
  return `${delta > 0 ? "+" : ""}${Math.round(delta * 100)}% ${mark}`;
}

function git(args: string[]): string {
  try {
    return execFileSync("git", args, { cwd: root, encoding: "utf8" }).trim();
  } catch {
    return "unknown";
  }
}

function keptSections(file: string): { verdict: string; tail: string } {
  if (!existsSync(file)) return { verdict: "", tail: "" };
  const text = readFileSync(file, "utf8");
  const verdict = /^\*\*Verdict:\*\*.*$/m.exec(text)?.[0] ?? "";
  const tailStart = text.indexOf("\n## What changed");
  return { verdict, tail: tailStart >= 0 ? text.slice(tailStart + 1) : "" };
}

const raw = readRaw();
const targets = readTargets();
const machine = `${os.cpus()[0]?.model ?? "unknown CPU"}, ${os.platform()} ${os.release()}, Node ${process.version}, Playwright Chromium (new headless)`;
const code = `${git(["rev-parse", "--abbrev-ref", "HEAD"])} at ${git(["rev-parse", "--short", "HEAD"])}`;
mkdirSync(results, { recursive: true });

for (const [key, meta] of Object.entries(findings)) {
  const finding = Number(key);
  const rows = raw.filter((entry) => entry.finding === finding);
  if (rows.length === 0) continue;
  const cases = [...new Set(rows.map((entry) => entry.case))];
  const hasAfter = rows.some((entry) => entry.side === "after");
  let worst = { share: Number.NaN, caseName: "" };
  const lines = cases.map((caseName) => {
    const of = (side: string) => rows.filter((entry) => entry.case === caseName && (entry.side ?? "before") === side);
    const beforeRows = of("before");
    const afterRows = of("after");
    const unit = (beforeRows[0] ?? afterRows[0]).unit;
    const before = median(beforeRows.map((entry) => entry.value));
    const after = median(afterRows.map((entry) => entry.value));
    const target = targets.find((entry) => entry.finding === finding && entry.caseName === caseName);
    const current = hasAfter ? after : before;
    const share = target && target.unit === unit ? current / target.value : Number.NaN;
    if (!Number.isNaN(share) && (Number.isNaN(worst.share) || share > worst.share)) worst = { share, caseName };
    const runs = Math.max(beforeRows.length, afterRows.length);
    const targetCell = target ? `${format(target.value, target.unit)} (${target.source})` : "";
    const shareCell = Number.isNaN(share) ? "" : `${Math.round(share * 100)}%`;
    return hasAfter
      ? `| ${caseName} | ${format(before, unit)} | ${format(after, unit)} | ${change(before, after)} | ${targetCell} | ${shareCell} | ${indicator(share)} | ${runs} |`
      : `| ${caseName} | ${format(before, unit)} | ${targetCell} | ${shareCell} | ${indicator(share)} | ${runs} |`;
  });

  const file = path.join(results, `audit-${finding}-${meta.slug}.md`);
  const kept = keptSections(file);
  const header = hasAfter
    ? "| Case | Before | After | Change | Target | Target share | | Runs |\n|---|---:|---:|---:|---:|---:|:-:|---:|"
    : "| Case | Before | Target | Target share | | Runs |\n|---|---:|---:|---:|:-:|---:|";
  const worstLine = Number.isNaN(worst.share)
    ? "**Indicator:** no case has a target."
    : `**Indicator:** ${indicator(worst.share)} ${hasAfter ? "After" : "Before"} is ${Math.round(worst.share * 100)}% of target (\`${worst.caseName}\`, the highest share).`;
  const body = [
    `# Audit ${finding}: ${meta.title}`,
    "",
    `Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#${finding}).`,
    "",
    kept.verdict || "**Verdict:** to be written.",
    "",
    worstLine,
    "",
    "| | Before | After |",
    "|---|---|---|",
    `| Code | \`${code}\` | ${hasAfter ? "see run" : "not measured yet"} |`,
    `| Entry | \`${meta.entry}\` | same |`,
    "",
    `Machine: ${machine}.`,
    `Input: ${meta.input}; fixtures from \`bench/fixtures/world.ts\`, seed 123. Value per case: median over runs.`,
    "",
    header,
    ...lines,
    "",
    "✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target",
    "",
    kept.tail || "## What changed\n\nNothing yet: this is the before side.\n\n**Follow-up:** see the audit.\n"
  ].join("\n");
  writeFileSync(file, body);
  console.log(`wrote ${path.relative(root, file)}`);
}
