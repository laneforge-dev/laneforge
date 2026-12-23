import { t } from "@/i18n";
import { prettyJson } from "../../../../domain/timeline/tools/jsonValues";
import { KeyValueList } from "./KeyValueList";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface McpBodyProps {
  detail: Extract<ToolDetail, { kind: "mcp" }>;
}

export function McpBody({ detail }: McpBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      <p className="m-0 text-xs text-muted-foreground">
        {detail.server ? `MCP server ${detail.server}, tool ${detail.tool}` : `Tool ${detail.tool}`}
      </p>
      <KeyValueList fields={detail.fields} />
      {detail.output && <OutputBlock text={prettyJson(detail.output)} label={t("agent.timeline.tool.result")} />}
    </div>
  );
}
