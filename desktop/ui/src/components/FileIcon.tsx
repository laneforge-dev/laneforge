import { Database, File, FileCode, FileCog, FileImage, FileJson, FileLock, FileTerminal, FileText, Folder, FolderOpen, type LucideIcon, type LucideProps } from "lucide-react";
import { cn } from "@/lib/utils";
import { fileKind, type FileKind } from "./fileKind";

type FileIconProps = Omit<LucideProps, "ref"> &
  ({ path: string; folder?: never; open?: never } | { folder: true; open?: boolean; path?: never });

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

export function FileIcon({ path, folder, open = false, className, ...props }: FileIconProps) {
  const classes = cn("size-3.5 shrink-0 text-muted-foreground", className);
  if (folder) {
    const FolderGlyph = open ? FolderOpen : Folder;
    return <FolderGlyph className={classes} aria-hidden="true" data-kind="folder" data-open={open} {...props} />;
  }
  const kind = fileKind(path);
  const Glyph = icons[kind];
  return <Glyph className={classes} aria-hidden="true" data-kind={kind} {...props} />;
}
