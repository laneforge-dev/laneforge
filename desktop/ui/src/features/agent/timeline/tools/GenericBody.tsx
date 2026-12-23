import { t } from "@/i18n";
import { KeyValueList } from "./KeyValueList";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface GenericBodyProps {
  detail: Extract<ToolDetail, { kind: "generic" }>;
}

export function GenericBody({ detail }: GenericBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      {detail.fields && <KeyValueList fields={detail.fields} />}
      {detail.text && <OutputBlock text={detail.text} label={t("agent.timeline.tool.input")} />}
      {detail.output && <OutputBlock text={detail.output} label={t("agent.timeline.tool.result")} />}
    </div>
  );
}
