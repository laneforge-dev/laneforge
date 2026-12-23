import type * as Monaco from "monaco-editor/editor/editor.api";
import { applySyntaxLanguage } from "./monacoSyntax";

export type DiffSide = "added" | "deleted";

interface SingleSideEditorOptions {
  text: string;
  path: string;
  side: DiffSide;
  fontSize: number;
  fontFamily: string;
  label: string;
}

interface SingleSideEditor {
  editor: Monaco.editor.IStandaloneCodeEditor;
  dispose: () => void;
}

export function createSingleSideEditor(monaco: typeof Monaco, container: HTMLElement, options: SingleSideEditorOptions): SingleSideEditor {
  const model = monaco.editor.createModel(options.text, "plaintext");
  const editor = monaco.editor.create(container, {
    model,
    theme: "laneforge",
    readOnly: true,
    domReadOnly: true,
    ariaLabel: options.label,
    glyphMargin: false,
    folding: false,
    renderLineHighlight: "none",
    overviewRulerLanes: 0,
    minimap: { enabled: false },
    fontFamily: options.fontFamily,
    fontSize: options.fontSize,
    scrollBeyondLastLine: false,
    automaticLayout: true
  });
  const decorations = editor.createDecorationsCollection([
    {
      range: new monaco.Range(1, 1, model.getLineCount(), 1),
      options: { isWholeLine: true, className: options.side === "added" ? "line-insert" : "line-delete" }
    }
  ]);
  applySyntaxLanguage(monaco, [model], options.path).catch(() => undefined);
  return {
    editor,
    dispose: () => {
      decorations.clear();
      editor.dispose();
      model.dispose();
    }
  };
}
