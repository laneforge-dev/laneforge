import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent } from "react";
import { Check, ListTodo, Plus } from "lucide-react";
import { AddChip } from "../Chip";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { Input } from "@/components/ui/input";
import { Kbd } from "@/components/ui/kbd";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { listRowClass } from "../listRow";
import type { Repository } from "../../api/types/repositories";
import type { TaskContract } from "../../api/types/tasks";
import { openNewTask } from "../../domain/tasks/newTask";
import { maximumTitleLength } from "../../domain/tasks/taskInput";
import { taskKey, taskStatusLabel } from "../../domain/tasks/taskLabels";
import { pickableTasks, withSelectedFirst } from "../../domain/tasks/taskPicker";
import { useTasks } from "../../domain/tasks/taskStore";
import { keyLabel, keyParts } from "../../lib/keys";
import { KeyCombo } from "../keyboard/KeyCombo";
import { taskPickerShortcut } from "./taskPickerShortcut";

interface TaskPickerProps {
  repository: Repository | undefined;
  value: readonly TaskContract[];
  onChange: (tasks: TaskContract[]) => void;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  disabled?: boolean;
  side?: "top" | "bottom";
  align?: "start" | "center" | "end";
  compact?: boolean;
  className?: string;
}

const rowClass = cn(listRowClass, "cursor-pointer");

export function TaskPicker({ repository, value, onChange, open, onOpenChange, disabled = false, side = "top", align = "start", compact = false, className }: TaskPickerProps) {
  const { byId } = useTasks();
  const [query, setQuery] = useState("");
  const [active, setActive] = useState(0);
  const listId = useId();
  const latestValue = useRef(value);
  const handingOff = useRef(false);
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, query.trim());
  const selectedIds = useMemo(() => new Set(value.map((task) => task.id)), [value]);
  const tasks = useMemo(() => {
    if (!repository) {
      return [];
    }

    const found = pickableTasks(Object.values(byId), repository.id, query);
    return query.trim() === "" ? withSelectedFirst(found, value.filter((task) => task.repositoryId === repository.id)) : found;
  }, [byId, repository, query, value]);
  const newTaskIndex = tasks.length;
  const optionCount = tasks.length + 1;
  const activeIndex = Math.min(active, optionCount - 1);
  const unavailable = disabled || !repository;

  useEffect(() => {
    latestValue.current = value;
  }, [value]);

  useEffect(() => {
    if (open) {
      setQuery("");
      setActive(0);
    }
  }, [open]);

  useEffect(() => {
    document.getElementById(`${listId}-${activeIndex}`)?.scrollIntoView?.({ block: "nearest" });
  }, [activeIndex, open, listId]);

  const toggle = (task: TaskContract) => {
    onChange(selectedIds.has(task.id) ? value.filter((candidate) => candidate.id !== task.id) : [...value, task]);
  };

  const createNew = () => {
    if (!repository) {
      return;
    }

    const title = query.trim();
    handingOff.current = true;
    onOpenChange(false);
    openNewTask({
      repositoryId: repository.id,
      status: "todo",
      ...(title && { title }),
      onCreated: (task) => {
        if (!latestValue.current.some((candidate) => candidate.id === task.id)) {
          onChange([...latestValue.current, task]);
        }
      },
      onClosed: () => onOpenChange(true)
    });
  };

  const pick = (index: number) => {
    if (index === newTaskIndex) {
      createNew();
    } else if (tasks[index]) {
      toggle(tasks[index]);
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.nativeEvent.isComposing) {
      return;
    }

    switch (event.key) {
      case "ArrowDown":
        event.preventDefault();
        setActive((activeIndex + 1) % optionCount);
        break;
      case "ArrowUp":
        event.preventDefault();
        setActive((activeIndex - 1 + optionCount) % optionCount);
        break;
      case "Enter":
        event.preventDefault();
        event.stopPropagation();
        pick(activeIndex);
        break;
    }
  };

  const shortcut = keyParts(taskPickerShortcut);
  const empty = tasks.length === 0 ? (query.trim() === "" ? t("repositories.newLane.task.empty") : t("repositories.newLane.task.noMatch")) : null;

  return (
    <Popover open={open} onOpenChange={onOpenChange}>
      <Tooltip open={open ? false : undefined}>
        <TooltipTrigger asChild>
          <PopoverTrigger asChild>
            <AddChip
              disabled={unavailable}
              aria-label={t("repositories.newLane.task.addHint")}
              data-testid="task-picker"
              icon={compact ? <Plus aria-hidden="true" /> : <ListTodo aria-hidden="true" />}
              className={cn(open && "bg-raised text-text", className)}
            >
              {compact ? null : t("repositories.newLane.task.add")}
            </AddChip>
          </PopoverTrigger>
        </TooltipTrigger>
        <TooltipContent className="flex items-center gap-2">
          {repository ? t("repositories.newLane.task.addHint") : t("repositories.newLane.task.chooseRepository")}
          <KeyCombo keys={shortcut} />
        </TooltipContent>
      </Tooltip>
      <PopoverContent
        side={side}
        align={align}
        aria-label={t("repositories.newLane.task.list")}
        className="w-[400px] max-w-[calc(100vw-24px)] p-0"
        restoreFocus="always"
        onClick={(event) => event.stopPropagation()}
        onCloseAutoFocus={(event) => {
          if (handingOff.current) {
            handingOff.current = false;
            event.preventDefault();
          }
        }}
      >
        <div className="border-b border-line p-2">
          <SearchFieldFrame className="min-w-0">
            <Input
              autoFocus
              role="combobox"
              aria-expanded
              aria-controls={listId}
              aria-activedescendant={`${listId}-${activeIndex}`}
              ref={searchInput}
              aria-label={t("repositories.newLane.task.search")}
              placeholder={t("repositories.newLane.task.search")}
              value={query}
              maxLength={maximumTitleLength}
              autoComplete="off"
              spellCheck={false}
              className={`${searchInputClass} min-h-0 p-0`}
              onChange={(event) => {
                setQuery(event.target.value);
                setActive(0);
              }}
              onKeyDown={onKeyDown}
            />
            <Kbd>{keyLabel(taskPickerShortcut)}</Kbd>
          </SearchFieldFrame>
        </div>
        {empty && <p className="m-0 px-3 py-2.5 text-xs text-muted-foreground">{empty}</p>}
        <div id={listId} role="listbox" aria-multiselectable="true" aria-label={t("repositories.newLane.task.list")} className="grid">
          {tasks.length > 0 && (
            <div ref={results} role="presentation" className="grid max-h-72 gap-0.5 overflow-auto p-1">
              {tasks.map((task, index) => {
                const selected = selectedIds.has(task.id);
                return (
                  <div
                    key={task.id}
                    data-flip-key={task.id}
                    id={`${listId}-${index}`}
                    role="option"
                    aria-selected={selected}
                    aria-checked={selected}
                    data-active={index === activeIndex || undefined}
                    className={rowClass}
                    onMouseMove={() => setActive(index)}
                    onClick={() => pick(index)}
                  >
                    <span
                      aria-hidden="true"
                      data-testid="task-picker-checkbox"
                      data-state={selected ? "checked" : "unchecked"}
                      className="grid size-4 shrink-0 place-items-center rounded-[4px] border border-line-strong bg-surface text-on-brand transition-colors duration-fast data-[state=checked]:border-brand data-[state=checked]:bg-brand"
                    >
                      {selected && <Check strokeWidth={3} className="size-3" />}
                    </span>
                    <span className="shrink-0 font-mono text-[11.5px] text-muted-foreground in-data-[active=true]:text-text">{taskKey(task)}</span>
                    <span className="min-w-0 flex-1 truncate">{task.title}</span>
                    <span className="shrink-0 text-xs text-muted-foreground in-data-[active=true]:text-text">{taskStatusLabel(task.status)}</span>
                  </div>
                );
              })}
            </div>
          )}
          <div role="presentation" className={cn("p-1", (tasks.length > 0 || empty) && "border-t border-line")}>
            <div
              id={`${listId}-${newTaskIndex}`}
              role="option"
              aria-selected={false}
              data-active={activeIndex === newTaskIndex || undefined}
              className={cn(rowClass, "text-muted-foreground hover:text-text")}
              onMouseMove={() => setActive(newTaskIndex)}
              onClick={() => pick(newTaskIndex)}
            >
              <Plus className="size-3.5 shrink-0" aria-hidden="true" />
              <span className="min-w-0 flex-1">{t("repositories.newLane.task.new")}</span>
            </div>
          </div>
        </div>
      </PopoverContent>
    </Popover>
  );
}
