import { Folder, FolderOpen } from "lucide-react";

interface FolderIconProps {
  open: boolean;
  className?: string;
}

export function FolderIcon({ open, className }: FolderIconProps) {
  const Icon = open ? FolderOpen : Folder;
  return <Icon className={className ?? "size-3.5 shrink-0 text-muted-foreground"} aria-hidden="true" />;
}
