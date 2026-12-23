import { ServerEventTypes } from "../../../api/types/serverEvents";
import type { TaskRemoved, TaskUpdated } from "../../../api/types/tasks";
import { removeTask, storeTask } from "../../../domain/tasks/taskStore";
import { payloadHandler } from "../serverEventHandler";

export const taskUpdatedHandler = payloadHandler<TaskUpdated>(ServerEventTypes.taskUpdated, (update) => storeTask(update.task));

export const taskRemovedHandler = payloadHandler<TaskRemoved>(ServerEventTypes.taskRemoved, (removed) => removeTask(removed.taskId));
