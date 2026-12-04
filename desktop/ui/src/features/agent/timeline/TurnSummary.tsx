import { estimatedCostHint, formatCost, formatTokens } from "../../../lib/format";

interface TurnSummaryProps {
  costUsd: number | null;
  estimated?: boolean;
  inputTokens: number | null;
  outputTokens: number | null;
  cachedTokens?: number | null;
}

export function TurnSummary({ costUsd, estimated = false, inputTokens, outputTokens, cachedTokens = null }: TurnSummaryProps) {
  const tokens = inputTokens !== null || outputTokens !== null ? `${(inputTokens ?? 0) + (outputTokens ?? 0)} tokens` : null;
  return (
    <div className="text-xs text-muted-foreground">
      Turn finished
      {costUsd !== null && (
        <>
          {" · "}
          <span title={estimated ? estimatedCostHint : undefined}>{formatCost(costUsd, estimated)}</span>
        </>
      )}
      {tokens && ` · ${tokens}`}
      {cachedTokens !== null && cachedTokens > 0 && ` · ${formatTokens(cachedTokens)} from cache`}
    </div>
  );
}
