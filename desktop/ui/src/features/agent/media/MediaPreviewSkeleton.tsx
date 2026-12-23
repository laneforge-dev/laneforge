import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";

const lineWidths = ["w-3/5", "w-4/5", "w-2/3", "w-11/12", "w-1/2", "w-3/4"];

export function MediaPreviewSkeleton() {
  return (
    <div role="status" aria-label={t("agent.media.loadingPreview")} className="grid size-full content-start gap-2.5 p-4">
      {lineWidths.map((width, index) => (
        <Skeleton key={index} className={`h-3 ${width}`} />
      ))}
    </div>
  );
}
