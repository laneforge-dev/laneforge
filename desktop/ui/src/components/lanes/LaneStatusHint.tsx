import { useCallback, type ReactNode } from "react";
import { t, type MessageKey } from "@/i18n";
import type { PendingInput, PendingInputKind } from "../../api/types/pendingInputs";
import { laneStatusLabel, type LaneEntry, type LaneStatus } from "../../domain/lanes/laneModel";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import { useStoreSelector } from "../../state/createStore";
import { Hint } from "../Hint";

const waitingReasons: Record<PendingInputKind, MessageKey> = {
  Approval: "home.waiting.Approval",
  Question: "home.waiting.Question",
  Elicitation: "home.waiting.Elicitation",
  Plan: "home.waiting.Plan"
};

const statusReasons: Record<Exclude<LaneStatus, "waiting" | "idle">, MessageKey> = {
  running: "lane.reason.running",
  unread: "lane.reason.unread",
  failed: "lane.reason.failed",
  deleting: "lane.reason.deleting"
};

function laneStatusReason(lane: Pick<LaneEntry, "status" | "runs">, waitingKind: PendingInputKind | undefined): string {
  switch (lane.status) {
    case "waiting":
      return t(waitingKind ? waitingReasons[waitingKind] : "lane.reason.waiting");
    case "idle":
      return t(lane.runs.length > 0 ? "lane.reason.idle" : "lane.reason.noAgent");
    default:
      return t(statusReasons[lane.status]);
  }
}

function laneStatusHint(lane: Pick<LaneEntry, "status" | "runs">, waitingKind: PendingInputKind | undefined): string {
  return t("lane.statusHint", { status: laneStatusLabel(lane.status), reason: laneStatusReason(lane, waitingKind) });
}

function useWaitingKind(lane: LaneEntry): PendingInputKind | undefined {
  const select = useCallback(
    (inputs: PendingInput[]) => {
      if (lane.status !== "waiting") {
        return undefined;
      }

      const runs = new Set(lane.runs.map((run) => run.id));
      return inputs.find((input) => runs.has(input.sessionId))?.kind;
    },
    [lane]
  );
  return useStoreSelector(pendingInputsStore, select);
}

interface LaneStatusHintProps {
  lane: LaneEntry;
  label?: string | null;
  side?: "top" | "right" | "bottom" | "left";
  children: ReactNode;
}

export function LaneStatusHint({ lane, label, side, children }: LaneStatusHintProps) {
  const waitingKind = useWaitingKind(lane);
  return (
    <Hint label={label ?? laneStatusHint(lane, waitingKind)} side={side}>
      <span data-lane-status-hint="" className="-m-1 inline-flex flex-none items-center p-1">
        {children}
      </span>
    </Hint>
  );
}
