import { useMemo, useRef, useState, type ReactNode } from "react";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { Plus } from "lucide-react";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { StatusDot } from "@/components/StatusDot";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import type { TaskContract } from "../../api/types/tasks";
import { laneStatusLabel, laneTone } from "../../domain/lanes/laneModel";
import { useRepositoryLanes } from "../../domain/lanes/useRepositoryLanes";
import { taskKey } from "../../domain/tasks/taskLabels";
import { linkLane, tasksStore } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { reportFailure } from "./TaskMenus";
import { LaneName } from "../../components/lanes/LaneName";

interface LinkLanePickerProps {
  task: TaskContract;
  onStartLane: () => void;
  children: ReactNode;
}

export function LinkLanePicker({ task, onStartLane, children }: LinkLanePickerProps) {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  const { groups } = useRepositoryLanes();
  const tasks = useStore(tasksStore).byId;
  const linkedLaneIds = useMemo(() => new Set(Object.values(tasks).flatMap((candidate) => candidate.laneIds)), [tasks]);
  const needle = query.trim().toLowerCase();
  useSearchShortcut(searchInput);
  useFlipList(results, needle);
  const free = (groups.find((group) => group.repository.id === task.repositoryId)?.lanes ?? []).filter(
    (lane) => !lane.isMain && !lane.archived && !linkedLaneIds.has(lane.id) && [lane.name, lane.branch ?? ""].some((text) => text.toLowerCase().includes(needle))
  );

  const link = async (laneId: string) => {
    try {
      await linkLane(task.id, laneId);
      setOpen(false);
    } catch (error) {
      reportFailure(error);
    }
  };

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>{children}</PopoverTrigger>
      <PopoverContent align="end" className="w-80 p-0">
        <div className="p-2 pb-1">
          <SearchFieldFrame className="w-full">
            <Input
              autoFocus
              ref={searchInput}
              aria-label={t("tasks.lanes.search")}
              placeholder={t("tasks.lanes.search")}
              value={query}
              className={`${searchInputClass} min-h-0 p-0`}
              onChange={(event) => setQuery(event.target.value)}
            />
          </SearchFieldFrame>
        </div>
        <div ref={results} className="grid max-h-72 gap-0.5 overflow-auto p-1">
          <span className="px-2 pt-1 pb-1 text-[11px] text-muted-foreground">{t("tasks.lanes.free")}</span>
          {free.length === 0 && <span data-flip-key="no-free" className="px-2 py-1.5 text-xs text-muted-foreground">{t("tasks.lanes.noFree")}</span>}
          {free.map((lane) => {
            const name = lane.name;
            return (
              <Button key={lane.id} data-flip-key={lane.id} size="sm" variant="ghost" className="justify-start text-text" onClick={() => void link(lane.id)}>
                <StatusDot tone={laneTone(lane.status)} compact />
                <LaneName name={name} branch={lane.branch} side="right" />
                <span className="ml-auto truncate text-[11px] text-muted-foreground">{laneStatusLabel(lane.status)}</span>
              </Button>
            );
          })}
          <Button
            data-flip-key="start-lane"
            size="sm"
            variant="ghost"
            className="justify-start"
            onClick={() => {
              setOpen(false);
              onStartLane();
            }}
          >
            <Plus />
            {t("tasks.lanes.startNew", { key: taskKey(task) })}
          </Button>
        </div>
      </PopoverContent>
    </Popover>
  );
}
