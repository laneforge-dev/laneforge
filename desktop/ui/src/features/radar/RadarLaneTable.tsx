import { agentShortLabel } from "../agentCatalog/agentCatalogStore";
import type { PendingInput } from "../../api/types/pendingInputs";
import { RiskTag } from "../../components/RiskTag";
import { shortAge } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { sessionState } from "../agents/sessionState";
import { DeleteLaneButton } from "./DeleteLaneButton";
import type { RadarLaneModel } from "./workspaceRadar";

interface RadarLaneTableProps {
  repositoryId: string;
  lanes: RadarLaneModel[];
  pending: Map<string, PendingInput>;
  now: number;
}

const cellClass = "overflow-hidden border-b border-line px-3 py-4 text-ellipsis whitespace-nowrap";

export function RadarLaneTable({ repositoryId, lanes, pending, now }: RadarLaneTableProps) {
  return (
    <div className="overflow-x-auto rounded-[var(--r-md)] border border-line bg-surface p-4">
      <table className="w-full table-fixed border-collapse text-left">
        <thead>
          <tr className="text-[11px] text-muted-foreground">
            <th className="w-[26%] border-b border-line-strong p-3 font-medium">Lane</th>
            <th className="w-[10%] border-b border-line-strong p-3 font-medium">Agent</th>
            <th className="w-[8%] border-b border-line-strong p-3 font-medium">Files</th>
            <th className="w-[20%] border-b border-line-strong p-3 font-medium">State</th>
            <th className="border-b border-line-strong p-3 font-medium">Overlaps with</th>
            <th className="w-[10%] border-b border-line-strong p-3 font-medium">Updated</th>
            <th className="w-[56px] border-b border-line-strong p-3 font-medium">
              <span className="sr-only">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody className="[&>tr:last-child>td]:border-b-0">
          {lanes.map((lane) => (
            <tr
              key={lane.id}
              className="cursor-pointer hover:bg-raised"
              onClick={() => navigate({ name: "lane", view: "chat", repositoryId, laneId: lane.id, path: null })}
            >
              <td className={`${cellClass} min-w-[190px]`}>
                <strong>{lane.label}</strong>
                <small className="mt-[3px] block font-mono text-muted-foreground">{lane.branch}</small>
              </td>
              <td className={cellClass}>{lane.agent ? agentShortLabel(lane.agent.agentId) : lane.isMain ? "You" : "—"}</td>
              <td className={cellClass}>{lane.fileCount}</td>
              <td className={cellClass}>{lane.agent ? sessionState(lane.agent, pending.get(lane.agent.id)).label : lane.isMain ? "Local changes" : "No agent"}</td>
              <td className={`${cellClass} whitespace-normal`}>
                {lane.fileCount === 0 ? (
                  <span className="text-muted-foreground">No changes yet</span>
                ) : lane.overlapsWith.length > 0 ? (
                  <>
                    <RiskTag level={lane.risk ?? "low"} className="mr-2">
                      {lane.risk === "high" ? "High" : "Low"}
                    </RiskTag>
                    {lane.overlapsWith.join(", ")}
                  </>
                ) : (
                  <span className="text-muted-foreground">Clear</span>
                )}
              </td>
              <td className={cellClass}>{lane.agent ? shortAge(lane.agent.updatedAt, now) : "—"}</td>
              <td className={`${cellClass} text-right`}>
                <DeleteLaneButton repositoryId={repositoryId} lane={lane} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
