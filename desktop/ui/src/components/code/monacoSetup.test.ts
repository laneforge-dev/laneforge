import { beforeEach, describe, expect, it, vi } from "vitest";
import { resolvedThemeStore } from "@/domain/appearance/appearanceStore";

const editorApi = vi.hoisted(() => ({
  defineTheme: vi.fn(),
  setTheme: vi.fn(),
  createModel: vi.fn()
}));

vi.mock("monaco-editor/editor/editor.api", () => ({ editor: editorApi }));
vi.mock("monaco-editor/editor/editor.worker?worker", () => ({ default: class {} }));

function lastBase(): string {
  const calls = editorApi.defineTheme.mock.calls;
  return (calls[calls.length - 1][1] as { base: string }).base;
}

describe("configureMonaco", () => {
  beforeEach(() => {
    resolvedThemeStore.set("dark");
  });

  it("keeps the Monaco theme in step with the app theme while no editor is mounted", async () => {
    const { configureMonaco } = await import("./monacoSetup");
    configureMonaco();
    expect(lastBase()).toBe("vs-dark");

    resolvedThemeStore.set("light");

    expect(lastBase()).toBe("vs");
    expect(editorApi.setTheme).toHaveBeenLastCalledWith("laneforge");
  });
});
