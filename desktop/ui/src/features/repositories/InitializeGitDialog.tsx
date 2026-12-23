import { ConfirmDialog } from "../../components/ConfirmDialog";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { useStore } from "../../state/createStore";
import { uiStore } from "../../state/stores";
import { closeInitializeGit, initializeGitAndImport } from "../../domain/repositories/importSessions";
import { InlineCode } from "../../components/Code";
import { t } from "@/i18n";

const gitInitCommand = "git init";

export function InitializeGitDialog() {
  const openRequest = useStore(uiStore).initializeGit;
  const request = useRetainedValue(openRequest);
  const count = request?.importKeys.length ?? 0;

  return (
    <ConfirmDialog
      open={openRequest !== null}
      title={t("repositories.initGit.title")}
      body={t("repositories.initGit.body", { path: request?.path ?? "" })}
      detail={
        <p>
          {t("repositories.initGit.detailRuns")} <InlineCode>{gitInitCommand}</InlineCode>
          {t("repositories.initGit.detailCommits")}
          {count > 0 && ` ${t("repositories.initGit.thenImports", { count })}`}
        </p>
      }
      confirmLabel={t("repositories.initGit.confirm")}
      onCancel={closeInitializeGit}
      onConfirm={() => {
        if (request) {
          void initializeGitAndImport(request.path, request.importKeys);
        }
      }}
    />
  );
}
