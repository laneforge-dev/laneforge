import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { TaskLabel } from "../../api/types/tasks";
import { Hint } from "../../components/Hint";

export function LabelsText({ labels, className, children }: { labels: TaskLabel[]; className: string; children: string }) {
  return (
    <Hint label={t("tasks.labels.trigger", { value: labels.map((label) => label.name).join(", ") })}>
      <span className={cn("text-[11px] whitespace-nowrap text-muted-foreground", className)}>{children}</span>
    </Hint>
  );
}
