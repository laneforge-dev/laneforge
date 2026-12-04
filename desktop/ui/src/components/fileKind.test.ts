import { describe, expect, it } from "vitest";
import { fileKind } from "./fileKind";

describe("fileKind", () => {
  it.each([
    ["src/app.tsx", "code"],
    ["backend/Laneforge.Host/Program.cs", "code"],
    ["package.json", "data"],
    ["docs/agents/workflow.md", "doc"],
    ["backend/Laneforge.slnx", "config"],
    [".gitignore", "config"],
    ["brand/logo.svg", "image"],
    ["install.sh", "script"],
    ["pnpm-lock.yaml", "config"],
    ["Cargo.lock", "lock"],
    ["Dockerfile", "config"],
    ["LICENSE", "other"]
  ])("kind_should_map_%s_to_%s", (path, kind) => {
    expect(fileKind(path)).toBe(kind);
  });
});
