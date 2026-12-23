import { preloadableLazy } from "@/lib/preloadableLazy";
import type { ExpandedMonacoDiffProps } from "./ExpandedMonacoDiff";
import type { MonacoDiffProps } from "./MonacoDiff";

export const MonacoDiff = preloadableLazy<MonacoDiffProps>(() => import("./MonacoDiff").then((module) => module.default));
export const ExpandedMonacoDiff = preloadableLazy<ExpandedMonacoDiffProps>(() => import("./ExpandedMonacoDiff").then((module) => module.default));

export function preloadDiffEditors(): void {
  void MonacoDiff.preload().catch(() => undefined);
  void ExpandedMonacoDiff.preload().catch(() => undefined);
}
