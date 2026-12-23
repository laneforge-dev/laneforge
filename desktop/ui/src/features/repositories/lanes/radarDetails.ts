import type { DisplayText } from "../../../api/types/common";
import type { RadarSnapshot } from "../../../api/types/radar";

export function laneErrors(snapshot: RadarSnapshot | null): Map<string, DisplayText> {
  return new Map(
    (snapshot?.lanes ?? []).flatMap((lane) => (lane.error && lane.error.text !== "" ? [[lane.id, lane.error] as const] : []))
  );
}
