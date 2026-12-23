import { useEffect, useMemo, useRef, useState, type KeyboardEvent, type PointerEvent } from "react";
import { Bot, Check, ChevronDown, RefreshCw } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuPortal,
  DropdownMenuSeparator,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { AgentEffort } from "../../api/types/agents";
import type { AgentModels } from "../../api/types/agentCatalog";
import { agentLabel, catalogAgents, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import {
  effortLabel,
  effortLevels,
  modelName,
  agentModelsStore,
  modelsOf,
  refreshAgentModels,
  supportedEfforts,
  useAgentModels,
  withModel,
  type ModelChoice
} from "../../domain/agentModels/agentModels";
import { rememberModelChoice, sameChoice, useLastModelChoice } from "../../domain/agentModels/lastModelChoice";
import { registerModelPicker } from "./modelPickerShortcut";
import { useStore } from "../../state/createStore";

interface AgentModelPickerProps {
  value: ModelChoice;
  onChange: (choice: ModelChoice) => void;
  agentIds?: string[];
  shortcut?: boolean;
  disabled?: boolean;
  side?: "top" | "bottom";
  align?: "start" | "center" | "end";
  className?: string;
  label?: string;
  defaultOpen?: boolean;
  id?: string;
  lockedAgentId?: string;
  currentModelName?: string | null;
}

interface PickerModel {
  id: string;
  name: string;
}

interface PickerAgent {
  agentId: string;
  label: string;
  models: PickerModel[];
}

export function pickerAgents(agentIds: string[], agents: AgentModels[], labelOf: (agentId: string) => string = agentLabel): PickerAgent[] {
  return agentIds.map((agentId) => ({
    agentId,
    label: labelOf(agentId),
    models: (modelsOf(agentId, agents)?.models ?? []).map((model) => ({ id: model.id, name: model.displayName }))
  }));
}

function defaultTarget(value: ModelChoice, remembered: ModelChoice | null, agentIds: string[], agents: AgentModels[]): ModelChoice {
  if (remembered && agentIds.includes(remembered.agentId)) {
    return remembered;
  }
  return withModel(value, agentIds[0] ?? value.agentId, null, agents);
}

function defaultDetail(target: ModelChoice, remembered: ModelChoice | null, agents: AgentModels[], labelOf: (agentId: string) => string = agentLabel): string {
  const agent = labelOf(target.agentId);
  return remembered === target && target.model !== null ? `${modelName(target, agents)} · ${agent}` : agent;
}

export function chipLabel(choice: ModelChoice, agents: AgentModels[], labelOf: (agentId: string) => string = agentLabel): string {
  return chipParts(choice, agents, labelOf(choice.agentId)).join(" · ");
}

function chipParts(choice: ModelChoice, agents: AgentModels[], agent: string): string[] {
  return [agent, modelName(choice, agents), ...(choice.effort ? [effortLabel(choice.effort)] : [])];
}

const rowClass = "min-h-8 gap-2 rounded-md px-2 py-1 text-[13px] text-text focus:active-row data-[state=open]:bg-raised";

export function levelAt(clientX: number, left: number, width: number, count: number): number | null {
  if (width <= 0 || count < 1) {
    return null;
  }
  const fraction = Math.max(0, Math.min(1, (clientX - left) / width));
  return Math.round(fraction * (count - 1));
}

function levelPercent(index: number, count: number): string {
  return `${count > 1 ? (index / (count - 1)) * 100 : 50}%`;
}

function EffortSlider({ levels, value, onChange }: { levels: AgentEffort[]; value: AgentEffort | null; onChange: (effort: AgentEffort) => void }) {
  const rail = useRef<HTMLDivElement>(null);
  const [dragging, setDragging] = useState(false);
  const index = value === null ? -1 : levels.indexOf(value);
  const step = (next: number) => {
    const clamped = Math.max(0, Math.min(levels.length - 1, next));
    if (clamped !== index) {
      onChange(levels[clamped]);
    }
  };
  const stepToPointer = (event: PointerEvent<HTMLDivElement>) => {
    const dot = (event.target as HTMLElement).closest<HTMLElement>("[data-level]")?.dataset.level;
    const dotIndex = dot ? levels.indexOf(dot as AgentEffort) : -1;
    if (dotIndex >= 0) {
      step(dotIndex);
      return;
    }
    const bounds = rail.current?.getBoundingClientRect();
    const next = bounds ? levelAt(event.clientX, bounds.left, bounds.width, levels.length) : null;
    if (next !== null) {
      step(next);
    }
  };
  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    const moves: Record<string, number> = {
      ArrowLeft: index < 0 ? 0 : index - 1,
      ArrowRight: index < 0 ? 0 : index + 1,
      Home: 0,
      End: levels.length - 1
    };
    if (event.key in moves) {
      event.preventDefault();
      event.stopPropagation();
      step(moves[event.key]);
    }
  };
  const position = levelPercent(Math.max(index, 0), levels.length);
  return (
    <DropdownMenuItem
      role="slider"
      aria-label={t("agentModel.effort.title")}
      aria-valuemin={0}
      aria-valuemax={levels.length - 1}
      aria-valuenow={Math.max(index, 0)}
      aria-valuetext={value === null ? t("agentModel.default") : effortLabel(value)}
      aria-orientation="horizontal"
      textValue={t("agentModel.effort.title")}
      data-testid="effort-slider"
      data-dragging={dragging || undefined}
      className="group/effort min-h-0 cursor-pointer touch-none rounded-full px-2.5 py-0 focus:bg-transparent"
      onSelect={(event) => event.preventDefault()}
      onKeyDown={onKeyDown}
      onPointerDown={(event) => {
        if (event.button !== 0) {
          return;
        }
        event.currentTarget.setPointerCapture?.(event.pointerId);
        setDragging(true);
        stepToPointer(event);
      }}
      onPointerMove={(event) => {
        if (dragging) {
          stepToPointer(event);
        }
      }}
      onPointerUp={(event) => {
        event.currentTarget.releasePointerCapture?.(event.pointerId);
        setDragging(false);
      }}
      onPointerCancel={() => setDragging(false)}
    >
      <div ref={rail} className="relative h-5 w-full">
        <span aria-hidden="true" className="absolute inset-x-0 top-1/2 h-1 -translate-y-1/2 rounded-full bg-raised" />
        <span
          aria-hidden="true"
          className={cn("absolute top-1/2 left-0 h-1 -translate-y-1/2 rounded-full bg-muted-foreground/40 transition-[width,opacity] duration-base ease-quiet", index < 0 && "opacity-0")}
          style={{ width: position }}
        />
        {levels.map((level, levelIndex) => (
          <span
            key={level}
            aria-hidden="true"
            data-level={level}
            data-selected={levelIndex === index || undefined}
            title={effortLabel(level)}
            className="absolute top-1/2 grid size-4 -translate-x-1/2 -translate-y-1/2 place-items-center"
            style={{ left: levelPercent(levelIndex, levels.length) }}
          >
            <span className={cn("block size-1.5 rounded-full transition-colors duration-fast ease-quiet", levelIndex <= index ? "bg-text/70" : "bg-muted-foreground/50")} />
          </span>
        ))}
        <span
          aria-hidden="true"
          data-thumb=""
          className={cn(
            "pointer-events-none absolute top-1/2 size-3.5 -translate-x-1/2 -translate-y-1/2 rounded-full bg-text shadow-sm ring-2 ring-surface transition-[left,opacity,scale] duration-base ease-quiet group-data-[dragging]/effort:scale-110 group-data-[highlighted]/effort:ring-line",
            index < 0 && "opacity-0"
          )}
          style={{ left: position }}
        />
      </div>
    </DropdownMenuItem>
  );
}

export function AgentModelPicker({
  value,
  onChange,
  agentIds,
  shortcut = false,
  disabled = false,
  side = "top",
  align = "start",
  className,
  label,
  defaultOpen = false,
  id,
  lockedAgentId,
  currentModelName = null
}: AgentModelPickerProps) {
  const catalog = useAgentCatalog();
  const models = useAgentModels();
  const remembered = useLastModelChoice();
  const refreshing = useStore(agentModelsStore).refreshing;
  const [open, setOpen] = useState(defaultOpen);
  const trigger = useRef<HTMLButtonElement>(null);
  const shown = useMemo(() => {
    if (agentIds) {
      return agentIds;
    }
    const known = catalogAgents(catalog).map((agent) => agent.agentId);
    return known.length > 0 ? known : models.map((entry) => entry.agentId);
  }, [agentIds, catalog, models]);
  const labelOf = (agentId: string) => agentLabel(agentId, catalog);
  const agents = pickerAgents(shown, models, labelOf);
  const selectable = lockedAgentId ? [lockedAgentId] : shown;
  const target = defaultTarget(value, remembered, selectable, models);
  const detail = defaultDetail(target, remembered, models, labelOf);
  const chip = chipParts(value, models, labelOf(value.agentId));
  const efforts = effortLevels.filter((level) => supportedEfforts(value, models).includes(level));

  useEffect(() => {
    if (!shortcut || disabled) {
      return;
    }
    return registerModelPicker(() => setOpen(true), () => trigger.current);
  }, [shortcut, disabled]);

  const apply = (next: ModelChoice) => {
    rememberModelChoice(next);
    if (!sameChoice(next, value)) {
      onChange(next);
    }
  };

  const pick = (agentId: string, model: string | null) => apply(withModel(value, agentId, model, models));

  return (
    <DropdownMenu modal={false} open={open} onOpenChange={setOpen}>
      <DropdownMenuTrigger asChild>
        <Button
          ref={trigger}
          id={id}
          type="button"
          size="xs"
          variant="ghost"
          disabled={disabled}
          aria-label={label ?? t("agentModel.trigger", { choice: chip.join(" · ") })}
          data-testid="agent-model-picker"
          className={cn("min-h-[30px] gap-1 px-1.5 text-[11.5px] font-normal text-muted-foreground", className)}
        >
          <Bot className="size-3.5" aria-hidden="true" />
          {chip.map((part, partIndex) => (
            <span key={partIndex} className="contents">
              {partIndex > 0 && <span aria-hidden="true" className="@max-[400px]:hidden">·</span>}
              <span className={partIndex === 0 ? "text-text" : "@max-[400px]:sr-only"}>{part}</span>
            </span>
          ))}
          <ChevronDown className="size-3 opacity-70" aria-hidden="true" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent
        side={side}
        align={align}
        collisionPadding={8}
        role="dialog"
        aria-orientation={undefined}
        aria-label={t("agentModel.models")}
        className="w-[272px] rounded-lg p-1"
        onClick={(event) => event.stopPropagation()}
      >
        <div role="menu" aria-label={t("agentModel.models")} aria-orientation="vertical">
          <DropdownMenuItem
            role="menuitemradio"
            aria-checked={sameChoice(value, target)}
            textValue={t("agentModel.default")}
            className={rowClass}
            onSelect={() => apply(target)}
          >
            <span className="shrink-0">{t("agentModel.default")}</span>
            <span className="ml-auto min-w-0 truncate text-xs text-muted-foreground">{detail}</span>
            <Check className={cn("size-3.5 shrink-0 text-text", !sameChoice(value, target) && "invisible")} aria-hidden="true" />
          </DropdownMenuItem>
          <DropdownMenuSeparator className="mx-1" />
          {agents.map((agent) => (
            <DropdownMenuSub key={agent.agentId}>
              <DropdownMenuSubTrigger
                textValue={agent.label}
                disabled={!selectable.includes(agent.agentId)}
                aria-description={selectable.includes(agent.agentId) ? undefined : t("agentModel.otherAgentLocked")}
                className={cn(rowClass, "data-[disabled]:pointer-events-none data-[disabled]:text-muted-foreground")}
              >
                <span className="min-w-0 flex-1 truncate">{agent.label}</span>
                {!selectable.includes(agent.agentId) && <span aria-hidden="true" className="shrink-0 text-[11px] text-muted-foreground">{t("agentModel.otherAgentLocked")}</span>}
              </DropdownMenuSubTrigger>
              <DropdownMenuPortal>
                <DropdownMenuSubContent
                  sideOffset={6}
                  collisionPadding={8}
                  className="max-h-(--radix-dropdown-menu-content-available-height) w-56 overflow-y-auto rounded-lg p-1"
                  onClick={(event) => event.stopPropagation()}
                >
                  {agent.models.length === 0 ? (
                    <DropdownMenuItem disabled className={cn(rowClass, "text-muted-foreground")}>
                      {t("agentModel.noModels")}
                    </DropdownMenuItem>
                  ) : (
                    agent.models.map((model) => {
                      const selected = value.agentId === agent.agentId && value.model === model.id;
                      return (
                        <DropdownMenuItem
                          key={model.id}
                          role="menuitemradio"
                          aria-checked={selected}
                          textValue={model.name}
                          className={rowClass}
                          onSelect={() => pick(agent.agentId, model.id)}
                        >
                          <span className="min-w-0 flex-1 truncate">{model.name}</span>
                          <Check className={cn("size-3.5 shrink-0 text-text", !selected && "invisible")} aria-hidden="true" />
                        </DropdownMenuItem>
                      );
                    })
                  )}
                </DropdownMenuSubContent>
              </DropdownMenuPortal>
            </DropdownMenuSub>
          ))}
          <DropdownMenuItem
            textValue={t("agentModel.reload")}
            aria-busy={refreshing || undefined}
            disabled={refreshing}
            className={cn(rowClass, "text-muted-foreground")}
            onSelect={(event) => {
              event.preventDefault();
              void refreshAgentModels();
            }}
          >
            <RefreshCw aria-hidden="true" className={cn("size-3.5", refreshing && "animate-spin")} />
            <span>{t("agentModel.reload")}</span>
          </DropdownMenuItem>
        </div>
        <DropdownMenuSeparator className="mx-1" />
        <div role="group" className="grid gap-2 px-2 pt-1 pb-1.5">
          <div className="flex items-center gap-2 text-xs">
            <span className="min-w-0 flex-1 truncate text-text">{value.model === null && currentModelName ? currentModelName : modelName(value, models)}</span>
            {efforts.length > 0 && <span className="shrink-0 text-muted-foreground">{value.effort ? effortLabel(value.effort) : t("agentModel.default")}</span>}
          </div>
          {efforts.length > 0 && <EffortSlider levels={efforts} value={value.effort} onChange={(effort) => apply({ ...value, effort })} />}
        </div>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
