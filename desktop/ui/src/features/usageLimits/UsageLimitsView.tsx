import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { UsageLimitsCard } from "./UsageLimitsCard";
import { useClock } from "./useClock";
import { useUsageLimits } from "./usageLimitsStore";

export function UsageLimitsView() {
  const { agents, loading, error, refreshing } = useUsageLimits();
  const now = useClock();

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title="Limits" subtitle="Account-wide limits, shared by all sessions of each agent" />
      <Page className="max-w-[720px]">
        <div className="grid gap-4" aria-busy={loading}>
          {error && (
            <p role="alert" className="text-warn">
              {error}
            </p>
          )}
          {agents.length === 0 && !error && <p className="text-muted-foreground">{loading ? "Loading limits…" : "No limits yet."}</p>}
          {agents.map((snapshot) => (
            <UsageLimitsCard key={snapshot.agentId} snapshot={snapshot} refreshing={refreshing.includes(snapshot.agentId)} now={now} />
          ))}
          <p className="text-[11px] text-muted-foreground">
            Limits come from your Claude and Codex accounts. Local token totals are on the Costs page and are not a quota.
          </p>
        </div>
      </Page>
    </section>
  );
}
