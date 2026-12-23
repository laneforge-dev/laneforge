import { useEffect, useRef } from "react";
import { t } from "@/i18n";
import { configureMonaco, keepDiffEditorLabels } from "@/components/code/monacoSetup";
import { applySyntaxLanguage } from "@/components/code/monacoSyntax";
import { createDiffEditorHost, disposeDiffEditor } from "@/components/code/disposeDiffEditor";
import { createSingleSideEditor, type DiffSide } from "@/components/code/singleSideEditor";

const monaco = configureMonaco();

function monospaceFamily(): string {
  return getComputedStyle(document.documentElement).getPropertyValue("--font-code").trim() || "monospace";
}

export interface MonacoDiffProps {
  path: string;
  original: string;
  modified: string;
  sideBySide?: boolean;
  side?: DiffSide | null;
}

export default function MonacoDiff({ path, original, modified, sideBySide = true, side = null }: MonacoDiffProps) {
  const container = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!container.current) {
      return;
    }

    if (side) {
      const single = createSingleSideEditor(monaco, container.current, {
        text: side === "added" ? modified : original,
        path,
        side,
        fontSize: 12,
        fontFamily: monospaceFamily(),
        label: t(side === "added" ? "diff.modifiedEditor" : "diff.originalEditor", { path })
      });
      return single.dispose;
    }

    const host = createDiffEditorHost(container.current);
    const editor = monaco.editor.createDiffEditor(host, {
      theme: "laneforge",
      readOnly: true,
      originalEditable: false,
      renderSideBySide: sideBySide,
      renderMarginRevertIcon: false,
      renderIndicators: false,
      glyphMargin: false,
      renderOverviewRuler: false,
      minimap: { enabled: false },
      fontFamily: monospaceFamily(),
      fontSize: 12,
      scrollBeyondLastLine: false,
      automaticLayout: true
    });
    const labels = keepDiffEditorLabels(editor, { original: t("diff.originalEditor", { path }), modified: t("diff.modifiedEditor", { path }) });
    const originalModel = monaco.editor.createModel(original, "plaintext");
    const modifiedModel = monaco.editor.createModel(modified, "plaintext");
    editor.setModel({ original: originalModel, modified: modifiedModel });
    applySyntaxLanguage(monaco, [originalModel, modifiedModel], path).catch(() => undefined);
    return () => {
      labels.dispose();
      disposeDiffEditor(editor, [originalModel, modifiedModel], host);
    };
  }, [path, original, modified, sideBySide, side]);

  return <div ref={container} className="absolute inset-0" aria-label={t("diff.editorRegion", { path })} role="region" />;
}
