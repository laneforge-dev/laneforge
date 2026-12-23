import { useRef, type ReactNode } from "react";
import { Archive, ChevronDown, Trash2 } from "lucide-react";
import { ClearFiltersButton } from "@/components/filters/ClearFiltersButton";
import { FilterMenuFooter } from "@/components/filters/FilterMenuFooter";
import { HeaderAction } from "@/components/HeaderAction";
import { SearchField } from "@/components/SearchField";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { useSingleLine } from "@/lib/useSingleLine";
import { taskPriorities, type TaskPriority } from "../../api/types/tasks";
import type { Repository } from "../../api/types/repositories";
import { taskPriorityLabel } from "../../domain/tasks/taskLabels";
import { activeTaskFilterCount, clearTaskFilters, type TaskFilter } from "../../domain/tasks/taskFilter";
import { LabelDot, PriorityIcon } from "./taskParts";

const allRepositories = "all";
const searchMinWidth = 176;

interface TaskFilterBarProps {
  filter: TaskFilter;
  onChange: (filter: TaskFilter) => void;
  filtering?: boolean;
  repositories: Repository[] | null;
  prefixPicker?: ReactNode;
  labels: { name: string; color: string }[];
  onArchive: () => void;
  onTrash: () => void;
  summary?: ReactNode;
  trailing?: ReactNode;
}

function toggle<T>(values: T[], value: T, on: boolean): T[] {
  return on
    ? [...values, value]
    : values.filter((candidate) => candidate !== value);
}

export function TaskFilterBar({
  filter,
  onChange,
  filtering = true,
  repositories,
  prefixPicker,
  labels,
  onArchive,
  onTrash,
  summary,
  trailing,
}: TaskFilterBarProps) {
  const set = (patch: Partial<TaskFilter>) => onChange({ ...filter, ...patch });
  const row = useRef<HTMLDivElement>(null);
  const filters = useRef<HTMLDivElement>(null);
  const actions = useRef<HTMLSpanElement>(null);
  const search = useRef<HTMLSpanElement>(null);
  const oneLine = useSingleLine({ row, fixed: filters, flexible: actions, shrinking: search, shrinkingMin: searchMinWidth });
  return (
    <div>
      <div
        ref={row}
        data-wrapped={!oneLine || undefined}
        className={cn("flex items-center gap-x-3 gap-y-2 px-6 py-2", !oneLine && "flex-wrap")}
      >
        <div ref={filters} className="flex shrink-0 items-center gap-1.5">
          {summary}
          {repositories && (
            <Select
              value={filter.repositoryId ?? allRepositories}
              onValueChange={(value) =>
                set({ repositoryId: value === allRepositories ? null : value })
              }
            >
              <SelectTrigger
                aria-label={t("tasks.filter.repository")}
                className="h-[30px] min-h-[30px] w-auto max-w-48 min-w-40 py-0 text-xs"
              >
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={allRepositories}>
                  {t("tasks.filter.allRepositories")}
                </SelectItem>
                {repositories.map((repository) => (
                  <SelectItem key={repository.id} value={repository.id}>
                    {repository.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          )}
          {prefixPicker}
          {filtering && (
          <>
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                size="sm"
                variant={filter.labels.length > 0 ? "secondary" : "ghost"}
              >
                <span className="max-w-40 truncate">
                  {filter.labels.length === 1
                    ? t("tasks.filter.labelValue", { label: filter.labels[0] })
                    : filter.labels.length > 1
                      ? t("tasks.filter.labelsCount", { count: filter.labels.length })
                      : t("tasks.filter.labels")}
                </span>
                <ChevronDown className="size-3" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-56">
              <DropdownMenuLabel>{t("tasks.filter.byLabel")}</DropdownMenuLabel>
              {labels.length === 0 && (
                <DropdownMenuItem disabled>
                  {t("tasks.filter.noLabels")}
                </DropdownMenuItem>
              )}
              {labels.map((label) => (
                <DropdownMenuCheckboxItem
                  key={label.name}
                  checked={filter.labels.includes(label.name)}
                  onSelect={(event) => event.preventDefault()}
                  onCheckedChange={(checked) =>
                    set({
                      labels: toggle(filter.labels, label.name, checked === true),
                    })
                  }
                >
                  <LabelDot color={label.color} />
                  <span className="min-w-0 truncate" title={label.name}>{label.name}</span>
                </DropdownMenuCheckboxItem>
              ))}
              <FilterMenuFooter
                active={filter.labels.length > 0}
                onClear={() => set({ labels: [] })}
              />
            </DropdownMenuContent>
          </DropdownMenu>
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                size="sm"
                variant={filter.priorities.length > 0 ? "secondary" : "ghost"}
              >
                {filter.priorities.length === 1
                  ? t("tasks.filter.priorityValue", { priority: taskPriorityLabel(filter.priorities[0]) })
                  : filter.priorities.length > 1
                  ? t("tasks.filter.priorityCount", {
                      count: filter.priorities.length,
                    })
                  : t("tasks.field.priority")}
                <ChevronDown className="size-3" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-48">
              <DropdownMenuLabel>{t("tasks.filter.byPriority")}</DropdownMenuLabel>
              {taskPriorities.map((priority: TaskPriority) => (
                <DropdownMenuCheckboxItem
                  key={priority}
                  checked={filter.priorities.includes(priority)}
                  onSelect={(event) => event.preventDefault()}
                  onCheckedChange={(checked) =>
                    set({
                      priorities: toggle(
                        filter.priorities,
                        priority,
                        checked === true,
                      ),
                    })
                  }
                >
                  <PriorityIcon priority={priority} />
                  {taskPriorityLabel(priority)}
                </DropdownMenuCheckboxItem>
              ))}
              <FilterMenuFooter
                active={filter.priorities.length > 0}
                onClear={() => set({ priorities: [] })}
              />
            </DropdownMenuContent>
          </DropdownMenu>
          <Button
            size="sm"
            variant={filter.onlyNeedsYou ? "secondary" : "ghost"}
            aria-pressed={filter.onlyNeedsYou}
            onClick={() => set({ onlyNeedsYou: !filter.onlyNeedsYou })}
          >
            <span
              aria-hidden="true"
              className={cn(
                "size-1.5 rounded-full",
                filter.onlyNeedsYou ? "bg-text" : "bg-muted-foreground",
              )}
            />
            {t("tasks.needsYou")}
          </Button>
          <ClearFiltersButton
            count={activeTaskFilterCount(filter, repositories !== null)}
            onClear={() => onChange(clearTaskFilters(filter, repositories !== null))}
          />
          </>
          )}
        </div>
        <span
          ref={actions}
          className={cn("flex min-w-0 items-center gap-1", oneLine ? "ml-auto shrink" : "basis-full")}
        >
          {filtering && (
            <span
              ref={search}
              style={{ minWidth: searchMinWidth }}
              className={cn("flex", oneLine ? "w-56 shrink" : "flex-1")}
            >
              <SearchField
                value={filter.search}
                onChange={(search) => set({ search })}
                label={t("tasks.filter.search")}
                className="h-[30px] min-h-[30px] w-full"
                primary
              />
            </span>
          )}
          <HeaderAction
            label={t("tasks.archive.title")}
            icon={<Archive aria-hidden="true" />}
            keys={["A"]}
            onClick={onArchive}
          />
          <HeaderAction
            label={t("tasks.trash.title")}
            icon={<Trash2 aria-hidden="true" />}
            keys={["X"]}
            onClick={onTrash}
          />
          {trailing}
        </span>
      </div>
    </div>
  );
}
