import { mkdirSync, writeFileSync } from "node:fs";
import path from "node:path";
import type { FullConfig, FullResult, Reporter, Suite, TestCase } from "@playwright/test/reporter";
import { actions, actionIds, type ActionId } from "./actions";
import { coverageReportFile, enforceActionCoverage } from "./coverageGate";
import { coversAnnotation } from "./covers";

export interface CoverageReporterOptions {
  enforce?: boolean;
  outputFile?: string;
}

export default class CoverageReporter implements Reporter {
  private readonly enforce: boolean;
  private readonly outputFile: string | undefined;
  private suite: Suite | undefined;

  constructor(options: CoverageReporterOptions = {}) {
    this.enforce = options.enforce ?? enforceActionCoverage;
    this.outputFile = options.outputFile ?? coverageReportFile;
  }

  printsToStdio(): boolean {
    return true;
  }

  onBegin(_config: FullConfig, suite: Suite): void {
    this.suite = suite;
  }

  async onEnd(result: FullResult): Promise<{ status?: FullResult["status"] } | undefined> {
    const covered = new Map<ActionId, string[]>();
    const unknown = new Map<string, string[]>();
    for (const test of this.suite?.allTests() ?? []) {
      for (const id of coveredIds(test)) {
        const target = id in actions ? covered : unknown;
        const titles = target.get(id as ActionId) ?? [];
        titles.push(test.titlePath().slice(1).join(" › "));
        target.set(id as ActionId, titles);
      }
    }

    const missing = actionIds.filter((id) => !covered.has(id));
    const percent = actionIds.length === 0 ? 100 : Math.round((covered.size / actionIds.length) * 1000) / 10;
    console.log(`\nAction coverage: ${covered.size}/${actionIds.length} actions covered (${percent}%), ${missing.length} without a test.`);
    for (const [id, titles] of unknown) {
      console.log(`  Unknown action id "${id}" in: ${[...new Set(titles)].join(", ")}`);
    }

    if (this.outputFile) {
      mkdirSync(path.dirname(this.outputFile), { recursive: true });
      writeFileSync(
        this.outputFile,
        JSON.stringify(
          {
            total: actionIds.length,
            covered: Object.fromEntries([...covered].map(([id, titles]) => [id, [...new Set(titles)]])),
            missing: Object.fromEntries(missing.map((id) => [id, actions[id]])),
            unknown: Object.fromEntries([...unknown].map(([id, titles]) => [id, [...new Set(titles)]]))
          },
          null,
          2
        )
      );
      console.log(`Coverage report: ${this.outputFile}`);
    }

    if (this.enforce && (missing.length > 0 || unknown.size > 0) && result.status === "passed") {
      console.log("Action coverage is enforced: failing the run.");
      return { status: "failed" };
    }

    return undefined;
  }
}

function coveredIds(test: TestCase): string[] {
  return test.annotations.filter((annotation) => annotation.type === coversAnnotation && annotation.description).map((annotation) => annotation.description!);
}
