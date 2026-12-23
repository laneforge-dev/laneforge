import type { OverlapPage } from "../../../router/route";
import { navigate } from "../../../router/useRoute";

export function openOverlapPage(repositoryId: string, page: OverlapPage): void {
  navigate({ name: "repositories", repositoryId, tab: "overlap", ...(page === "overview" ? {} : { overlap: page }) });
}
