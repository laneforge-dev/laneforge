import { registerResync } from "../../state/serverEvents";
import { loadUsageLimits, usageLimitsStore } from "./usageLimitsStore";

export function registerUsageLimitsEvents(): void {
  registerResync(() => {
    if (usageLimitsStore.get().loaded) {
      void loadUsageLimits();
    }
  });
}
