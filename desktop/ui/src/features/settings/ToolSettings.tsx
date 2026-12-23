import { DisplayText, t } from "@/i18n";
import { useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { gitHubProblem, gitProblem } from "./agentProblems";
import { CatalogPlaceholder } from "./CatalogPlaceholder";
import { DetailRow, ProblemRow, ToolCard } from "./ToolCard";

export function ToolSettings() {
  const state = useAgentCatalog();
  const tools = state.catalog?.tools ?? null;

  if (!tools) {
    return <CatalogPlaceholder state={state} />;
  }

  const git = gitProblem(tools);
  const gitHub = gitHubProblem(tools);

  return (
    <div className="grid gap-8">
      <ToolCard
        name={t("settings.tools.git")}
        version={tools.git.version}
        status={git ? "attention" : "ready"}
        info={t("settings.tools.gitInfo")}
        problems={git && <ProblemRow title={git} detail={<DisplayText value={tools.git.message} />} />}
      >
        <DetailRow label={t("settings.tools.executable")}>
          {tools.git.executablePath ? (
            <span className="font-mono text-[12px]">{tools.git.executablePath}</span>
          ) : (
            <span className="text-muted-foreground">{t("settings.executable.notFoundShort")}</span>
          )}
        </DetailRow>
      </ToolCard>
      <ToolCard
        name={t("settings.tools.gitHub")}
        version={tools.gitHub.version}
        status={gitHub ? "attention" : "ready"}
        info={t("settings.tools.gitHubInfo")}
        problems={
          gitHub && (
            <ProblemRow
              title={gitHub}
              detail={tools.gitHub.found ? t("settings.tools.gitHubSignInDetail") : t("settings.tools.gitHubInstallDetail")}
            />
          )
        }
      >
        <DetailRow label={t("settings.tools.account")} info={t("settings.tools.accountInfo")}>
          {tools.gitHub.account ?? <span className="text-muted-foreground">{t("settings.tools.noAccount")}</span>}
        </DetailRow>
      </ToolCard>
    </div>
  );
}
