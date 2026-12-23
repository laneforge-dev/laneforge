import { cn } from "@/lib/utils";

interface PathTextProps {
  path: string;
  fullPath?: string;
  className?: string;
}

function splitPath(path: string): { folder: string; name: string } {
  const trimmed = path.replace(/[\\/]+$/, "");
  const index = Math.max(trimmed.lastIndexOf("/"), trimmed.lastIndexOf("\\"));
  return index < 0 ? { folder: "", name: trimmed } : { folder: trimmed.slice(0, index + 1), name: trimmed.slice(index + 1) };
}

export function PathText({ path, fullPath, className }: PathTextProps) {
  const { folder, name } = splitPath(path);
  return (
    <span data-slot="path-text" title={fullPath} className={cn("inline-flex min-w-0 max-w-full font-mono", className)}>
      {folder && (
        <span className="min-w-0 shrink-[9999] truncate text-left [direction:rtl]">
          <bdi>{folder}</bdi>
        </span>
      )}
      <span className="min-w-0 shrink truncate">{name}</span>
    </span>
  );
}
