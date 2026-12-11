import { useEffect, useRef } from "react";
import type { FileChecks } from "./DiffFolder";
import { folderItems, type FileTreeFolder } from "./fileTree";

const checkboxClass = "flex-none accent-[var(--accent)]";

export function FolderCheckbox({ folder, checks }: { folder: FileTreeFolder; checks: FileChecks }) {
  const input = useRef<HTMLInputElement>(null);
  const paths = folderItems(folder).map((file) => file.path);
  const count = paths.filter((path) => checks.checked.has(path)).length;
  const partly = count > 0 && count < paths.length;

  useEffect(() => {
    if (input.current) input.current.indeterminate = partly;
  }, [partly]);

  return (
    <input
      ref={input}
      type="checkbox"
      aria-label={checks.label(`${folder.path}/`)}
      aria-checked={partly ? "mixed" : count === paths.length}
      checked={count === paths.length}
      disabled={checks.disabled}
      onChange={() => checks.onCheck(paths, count !== paths.length)}
      className={checkboxClass}
    />
  );
}
