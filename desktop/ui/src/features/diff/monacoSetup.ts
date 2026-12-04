import * as monaco from "monaco-editor/editor/editor.api";
import EditorWorker from "monaco-editor/editor/editor.worker?worker";
import "monaco-editor/basic-languages/monaco.contribution";
import { resolvedThemeStore } from "../appearance/appearanceStore";
import { readTokenColor } from "../appearance/readTokenColor";

let configured = false;

function withAlpha(hex: string, alpha: string): string {
  return `${hex.slice(0, 7)}${alpha}`;
}

function stripHash(hex: string): string {
  return hex.slice(1, 7);
}

export function applyMonacoTheme(): void {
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
      { token: "keyword", foreground: syntax("--syntax-keyword", "#f3a64a") },
      { token: "type", foreground: syntax("--syntax-type", "#c4a2ec") },
      { token: "type.identifier", foreground: syntax("--syntax-type", "#c4a2ec") },
      { token: "string", foreground: syntax("--syntax-string", "#70c99a") },
      { token: "number", foreground: syntax("--syntax-number", "#ef796f") },
      { token: "comment", foreground: syntax("--syntax-comment", "#a9a49a"), fontStyle: "italic" }
    ],
    colors: {
      "editor.background": bg,
      "editor.foreground": text,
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

export function configureMonaco(): typeof monaco {
  if (!configured) {
    configured = true;
    self.MonacoEnvironment = { getWorker: () => new EditorWorker() };
    applyMonacoTheme();
  }

  return monaco;
}

export function languageFor(path: string): string {
  const extension = path.slice(path.lastIndexOf(".")).toLowerCase();
  const language = monaco.languages
    .getLanguages()
    .find((candidate) => candidate.extensions?.some((value) => value.toLowerCase() === extension));
  return language?.id ?? "plaintext";
}
