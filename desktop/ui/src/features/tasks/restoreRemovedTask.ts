import { toast } from "sonner";
import { t } from "@/i18n";
import type { TaskContract } from "../../api/types/tasks";
import { taskKey } from "../../domain/tasks/taskLabels";
import { restoreTask } from "../../domain/tasks/taskStore";

export async function restoreRemovedTask(task: TaskContract): Promise<TaskContract> {
  const restored = await restoreTask(task);
  const key = taskKey(restored);
  toast.success(restored.archivedAt ? t("tasks.toast.restoredToArchive", { key }) : t("tasks.toast.restored", { key }), { id: `task-restored-${task.id}` });
  return restored;
}
