import { estimatedCostHint, formatCost, formatCount, formatTokens } from "../../../lib/format";
import { Hint } from "../../../components/Hint";
import { modelDisplayName } from "../../../domain/agentModels/agentModels";
import { t } from "@/i18n";

interface TurnSummaryProps {
  costUsd: number | null;
  estimated?: boolean;
  inputTokens: number | null;
  outputTokens: number | null;
  cachedTokens?: number | null;
  stopped?: boolean;
  failed?: boolean;
  substituteModel?: string | null;
}

export function TurnSummary({ costUsd, estimated = false, inputTokens, outputTokens, cachedTokens = null, stopped = false, failed = false, substituteModel }: TurnSummaryProps) {
  const totalTokens = (inputTokens ?? 0) + (outputTokens ?? 0);
  const tokens = totalTokens > 0 ? t("agent.timeline.turn.tokens", { tokens: formatCount(totalTokens) }) : null;
  return (
    <div className="text-xs text-muted-foreground">
      {t(failed ? "agent.timeline.turn.failed" : stopped ? "agent.timeline.turn.stopped" : "agent.timeline.turn.finished")}
      {substituteModel && (
        <>
          {" · "}
          <Hint label={t("agent.timeline.turn.substituteModelHint")}>
            <span data-turn-model="">{t("agent.timeline.turn.substituteModel", { model: modelDisplayName(substituteModel) })}</span>
          </Hint>
        </>
      )}
      {costUsd !== null && (
        <>
          {" · "}
          {estimated ? (
            <Hint label={estimatedCostHint()}>
              <span data-turn-cost="">{formatCost(costUsd, estimated)}</span>
            </Hint>
          ) : (
            formatCost(costUsd, estimated)
          )}
        </>
      )}
      {tokens && (
        <>
          {" · "}
          <Hint label={t("agent.timeline.turn.tokensHint", { input: formatCount(inputTokens ?? 0), output: formatCount(outputTokens ?? 0) })}>
            <span data-turn-tokens="">{tokens}</span>
          </Hint>
        </>
      )}
      {cachedTokens !== null && cachedTokens > 0 && ` · ${t("agent.timeline.turn.cached", { tokens: formatTokens(cachedTokens) })}`}
    </div>
  );
}
