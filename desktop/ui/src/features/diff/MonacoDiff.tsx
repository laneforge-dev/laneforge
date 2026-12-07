import { useEffect, useRef } from "react";
import { appearanceStore, resolvedThemeStore } from "../appearance/appearanceStore";
import { applyMonacoTheme, configureMonaco } from "./monacoSetup";
import { applySyntaxLanguage } from "./monacoSyntax";

const monaco = configureMonaco();

function codeFont(): string {
  return getComputedStyle(document.documentElement).getPropertyValue("--font-code").trim() || "monospace";
}

interface MonacoDiffProps {
  path: string;
  original: string;
  modified: string;
}

export default function MonacoDiff({ path, original, modified }: MonacoDiffProps) {
  const container = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!container.current) {
      return;
    }

    const editor = monaco.editor.createDiffEditor(container.current, {
      theme: "laneforge",
      readOnly: true,
      originalEditable: false,
      renderSideBySide: true,
      renderMarginRevertIcon: false,
      renderIndicators: false,
      glyphMargin: false,
      renderOverviewRuler: false,
      minimap: { enabled: false },
      fontFamily: codeFont(),
      fontSize: 12,
      scrollBeyondLastLine: false,
      automaticLayout: true
    });
    const originalModel = monaco.editor.createModel(original, "plaintext");
    const modifiedModel = monaco.editor.createModel(modified, "plaintext");
    editor.setModel({ original: originalModel, modified: modifiedModel });
    applySyntaxLanguage(monaco, [originalModel, modifiedModel], path).catch(() => undefined);
    const restyle = () => {
      applyMonacoTheme();
      editor.updateOptions({ fontFamily: codeFont() });
    };
    const stopAppearance = appearanceStore.subscribe(restyle);
    const stopTheme = resolvedThemeStore.subscribe(restyle);

    return () => {
      stopAppearance();
      stopTheme();
      editor.setModel(null);
      editor.dispose();
      originalModel.dispose();
      modifiedModel.dispose();
    };
  }, [path, original, modified]);

  return <div ref={container} className="absolute inset-0" aria-label={`Changes in ${path}`} role="region" />;
}
