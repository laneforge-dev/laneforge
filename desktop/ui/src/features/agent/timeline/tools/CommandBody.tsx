import { t } from "@/i18n";
import { CodeBlock } from "@/components/Code";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface CommandBodyProps {
  detail: Extract<ToolDetail, { kind: "command" }>;
}

export function CommandBody({ detail }: CommandBodyProps) {
  const multiline = detail.command.includes("\n");
  return (
    <div className="grid min-w-0 gap-1">
      {(detail.description || detail.cwd) && (
        <p className="m-0 flex min-w-0 flex-wrap gap-x-3 text-xs text-muted-foreground">
          {detail.description && <span>{detail.description}</span>}
          {detail.cwd && <span className="truncate font-mono">{t("agent.timeline.tool.inPath", { path: detail.cwd })}</span>}
        </p>
      )}
      {multiline && <CodeBlock className="max-h-80" aria-label={t("agent.timeline.tool.command")}>{detail.command}</CodeBlock>}
      {detail.output ? (
        <OutputBlock text={detail.output} label={t("agent.timeline.tool.commandOutput")} previewLines={5} />
      ) : (
        <p className="m-0 text-xs text-muted-foreground">{t("agent.timeline.tool.noOutput")}</p>
      )}
    </div>
  );
}
