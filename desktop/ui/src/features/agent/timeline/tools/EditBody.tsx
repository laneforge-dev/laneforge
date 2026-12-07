import type { LaneContext } from "../laneFiles";
import { ChangeCounts } from "./ChangeCounts";
import type { FileEdit } from "./FileEdit";
import type { ToolDetail } from "./ToolDetail";
import { FilePathLink } from "./FilePathLink";
import { InlineDiff } from "./InlineDiff";

const changeLabel: Record<FileEdit["change"], string> = {
  add: "Added",
  update: "Modified",
  delete: "Deleted",
  move: "Moved"
};

interface EditBodyProps {
  detail: Extract<ToolDetail, { kind: "edit" }>;
  context: LaneContext | null;
}

export function EditBody({ detail, context }: EditBodyProps) {
  return (
    <div className="grid gap-3">
      {detail.files.map((file) => (
        <section key={file.path} aria-label={`Changes in ${file.path}`} className="grid min-w-0 gap-1">
          <div className="flex min-w-0 items-center gap-2">
            <span className="flex-none rounded-[4px] bg-soft px-1.5 text-xs text-muted-foreground">{changeLabel[file.change]}</span>
            <FilePathLink path={file.path} context={context} />
            {file.movePath && (
              <>
                <span className="text-xs text-muted-foreground" aria-hidden="true">
                  →
                </span>
                <span className="sr-only">to</span>
                <FilePathLink path={file.movePath} context={context} />
              </>
            )}
            <span className="flex-1" />
            <ChangeCounts added={file.added} removed={file.removed} />
          </div>
          <InlineDiff lines={file.lines} path={file.movePath ?? file.path} label={`Diff of ${file.path}`} />
        </section>
      ))}
    </div>
  );
}
