import { Button } from "@/components/ui/button";
import { Callout } from "@/components/Callout";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import { loadAgentCatalog, type AgentCatalogState } from "../../domain/agentCatalog/agentCatalogStore";

export function CatalogPlaceholder({ state }: { state: AgentCatalogState }) {
  if (state.error) {
    return (
      <Callout
        role="alert"
        tone="error"
        title={t("settings.catalog.errorTitle")}
        action={
          <Button size="sm" disabled={state.loading} onClick={() => void loadAgentCatalog()}>
            {t("settings.catalog.retry")}
          </Button>
        }
      >
        {state.error}
      </Callout>
    );
  }

  return (
    <div aria-busy="true" className="grid gap-4">
      <p className="sr-only">{t("settings.agents.checking")}</p>
      <Skeleton className="h-[148px] rounded-lg" />
      <Skeleton className="h-[148px] rounded-lg" />
    </div>
  );
}
