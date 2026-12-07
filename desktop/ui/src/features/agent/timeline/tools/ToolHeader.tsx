import { Bot, FilePen, FileText, Globe, ListTodo, Plug, Search, SquareTerminal, Wrench, X, type LucideIcon } from "lucide-react";
import type { LaneContext } from "../laneFiles";
import { relativeToLane } from "../laneFiles";
import { ToolHeaderFacts } from "./ToolHeaderFacts";
import type { NormalizedTool } from "./NormalizedTool";
import type { ToolDetail } from "./ToolDetail";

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
}

export function ToolHeader({ tool, context }: ToolHeaderProps) {
  const Icon = icons[tool.detail.kind];
  const target = tool.detail.kind === "edit" && tool.detail.files.length === 1 && tool.target
    ? (relativeToLane(context, tool.target) ?? tool.target)
    : tool.target;
  return (
    <span className="flex min-w-0 flex-1 items-center gap-2">
      <Icon className="size-3.5 flex-none text-muted-foreground" strokeWidth={1.8} aria-hidden="true" />
      <strong className="flex-none font-semibold">{tool.label}</strong>{" "}
      {target && <span className="min-w-0 truncate font-mono text-xs text-muted-foreground">{target}</span>}{" "}
      <span className="flex-1" />
      <ToolHeaderFacts detail={tool.detail} />{" "}
      {tool.isError && (
        <small className="inline-flex flex-none items-center gap-1 text-warn">
          <X className="size-3" aria-hidden="true" />
          failed
        </small>
      )}
    </span>
  );
}
