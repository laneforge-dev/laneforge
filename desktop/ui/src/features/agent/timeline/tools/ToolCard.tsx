import { useMemo } from "react";
import { Check, ShieldQuestion, X, type LucideIcon } from "lucide-react";
import { t, type MessageKey } from "@/i18n";
import { Hint } from "@/components/Hint";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { Disclosure } from "../Disclosure";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { normalizeTool } from "../../../../domain/timeline/tools/normalizeTool";
import { RawPayload } from "./RawPayload";
import { toolBody } from "./toolBodies";
import { ToolMedia } from "./ToolMedia";
import { ToolHeader } from "./ToolHeader";
import type { ToolPayload } from "../../../../domain/timeline/tools/ToolPayload";
import type { Approval } from "../chatRows";

interface ToolCardProps {
  payload: ToolPayload;
  context: LaneContext | null;
  approval?: Approval | null;
}

const approvalMarks: Record<Approval, { label: MessageKey; tone: StatusTone; icon: LucideIcon }> = {
  allowed: { label: "agent.timeline.approval.allowed", tone: "success", icon: Check },
  denied: { label: "agent.timeline.approval.denied", tone: "error", icon: X },
  pending: { label: "agent.timeline.approval.pending", tone: "warning", icon: ShieldQuestion }
};

function ApprovalMark({ approval }: { approval: Approval }) {
  const mark = approvalMarks[approval];
  const label = t(mark.label);
  return (
    <Hint label={label}>
      <span role="img" tabIndex={0} aria-label={label} data-approval={approval} className="inline-flex flex-none rounded-sm px-1 focus-ring">
        <StatusIcon tone={mark.tone} icon={mark.icon} className={approval === "pending" ? "size-3.5" : "size-3"} />
      </span>
    </Hint>
  );
}

export function ToolCard({ payload, context, approval = null }: ToolCardProps) {
  const tool = useMemo(
    () => normalizeTool(payload),
    [payload.name, payload.input, payload.result, payload.resultData, payload.isError]
  );
  const Body = toolBody(tool.detail.kind);
  return (
    <Disclosure
      tone={tool.isError ? "error" : "normal"}
      defaultOpen={(payload.media ?? []).some((entry) => entry.kind === "Image" || entry.sources.includes("Written"))}
      summary={<ToolHeader tool={tool} context={context} finished={payload.result !== null || payload.isError} />}
      trailing={approval && <ApprovalMark approval={approval} />}
    >
      {payload.media && payload.media.length > 0 && <ToolMedia media={payload.media} />}
      <Body detail={tool.detail} context={context} />
      <RawPayload input={payload.input} result={payload.result} resultData={payload.resultData} />
    </Disclosure>
  );
}
