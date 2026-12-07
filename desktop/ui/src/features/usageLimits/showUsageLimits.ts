import { toast } from "sonner";
import type { AgentVendor } from "../../api/types/agents";
import { usageSummary } from "./usageLimitFormat";
import { loadUsageLimits, snapshotFor, usageLimitsStore } from "./usageLimitsStore";

export async function showUsageLimits(vendor: AgentVendor): Promise<void> {
  if (!usageLimitsStore.get().loaded) {
    await loadUsageLimits();
  }

  const state = usageLimitsStore.get();
  const snapshot = snapshotFor(state, vendor);
  if (!snapshot && state.error) {
    toast.error(state.error);
    return;
  }

  toast(usageSummary(snapshot, Date.now()));
}
