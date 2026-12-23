import { useEffect, useRef } from "react";
import { configureMonaco } from "./monacoSetup";
import { applySyntaxLanguage } from "./monacoSyntax";

const monaco = configureMonaco();

function monospaceFamily(): string {
  return getComputedStyle(document.documentElement).getPropertyValue("--font-code").trim() || "monospace";
}

interface CodeViewerProps {
  path: string;
  text: string;
  label: string;
}

export default function CodeViewer({ path, text, label }: CodeViewerProps) {
  const container = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!container.current) {
      return;
    }

    const model = monaco.editor.createModel(text, "plaintext");
    const editor = monaco.editor.create(container.current, {
      model,
      theme: "laneforge",
      readOnly: true,
      domReadOnly: true,
      glyphMargin: false,
      folding: false,
      renderLineHighlight: "none",
      overviewRulerLanes: 0,
      minimap: { enabled: false },
      fontFamily: monospaceFamily(),
      fontSize: 12,
      scrollBeyondLastLine: false,
      automaticLayout: true
    });
    applySyntaxLanguage(monaco, [model], path).catch(() => undefined);
    return () => {
      editor.dispose();
      model.dispose();
    };
  }, [path, text]);

  return <div ref={container} className="absolute inset-0" aria-label={label} role="region" />;
}
