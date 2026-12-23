import { Bot, FilePen, FileText, Globe, ListTodo, Plug, Search, SquareTerminal, Wrench, X, type LucideIcon } from "lucide-react";
import { t } from "@/i18n";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { relativeToLane } from "../../../../domain/timeline/laneFiles";
import { ToolHeaderFacts } from "./ToolHeaderFacts";
import type { NormalizedTool } from "../../../../domain/timeline/tools/NormalizedTool";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";
import { StatusIcon } from "@/components/StatusIcon";
import { Hint } from "@/components/Hint";
import { AnimatedValue } from "@/components/motion";
import { cn } from "@/lib/utils";

const icons: Record<ToolDetail["kind"], LucideIcon> = {
  edit: FilePen,
  command: SquareTerminal,
  read: FileText,
  search: Search,
  web: Globe,
  mcp: Plug,
  task: Bot,
  todo: ListTodo,
  generic: Wrench
};

interface ToolHeaderProps {
  tool: NormalizedTool;
  context: LaneContext | null;
  finished?: boolean;
}

export function ToolHeader({ tool, context, finished = true }: ToolHeaderProps) {
  const Icon = icons[tool.detail.kind];
  const status = tool.isError ? "error" : finished ? "done" : "running";
  const target = tool.detail.kind === "edit" && tool.detail.files.length === 1 && tool.target
    ? (relativeToLane(context, tool.target) ?? tool.target)
    : tool.target;
  return (
    <span className="flex min-w-0 flex-1 items-center gap-2">
      <AnimatedValue value={status} className="flex-none leading-none">
        <Icon className="size-3.5 text-muted-foreground" strokeWidth={1.8} aria-hidden="true" />
      </AnimatedValue>
      <span className="flex-none text-text">{tool.label}</span>{" "}
      {target && (
        <Hint label={<span className="font-mono [overflow-wrap:anywhere]">{target}</span>}>
          <span className="min-w-0 truncate font-mono text-xs text-muted-foreground">{target}</span>
        </Hint>
      )}{" "}
      <span className="flex-1" />
      <ToolHeaderFacts detail={tool.detail} />{" "}
      <AnimatedValue value={tool.isError} motion="fade" className={cn("flex-none", !tool.isError && "hidden")}>
        {tool.isError && (
          <small className="inline-flex items-center gap-1 text-muted-foreground">
            <StatusIcon tone="error" icon={X} className="size-3" />
            {t("agent.timeline.tool.failed")}
          </small>
        )}
      </AnimatedValue>
    </span>
  );
}
