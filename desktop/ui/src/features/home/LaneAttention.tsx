import { GitCompareArrows, GitMerge, ListChecks, MessageCircleQuestion, ShieldAlert, type LucideIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { t, type MessageKey } from "@/i18n";
import type { PendingInputKind } from "../../api/types/pendingInputs";
import { Hint } from "../../components/Hint";
import { detectedHint, waitingHint } from "../../lib/format";
import { plainPreview } from "../../lib/plainText";
import { baseConflictText, mergeConflictText } from "../../domain/radar/baseConflicts";
import { type AttentionItem } from "../../domain/pendingInputs/attentionItems";

const inputKinds: Record<PendingInputKind, MessageKey> = {
  Approval: "home.attention.approval",
  Question: "home.attention.question",
  Elicitation: "home.attention.input",
  Plan: "home.attention.plan"
};

function itemKind(item: AttentionItem): string {
  switch (item.kind) {
    case "input":
      return t(inputKinds[item.input.kind]);
    case "overlap":
      return t("home.attention.overlap");
    default:
      return t("home.attention.conflict");
  }
}

const inputIcons: Record<PendingInputKind, { tone: StatusTone; icon: LucideIcon }> = {
  Approval: { tone: "warning", icon: ShieldAlert },
  Question: { tone: "info", icon: MessageCircleQuestion },
  Elicitation: { tone: "info", icon: MessageCircleQuestion },
  Plan: { tone: "info", icon: ListChecks }
};

function itemIcon(item: AttentionItem): { tone: StatusTone; icon: LucideIcon } {
  switch (item.kind) {
    case "input":
      return inputIcons[item.input.kind];
    case "overlap":
      return { tone: "info", icon: GitCompareArrows };
    default:
      return { tone: "error", icon: GitMerge };
  }
}

function itemTitle(item: AttentionItem): string {
  switch (item.kind) {
    case "input":
      return plainPreview(item.input.title);
    case "baseConflict":
      return baseConflictText(item.conflict);
    case "mergeConflict":
      return mergeConflictText(item.conflict);
    case "overlap":
      return t("home.attention.overlapTitle", { count: item.overlap.paths.length });
  }
}

function itemTime(item: AttentionItem, now: number): string {
  return item.kind === "input" ? waitingHint(item.at, now) : detectedHint(item.at, now);
}

interface LaneAttentionButtonProps {
  items: AttentionItem[];
  now: number;
  onSelect: (item: AttentionItem) => void;
}

export function LaneAttentionButton({ items, now, onSelect }: LaneAttentionButtonProps) {
  const [first] = items;
  if (!first) {
    return null;
  }

  const { tone, icon } = itemIcon(first);
  const label = items.map((item) => `${itemKind(item)}: ${itemTitle(item)}`).join(", ");
  return (
    <Hint
      label={
        <span className="grid gap-1.5">
          {items.map((item) => (
            <span key={item.key} className="grid gap-0.5">
              <span>{itemTitle(item)}</span>
              <span className="tooltip-secondary">
                {itemKind(item)} · {itemTime(item, now)}
              </span>
            </span>
          ))}
        </span>
      }
    >
      <Button
        size="xs"
        variant="outline"
        data-lane-attention=""
        onClick={() => onSelect(first)}
        className="gap-1 px-1.5 tabular-nums"
      >
        <span className="sr-only">{t("home.attention.button", { count: items.length, items: label })}</span>
        <StatusIcon tone={tone} icon={icon} />
        {items.length > 1 && <span aria-hidden="true">+{items.length - 1}</span>}
      </Button>
    </Hint>
  );
}
