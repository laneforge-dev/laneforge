import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { TaskLabel } from "../../api/types/tasks";
import { LabelsText } from "./LabelsText";
import { LabelChip } from "./taskParts";

export function RowLabels({ labels }: { labels: TaskLabel[] }) {
  const [first, second] = labels;
  return (
    <span className="@container/labels min-w-0">
      <span data-task-labels="" className="grid auto-cols-[minmax(0,max-content)] grid-flow-col items-center justify-start gap-1.5">
        {first && <LabelChip label={first} className={cn(second && "@max-[90px]/labels:hidden")} />}
        {second && (
          <>
            <LabelChip label={second} className="hidden @min-[150px]/labels:inline-flex" />
            <LabelsText labels={labels} className="@min-[90px]/labels:hidden">
              {t("tasks.labels.count", { count: labels.length })}
            </LabelsText>
            <LabelsText labels={labels} className="hidden @min-[90px]/labels:inline @min-[150px]/labels:hidden">
              {t("tasks.list.moreLabels", { count: labels.length - 1 })}
            </LabelsText>
          </>
        )}
        {labels.length > 2 && (
          <LabelsText labels={labels} className="hidden @min-[150px]/labels:inline">
            {t("tasks.list.moreLabels", { count: labels.length - 2 })}
          </LabelsText>
        )}
      </span>
    </span>
  );
}
