import type { ReactNode } from "react";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { Repository } from "../../api/types/repositories";
import type { TaskContract } from "../../api/types/tasks";
import { taskKey } from "../../domain/tasks/taskLabels";
import { Chip } from "../Chip";
import { TaskPicker } from "./TaskPicker";

interface TaskChipRowProps {
  label: string;
  repository: Repository | undefined;
  tasks: readonly TaskContract[];
  onChange: (tasks: TaskContract[]) => void;
  pickerOpen: boolean;
  onPickerOpenChange: (open: boolean) => void;
  onRemoved?: () => void;
  disabled?: boolean;
  leading?: ReactNode;
  side?: "top" | "bottom";
  testId?: string;
  className?: string;
}

export function TaskChipRow({ label, repository, tasks, onChange, pickerOpen, onPickerOpenChange, onRemoved, disabled = false, leading, side = "top", testId, className }: TaskChipRowProps) {
  const remove = (taskId: string) => {
    onChange(tasks.filter((task) => task.id !== taskId));
    onRemoved?.();
  };

  return (
    <div data-testid={testId} className={cn("flex min-w-0 flex-wrap items-center gap-1.5", className)}>
      {leading}
      <ul aria-label={label} className="m-0 flex min-w-0 list-none flex-wrap items-center gap-1.5 p-0">
        {tasks.map((task) => (
          <TaskChip key={task.id} task={task} disabled={disabled} onRemove={() => remove(task.id)} />
        ))}
        <li className="flex">
          <TaskPicker repository={repository} value={tasks} onChange={onChange} open={pickerOpen} onOpenChange={onPickerOpenChange} disabled={disabled} side={side} compact={tasks.length > 0} />
        </li>
      </ul>
    </div>
  );
}

interface TaskChipProps {
  task: TaskContract;
  disabled: boolean;
  onRemove: () => void;
}

function TaskChip({ task, disabled, onRemove }: TaskChipProps) {
  const key = taskKey(task);
  return (
    <li data-testid="task-chip" title={task.title} className="flex min-w-0 max-w-[280px]">
      <Chip code={key} className="h-7" onRemove={disabled ? undefined : onRemove} removeLabel={t("repositories.newLane.task.remove", { key })}>
        {task.title}
      </Chip>
    </li>
  );
}
