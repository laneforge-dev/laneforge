import { lazy, Suspense } from "react";
import type { DiffFileContent } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { cn } from "@/lib/utils";
import { fileName } from "./fileTree";

const MonacoDiff = lazy(() => import("./MonacoDiff"));

interface DiffEditorPaneProps {
  file: DiffFileContent | null;
  selected: string | null;
  className?: string;
}

export function DiffEditorPane({ file, selected, className }: DiffEditorPaneProps) {
  return (
    <div className={cn("relative h-full min-h-[420px] overflow-hidden rounded-[var(--r-md)] border border-line bg-bg", className)}>
      {!file ? (
        <LoadingOverlay label={`Loading ${selected ? fileName(selected) : "the file"}…`} />
      ) : file.isBinary || file.isTooLarge ? (
        <EmptyState
          title={file.isBinary ? "Binary file" : "File too large"}
          body={file.isBinary ? "Binary files can't be shown as a text diff." : "Files over 2 MB aren't shown."}
        />
      ) : (
        <Suspense fallback={<LoadingOverlay label="Opening the diff editor…" />}>
          <MonacoDiff path={file.path} original={file.original ?? ""} modified={file.modified ?? ""} />
        </Suspense>
      )}
    </div>
  );
}
