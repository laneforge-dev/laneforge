import type { ReactNode } from "react";
import { t } from "@/i18n";
import type { DiffFileContent } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { diffFileLimitMegabytes } from "./diffLimits";
import { fileName } from "./fileTree";

interface DiffFileBodyProps {
  file: DiffFileContent | null;
  selected: string | null;
  error: string | null;
  children: (file: DiffFileContent) => ReactNode;
}

export function DiffFileBody({ file, selected, error, children }: DiffFileBodyProps) {
  if (error) {
    return <EmptyState title={t("diff.fileUnavailable")} body={error} />;
  }

  if (!file) {
    return <LoadingOverlay label={selected ? t("diff.loadingFile", { file: fileName(selected) }) : t("diff.loadingAnyFile")} />;
  }

  if (file.isBinary) {
    return <EmptyState title={t("diff.binary.title")} body={t("diff.binary.body")} />;
  }

  if (file.isTooLarge) {
    return <EmptyState title={t("diff.tooLarge.title")} body={t("diff.tooLarge.body", { size: diffFileLimitMegabytes })} />;
  }

  if (!file.original && !file.modified) {
    return <EmptyState title={t("diff.emptyFile.title")} body={t("diff.emptyFile.body")} />;
  }

  return children(file);
}
