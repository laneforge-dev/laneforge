import type { AgentSession } from "../../api/types/agents";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { EarlierRun } from "./EarlierRun";
import { RunDivider } from "./RunDivider";

interface EarlierRunsProps {
  runs: AgentSession[];
  latest: AgentSession;
  context: LaneContext | null;
  focusRunId: string | null;
  focusSequence: number | null;
}

export function EarlierRuns({ runs, latest, context, focusRunId, focusSequence }: EarlierRunsProps) {
  if (runs.length === 0) {
    return null;
  }

  return (
    <>
      {runs.map((run, index) => (
        <EarlierRun
          key={run.id}
          run={run}
          number={index + 1}
          context={context}
          focused={run.id === focusRunId}
          focusSequence={run.id === focusRunId ? focusSequence : null}
        />
      ))}
      <RunDivider run={latest} number={runs.length + 1} />
    </>
  );
}
