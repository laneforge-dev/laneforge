import type { FileChecks } from "./DiffFolder";
import { Checkbox } from "@/components/ui/checkbox";
import { folderItems, type FileTreeFolder } from "./fileTree";

export function FolderCheckbox({ folder, checks }: { folder: FileTreeFolder; checks: FileChecks }) {
  const paths = folderItems(folder).map((file) => file.path);
  const count = paths.filter((path) => checks.checked.has(path)).length;
  const partly = count > 0 && count < paths.length;

  return (
    <Checkbox
      aria-label={checks.label(`${folder.path}/`)}
      checked={partly ? "indeterminate" : count === paths.length}
      disabled={checks.disabled}
      onCheckedChange={() => checks.onCheck(paths, count !== paths.length)}
      className="flex-none"
    />
  );
}
