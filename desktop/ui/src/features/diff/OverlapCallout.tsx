import { FolderGit2, GitCompareArrows } from "lucide-react";
import { IconAction } from "@/components/IconAction";
import { t } from "@/i18n";
import { navigate } from "../../router/useRoute";
import { Callout } from "@/components/Callout";

interface OverlapCalloutProps {
  repositoryId: string;
  path: string;
  lanes: { laneId: string; laneName: string }[];
}

export function OverlapCallout({ repositoryId, path, lanes }: OverlapCalloutProps) {
  const names = lanes.map((lane) => lane.laneName).join(", ");
  return (
    <Callout
      role="note"
      tone="warning"
      title={t("diff.overlap.title", { lanes: names })}
      action={
        <>
          {lanes.map((lane) => (
            <IconAction key={lane.laneId} label={t("diff.overlap.show", { lane: lane.laneName })} size="icon-sm" onClick={() => navigate({ name: "lane", view: "diff", repositoryId, laneId: lane.laneId, path })}>
              <GitCompareArrows aria-hidden="true" />
            </IconAction>
          ))}
          <IconAction label={t("diff.overlap.openRadar")} size="icon-sm" onClick={() => navigate({ name: "repositories", repositoryId })}>
            <FolderGit2 aria-hidden="true" />
          </IconAction>
        </>
      }
    >
      {t("diff.overlap.body")}
    </Callout>
  );
}
