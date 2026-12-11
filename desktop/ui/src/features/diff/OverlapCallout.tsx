import { Button } from "@/components/ui/button";
import { navigate } from "../../router/useRoute";

interface OverlapCalloutProps {
  repositoryId: string;
  path: string;
  lanes: { laneId: string; laneName: string }[];
}

export function OverlapCallout({ repositoryId, path, lanes }: OverlapCalloutProps) {
  const names = lanes.map((lane) => lane.laneName).join(", ");
  return (
    <div className="grid gap-2 rounded-[var(--r-md)] border border-[color-mix(in_srgb,var(--accent)_45%,var(--line))] bg-brand-soft p-4">
      <strong>This file also changed in {names}</strong>
      <p className="text-muted-foreground">Whichever lane merges second has to reconcile these changes.</p>
      <div className="mt-1 flex flex-wrap gap-2">
        {lanes.map((lane) => (
          <Button key={lane.laneId} onClick={() => navigate({ name: "lane", view: "diff", repositoryId, laneId: lane.laneId, path })}>
            Show {lane.laneName}
          </Button>
        ))}
        <Button variant="default" onClick={() => navigate({ name: "repositories", repositoryId })}>
          Open in Radar
        </Button>
      </div>
    </div>
  );
}
