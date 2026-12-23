import { Suspense, useEffect } from "react";
import type { DiffFileContent } from "../../api/types/radar";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { DiffFileBody } from "./DiffFileBody";
import { MonacoDiff, preloadDiffEditors } from "./diffEditors";
import type { DiffSide } from "@/components/code/singleSideEditor";

interface DiffEditorPaneProps {
  file: DiffFileContent | null;
  selected: string | null;
  error?: string | null;
  className?: string;
}

export function diffSide(file: DiffFileContent): DiffSide | null {
  return file.original === null ? "added" : file.modified === null ? "deleted" : null;
}

export function DiffEditorPane({ file, selected, error = null, className }: DiffEditorPaneProps) {
  useEffect(preloadDiffEditors, []);

  return (
    <div className={cn("relative h-full min-h-[420px] overflow-hidden rounded-lg border border-divider bg-bg", className)}>
      <DiffFileBody file={file} selected={selected} error={error}>
        {(shown) => (
          <Suspense fallback={<LoadingOverlay label={t("diff.openingEditor")} />}>
            <MonacoDiff
              path={shown.path}
              original={shown.original ?? ""}
              modified={shown.modified ?? ""}
              sideBySide={shown.original !== null && shown.modified !== null}
              side={diffSide(shown)}
            />
          </Suspense>
        )}
      </DiffFileBody>
    </div>
  );
}
