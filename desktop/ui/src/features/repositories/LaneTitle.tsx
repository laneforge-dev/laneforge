import { useEffect, useRef, useState, type KeyboardEvent } from "react";
import { toast } from "sonner";
import { t } from "@/i18n";
import { Input } from "@/components/ui/input";
import { LaneName } from "../../components/lanes/LaneName";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { submitLaneName } from "../../domain/lanes/renameLane";
import { cn } from "@/lib/utils";
import { Hint } from "../../components/Hint";
import { laneRoute } from "../../router/route";
import { sharedElementProps } from "../../router/routeTransition";

const titleClass = "text-[14px] font-semibold";
const titleRowClass = "flex h-6 min-w-0 items-center self-baseline";
const textBaselineClass = "before:invisible before:w-0 before:content-['x']";

function canRenameLane(lane: LaneEntry): boolean {
  return !lane.isMain && lane.radarLane !== null && lane.status !== "deleting";
}

export function LaneTitle({ lane, hint = null }: { lane: LaneEntry; hint?: string | null }) {
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState(lane.name);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const input = useRef<HTMLInputElement>(null);
  const renamable = canRenameLane(lane);

  useEffect(() => {
    if (!editing) {
      setDraft(lane.name);
    }
  }, [lane.name, editing]);

  useEffect(() => {
    if (editing) {
      input.current?.focus();
      input.current?.select();
    }
  }, [editing]);

  const cancel = () => {
    setEditing(false);
    setError(null);
    setDraft(lane.name);
  };

  const save = async () => {
    if (saving) {
      return;
    }

    setSaving(true);
    const result = await submitLaneName(lane.repositoryId, lane.id, lane.name, draft);
    setSaving(false);
    if (result.kind === "renamed" || result.kind === "unchanged") {
      setEditing(false);
      setError(null);
      return;
    }

    if (result.kind === "failed") {
      toast.error(result.message);
    }
    setError(result.message);
    input.current?.focus();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    if (event.key === "Enter") {
      event.preventDefault();
      void save();
    } else if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      cancel();
    }
  };

  if (editing) {
    return (
      <span className={cn(titleRowClass, textBaselineClass, "relative flex-1")}>
        <Input
          ref={input}
          value={draft}
          aria-label={t("repositories.rename.inline")}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? "lane-title-error" : undefined}
          disabled={saving}
          spellCheck={false}
          autoComplete="off"
          onChange={(event) => {
            setDraft(event.target.value);
            setError(null);
          }}
          onKeyDown={onKeyDown}
          onBlur={() => {
            if (!saving) {
              cancel();
            }
          }}
          className={cn(
            titleClass,
            "h-6 min-h-6 min-w-[12ch] px-1.5 py-0"
          )}
        />
        {error && (
          <span id="lane-title-error" role="alert" className="absolute top-full left-0 z-10 mt-1 rounded-sm bg-raised px-2 py-1 text-xs whitespace-nowrap text-destructive shadow-sm">
            {error}
          </span>
        )}
      </span>
    );
  }

  const title = (
    <span
      className={cn(titleRowClass, renamable && "cursor-text")}
      data-testid="lane-title"
      {...sharedElementProps(laneRoute(lane.repositoryId, lane.id))}
      data-session-title={hint ?? undefined}
      onDoubleClick={renamable ? () => setEditing(true) : undefined}
    >
      <LaneName name={lane.name} branch={lane.isMain || hint ? null : lane.branch} className={titleClass} side="bottom" />
    </span>
  );

  return hint ? (
    <Hint label={<span className="block max-w-[min(560px,90vw)] [overflow-wrap:anywhere]">{hint}</span>} side="bottom">
      {title}
    </Hint>
  ) : (
    title
  );
}
