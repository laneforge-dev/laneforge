import { useMemo, useRef, useState } from "react";
import { EmptyState } from "../../../components/EmptyState";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { Check } from "lucide-react";
import { toast } from "sonner";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { TaskStatusIcon } from "@/components/tasks/TaskStatusIcon";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { taskKey } from "../../../domain/tasks/taskLabels";
import { pickableTasks } from "../../../domain/tasks/taskPicker";
import { linkLane, taskProblem, unlinkLane, useTasks } from "../../../domain/tasks/taskStore";
import { useRetainedValue } from "../../../lib/useRetainedValue";

export interface LinkableLane {
  repositoryId: string;
  id: string;
  label: string;
}

export function LinkTaskDialog({ lane: openLane, onClose }: { lane: LinkableLane | null; onClose: () => void }) {
  const lane = useRetainedValue(openLane);
  const { byId } = useTasks();
  const [query, setQuery] = useState("");
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, query.trim());
  const tasks = useMemo(() => (lane ? pickableTasks(Object.values(byId), lane.repositoryId, query) : []), [byId, lane, query]);

  const close = () => {
    setQuery("");
    onClose();
  };

  const toggle = async (taskId: string, linked: boolean) => {
    const task = byId[taskId];
    if (!lane || !task) {
      return;
    }

    try {
      if (linked) {
        await unlinkLane(taskId, lane.id);
      } else {
        await linkLane(taskId, lane.id);
      }
    } catch (error) {
      toast.error(taskProblem(error, t("radar.lanes.link.failed")));
    }
  };

  return (
    <Dialog
      open={openLane !== null}
      onOpenChange={(open) => {
        if (!open) {
          close();
        }
      }}
    >
      <DialogContent className="max-w-[440px] gap-3 p-0">
        <DialogHeader className="px-4 pt-4">
          <DialogTitle>{t("radar.lanes.link.title", { lane: lane?.label ?? "" })}</DialogTitle>
          <DialogDescription>{t("radar.lanes.link.body")}</DialogDescription>
        </DialogHeader>
        <div className="px-3">
          <SearchFieldFrame className="w-full">
            <Input
              autoFocus
              ref={searchInput}
              aria-label={t("radar.lanes.link.search")}
              placeholder={t("radar.lanes.link.search")}
              value={query}
              className={`${searchInputClass} min-h-0 p-0`}
              onChange={(event) => setQuery(event.target.value)}
            />
          </SearchFieldFrame>
        </div>
        {tasks.length === 0 && (
          <div role="status">
            <EmptyState size="sm" title={t("radar.lanes.link.empty")} />
          </div>
        )}
        <div ref={results} role="list" aria-label={t("radar.lanes.link.list")} hidden={tasks.length === 0} className="grid max-h-80 gap-0.5 overflow-auto px-2">
          {tasks.map((task) => {
            const linked = lane !== null && task.laneIds.includes(lane.id);
            return (
              <div role="listitem" key={task.id} data-flip-key={task.id}>
                <Button
                  size="sm"
                  variant="ghost"
                  aria-pressed={linked}
                  className="w-full justify-start font-normal text-text"
                  onClick={() => void toggle(task.id, linked)}
                >
                  <TaskStatusIcon status={task.status} />
                  <span className="flex-none font-mono text-[11.5px] text-muted-foreground">{taskKey(task)}</span>
                  <span className="min-w-0 truncate">{task.title}</span>
                  <Check aria-hidden="true" className={cn("ml-auto size-3.5", !linked && "invisible")} />
                </Button>
              </div>
            );
          })}
        </div>
        <DialogFooter className="px-4 pb-4">
          <Button variant="default" onClick={close}>
            {t("radar.lanes.link.done")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
