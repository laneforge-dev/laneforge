import { Database, File, FileCode, FileCog, FileImage, FileJson, FileLock, FileTerminal, FileText, type LucideIcon } from "lucide-react";
import { fileKind, type FileKind } from "./fileKind";

interface FileIconProps {
  path: string;
  className?: string;
}

const icons: Record<FileKind, LucideIcon> = {
  code: FileCode,
  data: FileJson,
  doc: FileText,
  config: FileCog,
  image: FileImage,
  script: FileTerminal,
  lock: FileLock,
  database: Database,
  other: File
};

export function FileIcon({ path, className }: FileIconProps) {
  const Icon = icons[fileKind(path)];
  return <Icon className={className ?? "size-3.5 shrink-0 text-muted-foreground"} aria-hidden="true" data-kind={fileKind(path)} />;
}
