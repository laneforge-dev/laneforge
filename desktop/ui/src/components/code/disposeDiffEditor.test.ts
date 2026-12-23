import type * as Monaco from "monaco-editor";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { createDiffEditorHost, disposeDiffEditor, pendingDiffDisposeTimeoutMs } from "./disposeDiffEditor";

function fakeEditor(lineChanges: unknown[] | null) {
  let listener: (() => void) | null = null;
  const editor = {
    getLineChanges: vi.fn(() => lineChanges),
    onDidUpdateDiff: vi.fn((next: () => void) => {
      listener = next;
      return { dispose: vi.fn(() => (listener = null)) };
    }),
    setModel: vi.fn(),
    dispose: vi.fn()
  };
  return { editor, fireDiffUpdate: () => listener?.() };
}

function host() {
  const container = document.createElement("div");
  return createDiffEditorHost(container);
}

function fakeModel() {
  return { dispose: vi.fn() };
}

function asEditor(editor: ReturnType<typeof fakeEditor>["editor"]) {
  return editor as unknown as Monaco.editor.IStandaloneDiffEditor;
}

function asModels(models: ReturnType<typeof fakeModel>[]) {
  return models as unknown as Monaco.editor.ITextModel[];
}

describe("disposeDiffEditor", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("disposes_at_once_when_the_diff_is_computed", () => {
    const { editor } = fakeEditor([]);
    const models = [fakeModel(), fakeModel()];

    disposeDiffEditor(asEditor(editor), asModels(models), host());

    expect(editor.dispose).toHaveBeenCalledOnce();
    expect(models.every((model) => model.dispose.mock.calls.length === 1)).toBe(true);
  });

  it("keeps_the_models_until_a_running_diff_finishes", () => {
    const { editor, fireDiffUpdate } = fakeEditor(null);
    const models = [fakeModel(), fakeModel()];

    disposeDiffEditor(asEditor(editor), asModels(models), host());
    expect(models[0]!.dispose).not.toHaveBeenCalled();

    fireDiffUpdate();
    vi.advanceTimersByTime(pendingDiffDisposeTimeoutMs);

    expect(editor.dispose).toHaveBeenCalledOnce();
    expect(models.every((model) => model.dispose.mock.calls.length === 1)).toBe(true);
  });

  it("takes_the_editor_out_of_the_page_at_once", () => {
    const { editor } = fakeEditor(null);
    const container = document.createElement("div");
    const editorHost = createDiffEditorHost(container);

    disposeDiffEditor(asEditor(editor), [], editorHost);

    expect(container.childElementCount).toBe(0);
    expect(editor.dispose).not.toHaveBeenCalled();
  });

  it("disposes_after_the_timeout_when_no_diff_arrives", () => {
    const { editor } = fakeEditor(null);
    const models = [fakeModel()];

    disposeDiffEditor(asEditor(editor), asModels(models), host());
    vi.advanceTimersByTime(pendingDiffDisposeTimeoutMs);

    expect(editor.dispose).toHaveBeenCalledOnce();
    expect(models[0]!.dispose).toHaveBeenCalledOnce();
  });
});
