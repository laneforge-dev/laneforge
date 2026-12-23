import { useEffect, useRef } from "react";
import type * as Monaco from "monaco-editor/editor/editor.api";
import { t } from "@/i18n";
import { configureMonaco, keepDiffEditorLabels } from "@/components/code/monacoSetup";
import { createDiffEditorHost, disposeDiffEditor } from "@/components/code/disposeDiffEditor";
import { applySyntaxLanguage } from "@/components/code/monacoSyntax";
import { createSingleSideEditor, type DiffSide } from "@/components/code/singleSideEditor";

const monaco = configureMonaco();

function monospaceFamily(): string {
  return getComputedStyle(document.documentElement).getPropertyValue("--font-code").trim() || "monospace";
}

export interface ExpandedMonacoDiffProps {
  path: string;
  original: string;
  modified: string;
  sideBySide: boolean;
  side?: DiffSide | null;
  activeChange: number | null;
  onChanges: (count: number) => void;
}

function revealChange(editor: Monaco.editor.IStandaloneDiffEditor, change: Monaco.editor.ILineChange) {
  const removedOnly = change.modifiedEndLineNumber === 0;
  const side = removedOnly ? editor.getOriginalEditor() : editor.getModifiedEditor();
  const line = Math.max(1, removedOnly ? change.originalStartLineNumber : change.modifiedStartLineNumber);
  side.setPosition({ lineNumber: line, column: 1 });
  side.revealLineInCenterIfOutsideViewport(line);
}

export default function ExpandedMonacoDiff({ path, original, modified, sideBySide, side = null, activeChange, onChanges }: ExpandedMonacoDiffProps) {
  const container = useRef<HTMLDivElement>(null);
  const editorRef = useRef<Monaco.editor.IStandaloneDiffEditor | null>(null);
  const changes = useRef<Monaco.editor.ILineChange[]>([]);
  const latest = useRef({ sideBySide, activeChange, onChanges });
  latest.current = { sideBySide, activeChange, onChanges };

  useEffect(() => {
    if (!container.current) {
      return;
    }

    if (side) {
      const single = createSingleSideEditor(monaco, container.current, {
        text: side === "added" ? modified : original,
        path,
        side,
        fontSize: 13,
        fontFamily: monospaceFamily(),
        label: t(side === "added" ? "diff.modifiedEditor" : "diff.originalEditor", { path })
      });
      latest.current.onChanges(1);
      return single.dispose;
    }

    const host = createDiffEditorHost(container.current);
    const editor = monaco.editor.createDiffEditor(host, {
      theme: "laneforge",
      readOnly: true,
      originalEditable: false,
      renderSideBySide: latest.current.sideBySide,
      useInlineViewWhenSpaceIsLimited: false,
      hideUnchangedRegions: { enabled: true, contextLineCount: 3, minimumLineCount: 3, revealLineCount: 20 },
      renderMarginRevertIcon: false,
      renderIndicators: false,
      glyphMargin: false,
      renderOverviewRuler: false,
      minimap: { enabled: false },
      scrollbar: { horizontal: "visible" },
      fontFamily: monospaceFamily(),
      fontSize: 13,
      scrollBeyondLastLine: false,
      automaticLayout: true
    });
    const labels = keepDiffEditorLabels(editor, { original: t("diff.originalEditor", { path }), modified: t("diff.modifiedEditor", { path }) });
    editorRef.current = editor;
    const originalModel = monaco.editor.createModel(original, "plaintext");
    const modifiedModel = monaco.editor.createModel(modified, "plaintext");
    editor.setModel({ original: originalModel, modified: modifiedModel });
    applySyntaxLanguage(monaco, [originalModel, modifiedModel], path).catch(() => undefined);
    const diffUpdates = editor.onDidUpdateDiff(() => {
      changes.current = editor.getLineChanges() ?? [];
      latest.current.onChanges(changes.current.length);
      const index = latest.current.activeChange;
      const change = index === null ? undefined : changes.current[index];
      if (change) {
        revealChange(editor, change);
      }
    });

    return () => {
      labels.dispose();
      diffUpdates.dispose();
      editorRef.current = null;
      changes.current = [];
      disposeDiffEditor(editor, [originalModel, modifiedModel], host);
    };
  }, [path, original, modified, side]);

  useEffect(() => {
    editorRef.current?.updateOptions({ renderSideBySide: sideBySide });
  }, [sideBySide]);

  useEffect(() => {
    const editor = editorRef.current;
    const change = activeChange === null ? undefined : changes.current[activeChange];
    if (editor && change) {
      revealChange(editor, change);
    }
  }, [activeChange]);

  return <div ref={container} className="absolute inset-0" aria-label={t("diff.expanded.editorRegion", { path })} role="region" />;
}
