import * as monaco from "monaco-editor/editor/editor.api";
import EditorWorker from "monaco-editor/editor/editor.worker?worker";
import { resolvedThemeStore } from "@/domain/appearance/appearanceStore";
import { readTokenColor } from "@/domain/appearance/readTokenColor";

let configured = false;

function withAlpha(hex: string, alpha: string): string {
  return `${hex.slice(0, 7)}${alpha}`;
}

function stripHash(hex: string): string {
  return hex.slice(1, 7);
}

function applyMonacoTheme(): void {
  const dark = resolvedThemeStore.get() === "dark";
  const bg = readTokenColor("--bg", dark ? "#11110f" : "#f4f1e9");
  const text = readTokenColor("--text", dark ? "#f4f1e9" : "#211f1b");
  const faint = readTokenColor("--faint", "#777269");
  const line = readTokenColor("--line", "#34312c");
  const raised = readTokenColor("--surface-raised", "#211f1c");
  const good = readTokenColor("--good", "#70c99a");
  const warn = readTokenColor("--warn", "#ef796f");
  const syntax = (token: string, fallback: string) => stripHash(readTokenColor(token, fallback));
  monaco.editor.defineTheme("laneforge", {
    base: dark ? "vs-dark" : "vs",
    inherit: true,
    rules: [
      { token: "keyword", foreground: syntax("--syntax-keyword", "#6cc4cc") },
      { token: "function", foreground: syntax("--syntax-function", "#85aee8") },
      { token: "type", foreground: syntax("--syntax-type", "#c4a2ec") },
      { token: "string", foreground: syntax("--syntax-string", "#70c99a") },
      { token: "number", foreground: syntax("--syntax-number", "#ef796f") },
      { token: "comment", foreground: syntax("--syntax-comment", "#a9a49a"), fontStyle: "italic" },
      { token: "punctuation", foreground: syntax("--muted", "#a9a49a") },
      { token: "heading", foreground: syntax("--syntax-keyword", "#6cc4cc"), fontStyle: "bold" }
    ],
    colors: {
      "editor.background": bg,
      "editor.foreground": text,
      focusBorder: readTokenColor("--focus-ring", text),
      "editorLineNumber.foreground": faint,
      "editorLineNumber.activeForeground": text,
      "editorGutter.background": bg,
      "editor.lineHighlightBackground": raised,
      "editorWidget.background": raised,
      "editorWidget.border": line,
      "diffEditor.border": line,
      "diffEditor.insertedTextBackground": withAlpha(good, "33"),
      "diffEditor.removedTextBackground": withAlpha(warn, "33"),
      "diffEditor.insertedLineBackground": withAlpha(good, "1a"),
      "diffEditor.removedLineBackground": withAlpha(warn, "1a")
    }
  });
  monaco.editor.setTheme("laneforge");
}

function keepEditorWorkerAlive(): void {
  monaco.editor.createModel("", "plaintext");
}

function keepAriaLabel(editor: monaco.editor.ICodeEditor, label: string): monaco.IDisposable {
  const restore = () => {
    if (editor.getOption(monaco.editor.EditorOption.ariaLabel) !== label) {
      editor.updateOptions({ ariaLabel: label });
    }
  };
  restore();
  return editor.onDidChangeConfiguration((event) => {
    if (event.hasChanged(monaco.editor.EditorOption.ariaLabel)) {
      restore();
    }
  });
}

export function keepDiffEditorLabels(
  editor: monaco.editor.IStandaloneDiffEditor,
  labels: { original: string; modified: string }
): monaco.IDisposable {
  const original = keepAriaLabel(editor.getOriginalEditor(), labels.original);
  const modified = keepAriaLabel(editor.getModifiedEditor(), labels.modified);
  return {
    dispose: () => {
      original.dispose();
      modified.dispose();
    }
  };
}

export function configureMonaco(): typeof monaco {
  if (!configured) {
    configured = true;
    self.MonacoEnvironment = { getWorker: () => new EditorWorker() };
    keepEditorWorkerAlive();
    applyMonacoTheme();
    resolvedThemeStore.subscribe(applyMonacoTheme);
  }

  return monaco;
}
