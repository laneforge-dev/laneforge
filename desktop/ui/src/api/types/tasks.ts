import type { DisplayText } from "./common";

export type TaskStatus = "backlog" | "todo" | "in-progress" | "review" | "done" | "cancelled";

export type TaskPriority = "none" | "urgent" | "high" | "medium" | "low";

export const taskStatuses: TaskStatus[] = ["backlog", "todo", "in-progress", "review", "done", "cancelled"];

export const taskPriorities: TaskPriority[] = ["urgent", "high", "medium", "low", "none"];

export interface TaskLabel {
  id: string;
  name: string;
  color: string;
}

export interface TaskChecklist {
  done: number;
  total: number;
}

export interface TaskIssue {
  number: number;
  url: string;
}

export interface TaskProvenance {
  sessionId: string;
  agent: string;
  laneName: string | null;
}

export interface TaskAttachment {
  id: string;
  name: string;
  mediaType: string;
  sizeBytes: number;
}

export interface UploadTaskAttachmentResponse {
  attachment: TaskAttachment;
  task: TaskContract;
}

export interface TaskContract {
  id: string;
  repositoryId: string;
  number: number;
  key: string | null;
  title: string;
  description: string;
  status: TaskStatus;
  priority: TaskPriority;
  rank: string;
  revision: number;
  labels: TaskLabel[];
  laneIds: string[];
  checklist: TaskChecklist;
  attachments: TaskAttachment[];
  needsYou: boolean;
  issue: TaskIssue | null;
  createdBy: TaskProvenance | null;
  updatedBy: TaskProvenance | null;
  createdAt: string;
  updatedAt: string;
  statusChangedAt: string;
  archivedAt: string | null;
  deletedAt: string | null;
}

export interface TaskPage {
  items: TaskContract[];
  nextCursor: string | null;
}

export interface CreateTaskRequest {
  repositoryId: string;
  title: string;
  description?: string;
  status?: TaskStatus;
  priority?: TaskPriority;
  labels?: string[];
  prefix?: string;
}

export interface UpdateTaskRequest {
  revision: number;
  title?: string;
  description?: string;
  priority?: TaskPriority;
  labels?: string[];
}

export interface MoveTaskRequest {
  revision: number;
  status: TaskStatus;
  afterTaskId?: string;
  beforeTaskId?: string;
}

export type TaskStateAction = "archive" | "unarchive" | "delete" | "restore";

export interface RevisionRequest {
  revision: number;
}

export interface StartTaskLaneRequest {
  agent?: string;
  model?: string;
  branchName?: string;
  laneId?: string;
  laneName?: string;
  baseBranch?: string;
  startAgent?: boolean;
  attachmentIds?: string[];
  instructions?: string;
  permissionMode?: string;
  effort?: string;
  additionalTaskIds?: string[];
}

export interface StartTaskLaneResponse {
  task: TaskContract;
  tasks: TaskContract[];
  laneId: string;
  sessionId: string | null;
  sessionError: DisplayText | null;
}

export interface CheckTaskItemRequest {
  index: number;
  checked: boolean;
}

export interface CreateLabelRequest {
  name: string;
  color: string;
}

export interface UpdateLabelRequest {
  name?: string;
  color?: string;
}

export interface GitHubIssue {
  number: number;
  nodeId: string;
  title: string;
  url: string;
  labels: string[];
  imported: boolean;
}

export interface ImportIssuesRequest {
  numbers: number[];
}

export interface LinkTaskIssueRequest {
  number: number;
}

export interface TaskUpdated {
  task: TaskContract;
}

export interface TaskRemoved {
  taskId: string;
  repositoryId: string;
}
