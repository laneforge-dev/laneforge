import { KeyValueList } from "./KeyValueList";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "./ToolDetail";

interface GenericBodyProps {
  detail: Extract<ToolDetail, { kind: "generic" }>;
}

export function GenericBody({ detail }: GenericBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      {detail.fields && <KeyValueList fields={detail.fields} />}
      {detail.text && <OutputBlock text={detail.text} label="Tool input" />}
      {detail.output && <OutputBlock text={detail.output} label="Tool result" />}
    </div>
  );
}
