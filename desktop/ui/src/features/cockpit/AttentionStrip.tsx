import type { PendingInput } from "../../api/types/pendingInputs";
import { Eyebrow } from "../../components/Eyebrow";
import { Hint } from "../../components/Hint";
import { shortAge } from "../../lib/format";
import type { LaneEntry } from "../repositories/laneModel";
import { laneKey } from "./cockpitLanes";

interface AttentionStripProps {
  inputs: PendingInput[];
  lanes: Map<string, LaneEntry>;
  now: number;
  onJump: (sessionId: string) => void;
}

const numberWords = ["No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];

function waitingSentence(count: number): string {
  const word = numberWords[count] ?? String(count);
  return `${word} ${count === 1 ? "lane is" : "lanes are"} waiting.`;
}

export function AttentionStrip({ inputs, lanes, now, onJump }: AttentionStripProps) {
  const waiting = new Set(inputs.flatMap((input) => {
    const lane = lanes.get(input.sessionId);
    return lane ? [laneKey(lane)] : [];
  })).size;
  return (
    <section className="mb-4 grid grid-cols-[minmax(0,.8fr)_repeat(2,minmax(0,1fr))] items-center gap-3 rounded-[var(--r-md)] border border-line border-l-[3px] border-l-brand bg-surface p-4 max-[780px]:grid-cols-1">
      <div className="grid gap-0.5">
        <Eyebrow>Needs you</Eyebrow>
        <strong>{waitingSentence(waiting)}</strong>
      </div>
      {inputs.slice(0, 2).map((input) => (
        <Hint key={input.id} label={input.title}>
          <button
            type="button"
            onClick={() => onJump(input.sessionId)}
            className="flex min-h-9 min-w-0 cursor-pointer items-center justify-between gap-2 overflow-hidden rounded-sm bg-raised px-3 text-left hover:shadow-[inset_0_0_0_100vmax_color-mix(in_srgb,var(--text)_7%,transparent)]"
          >
            <span className="min-w-0 flex-1 truncate">
              <span className="text-muted-foreground">{lanes.get(input.sessionId)?.name} · </span>
              {input.title}
            </span>
            <span className="flex-none text-[11px] text-muted-foreground">{shortAge(input.createdAt, now)}</span>
          </button>
        </Hint>
      ))}
    </section>
  );
}
