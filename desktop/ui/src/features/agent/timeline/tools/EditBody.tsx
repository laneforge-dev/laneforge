import { relativeToLane, type LaneContext } from "../../../../domain/timeline/laneFiles";
import { t, type MessageKey } from "@/i18n";
import { ChangeCounts } from "./ChangeCounts";
import type { FileEdit } from "../../../../domain/timeline/tools/FileEdit";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";
import { FilePathLink } from "./FilePathLink";
import { Badge } from "@/components/ui/badge";
import { InlineDiff } from "./InlineDiff";

const changeLabel: Record<FileEdit["change"], MessageKey> = {
  add: "agent.timeline.edit.change.add",
  update: "agent.timeline.edit.change.update",
  delete: "agent.timeline.edit.change.delete",
  move: "agent.timeline.edit.change.move"
};

interface EditBodyProps {
  detail: Extract<ToolDetail, { kind: "edit" }>;
  context: LaneContext | null;
}

export function EditBody({ detail, context }: EditBodyProps) {
  const shown = (path: string) => relativeToLane(context, path) ?? path;
  return (
    <div className="grid gap-3">
      {detail.files.map((file) => (
        <section key={file.path} aria-label={t("agent.timeline.edit.changesIn", { path: shown(file.path) })} className="grid min-w-0 gap-1">
          <div className="flex min-w-0 items-center gap-2">
            <Badge variant="secondary">{t(changeLabel[file.change])}</Badge>
            <FilePathLink path={file.path} context={context} />
            {file.movePath && (
              <>
                <span className="text-xs text-muted-foreground" aria-hidden="true">
                  →
                </span>
                <span className="sr-only">{t("agent.timeline.edit.movedTo")}</span>
                <FilePathLink path={file.movePath} context={context} />
              </>
            )}
            <span className="flex-1" />
            <ChangeCounts added={file.added} removed={file.removed} />
          </div>
          <InlineDiff lines={file.lines} path={file.movePath ?? file.path} label={t("agent.timeline.edit.diffOf", { path: shown(file.path) })} />
        </section>
      ))}
    </div>
  );
}
