import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";

export function PageSkeleton() {
  return (
    <section aria-busy="true" aria-label={t("common.loading")} className="flex h-full min-w-0 flex-col">
      <div className="flex h-[var(--page-header-height)] flex-none items-center gap-3 border-b border-divider px-4">
        <div className="grid gap-2">
          <Skeleton className="h-4 w-40" />
          <Skeleton className="h-3 w-64" />
        </div>
      </div>
      <div className="grid gap-4 p-[clamp(20px,3vw,32px)]">
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-48 w-full" />
      </div>
    </section>
  );
}
