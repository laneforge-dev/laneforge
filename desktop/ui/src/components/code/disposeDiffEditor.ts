import type * as Monaco from "monaco-editor";

export const pendingDiffDisposeTimeoutMs = 2000;

export function createDiffEditorHost(container: HTMLElement): HTMLElement {
  const host = document.createElement("div");
  host.className = "absolute inset-0";
  container.appendChild(host);
  return host;
}

export function disposeDiffEditor(
  editor: Monaco.editor.IStandaloneDiffEditor,
  models: readonly Monaco.editor.ITextModel[],
  host: HTMLElement
): void {
  host.remove();
  let disposed = false;
  const disposeAll = () => {
    if (disposed) {
      return;
    }

    disposed = true;
    update.dispose();
    window.clearTimeout(timeout);
    editor.setModel(null);
    editor.dispose();
    for (const model of models) {
      model.dispose();
    }
  };
  const update = editor.onDidUpdateDiff(disposeAll);
  const timeout = window.setTimeout(disposeAll, pendingDiffDisposeTimeoutMs);

  if (editor.getLineChanges() !== null) {
    disposeAll();
  }
}
