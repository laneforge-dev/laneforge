import { t } from "@/i18n";
import { closeResolveRequest, type ResolveRequest } from "../../domain/laneGit/resolveRequest";
import { useResolverText } from "../../domain/laneGit/useResolverText";
import { ConfirmDialog } from "../ConfirmDialog";

export function RequestedResolveDialog({ request, open }: { request: ResolveRequest; open: boolean }) {
  const { baseBranch, fileCount, lane, start } = request;
  const resolver = useResolverText(lane);
  const body =
    fileCount === null
      ? t("repositories.lane.git.resolver.mergingBody")
      : t("repositories.lane.git.resolver.body", { base: baseBranch, count: fileCount });

  return (
    <ConfirmDialog
      open={open}
      title={t("repositories.lane.git.resolver.title", { base: baseBranch })}
      body={[body, resolver].filter(Boolean).join(" ")}
      confirmLabel={t("radar.lanes.action.resolve")}
      onConfirm={() => {
        closeResolveRequest();
        void start();
      }}
      onCancel={closeResolveRequest}
    />
  );
}
