import type { ComponentType } from "react";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { CommandBody } from "./CommandBody";
import { EditBody } from "./EditBody";
import { GenericBody } from "./GenericBody";
import { McpBody } from "./McpBody";
import { ReadBody } from "./ReadBody";
import { SearchBody } from "./SearchBody";
import { TaskBody } from "./TaskBody";
import { TodoBody } from "./TodoBody";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";
import { WebBody } from "./WebBody";

type BodyFor<Kind extends ToolDetail["kind"]> = ComponentType<{
  detail: Extract<ToolDetail, { kind: Kind }>;
  context: LaneContext | null;
}>;

const bodies: { [Kind in ToolDetail["kind"]]: BodyFor<Kind> } = {
  edit: EditBody,
  command: CommandBody,
  read: ReadBody,
  search: SearchBody,
  web: WebBody,
  mcp: McpBody,
  task: TaskBody,
  todo: TodoBody,
  generic: GenericBody
};

export function toolBody(kind: ToolDetail["kind"]): ComponentType<{ detail: ToolDetail; context: LaneContext | null }> {
  return bodies[kind] as ComponentType<{ detail: ToolDetail; context: LaneContext | null }>;
}
