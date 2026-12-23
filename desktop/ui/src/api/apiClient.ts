import { ApiError } from "./apiError";
import type { HostConnection } from "./hostConnection";
import type {
  AgentEvent,
  AgentMode,
  AgentRunPurpose,
  AgentSession,
  AgentSessionPage,
  AgentSessionQuery,
  ChangeAgentModelRequest,
  ContinueAgentRequest,
  StartAgentRequest,
  UploadedAttachment
} from "./types/agents";
import type { GetLaneTokensResponse, LaneTokensQuery } from "./types/laneTokens";
import type { AnswerPendingInputRequest, PendingInput, PendingInputQuery } from "./types/pendingInputs";
import type { Health } from "./types/health";
import type { AgentMediaPage, AgentMediaQuery } from "./types/media";
import type { AgentCatalog, AgentCatalogEntry, AgentModelsResponse } from "./types/agentCatalog";
import type { DeleteLaneRequest, LaneDeletionPreview, LaneDeletionResult } from "./types/laneDeletions";
import type { CreateLaneRequest, Lane, LaneDiff, LaneFile, LaneHistory, LaneRevisionFile, RadarSnapshot, RenameLaneRequest, RevisionKind } from "./types/radar";
import type { DiscoverRepositoriesResponse, RegisterRepositoryRequest, Repository, RepositoryBranches, RepositoryTaskPrefix, TaskPrefixRequest } from "./types/repositories";
import type { ImportSessionsResponse, ScanSessionsResponse, SessionImportDetails, SessionImportKey } from "./types/sessionImports";
import type { EditorsResponse, Settings, UpdateSettingsRequest } from "./types/settings";
import type { GetUsageLimitsResponse } from "./types/usageLimits";
import type {
  CheckTaskItemRequest,
  CreateLabelRequest,
  CreateTaskRequest,
  GitHubIssue,
  ImportIssuesRequest,
  LinkTaskIssueRequest,
  MoveTaskRequest,
  RevisionRequest,
  StartTaskLaneRequest,
  StartTaskLaneResponse,
  TaskContract,
  TaskLabel,
  TaskPage,
  TaskStateAction,
  UpdateLabelRequest,
  UpdateTaskRequest,
  UploadTaskAttachmentResponse
} from "./types/tasks";
import type {
  CreatePullRequestRequest,
  CreatePullRequestResponse,
  LaneGitResult,
  LaneGitStatus,
  LanePullRequestStatus,
  MergePullRequestRequest
} from "./types/laneGit";

type Method = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

export class ApiClient {
  readonly baseUrl: string;
  private readonly token: string;
  private readonly fetcher: typeof fetch;

  constructor(connection: HostConnection, fetcher: typeof fetch = (...args) => fetch(...args)) {
    this.baseUrl = `http://127.0.0.1:${connection.port}`;
    this.token = connection.token;
    this.fetcher = fetcher;
  }

  get authorization(): string {
    return `Bearer ${this.token}`;
  }

  getHealth = () => this.request<Health>("GET", "/api/health");

  getRepositories = () => this.request<Repository[]>("GET", "/api/repos");

  registerRepository = (request: RegisterRepositoryRequest) => this.request<Repository>("POST", "/api/repos", request);

  initializeRepository = (path: string) => this.request<Repository>("POST", "/api/repos/initialize", { path });

  discoverRepositories = (path: string, signal?: AbortSignal) =>
    this.request<DiscoverRepositoriesResponse>("GET", `/api/repos/discover?path=${encodeURIComponent(path)}`, undefined, signal);

  scanSessions = () => this.request<ScanSessionsResponse>("GET", "/api/session-imports");

  getSessionImportDetails = (key: SessionImportKey) =>
    this.request<SessionImportDetails>("GET", `/api/session-imports/${encodeURIComponent(key.agentId)}/${encodeURIComponent(key.externalSessionId)}`);

  importSessions = (sessions: SessionImportKey[]) =>
    this.request<ImportSessionsResponse>("POST", "/api/session-imports", { sessions });

  removeRepository = (id: string) => this.request<void>("DELETE", `/api/repos/${id}`);

  createLane = (repositoryId: string, request: CreateLaneRequest) =>
    this.request<Lane>("POST", `/api/repos/${repositoryId}/lanes`, request);

  renameLane = (repositoryId: string, laneId: string, request: RenameLaneRequest) =>
    this.request<Lane>("PATCH", this.lanePath(repositoryId, laneId), request);

  archiveLane = (repositoryId: string, laneId: string) =>
    this.request<Lane>("POST", `${this.lanePath(repositoryId, laneId)}/archive`);

  unarchiveLane = (repositoryId: string, laneId: string) =>
    this.request<Lane>("POST", `${this.lanePath(repositoryId, laneId)}/unarchive`);

  getLaneDeletion = (repositoryId: string, laneId: string) =>
    this.request<LaneDeletionPreview>("GET", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/deletion`);

  deleteLane = (repositoryId: string, laneId: string, request: DeleteLaneRequest) =>
    this.request<LaneDeletionResult>("POST", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/deletion`, request);

  cancelLaneDeletion = (repositoryId: string, laneId: string) =>
    this.request<void>("DELETE", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/deletion`);

  getRepositoryBranches = (repositoryId: string) =>
    this.request<RepositoryBranches>("GET", `/api/repos/${repositoryId}/branches`);

  getRadar = (repositoryId: string) => this.request<RadarSnapshot>("GET", `/api/repos/${repositoryId}/radar`);

  getLaneDiff = (repositoryId: string, laneId: string) =>
    this.request<LaneDiff>("GET", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/diff`);

  getLaneFile = (repositoryId: string, laneId: string, path: string, options: { uncommittedOnly?: boolean } = {}) =>
    this.request<LaneFile>(
      "GET",
      `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/file?path=${encodeURIComponent(path)}${options.uncommittedOnly ? "&uncommittedOnly=true" : ""}`
    );
  getLaneHistory = (repositoryId: string, laneId: string) =>
    this.request<LaneHistory>("GET", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/history`);

  getLaneRevisionFile = (repositoryId: string, laneId: string, kind: RevisionKind, sha: string, path: string) =>
    this.request<LaneRevisionFile>(
      "GET",
      `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/${kind === "commit" ? "commits" : "stashes"}/${encodeURIComponent(sha)}/file?path=${encodeURIComponent(path)}`
    );

  getLaneGitStatus = (repositoryId: string, laneId: string) =>
    this.request<LaneGitStatus>("GET", this.laneGitPath(repositoryId, laneId));

  commitLaneChanges = (repositoryId: string, laneId: string, message: string, paths: string[]) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/commit`, { message, paths });

  discardLaneChanges = (repositoryId: string, laneId: string, paths: string[]) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/discard`, { paths });

  pushLane = (repositoryId: string, laneId: string) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/push`);

  pullLane = (repositoryId: string, laneId: string) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/pull`);

  updateLaneFromBase = (repositoryId: string, laneId: string) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/update`);

  abortLaneMerge = (repositoryId: string, laneId: string) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/merge/abort`);

  mergeLaneLocally = (repositoryId: string, laneId: string) =>
    this.request<LaneGitResult>("POST", `${this.laneGitPath(repositoryId, laneId)}/merge-locally`);

  getLanePullRequest = (repositoryId: string, laneId: string) =>
    this.request<LanePullRequestStatus>("GET", `${this.lanePath(repositoryId, laneId)}/pull-request`);

  createPullRequest = (repositoryId: string, laneId: string, request: CreatePullRequestRequest) =>
    this.request<CreatePullRequestResponse>("POST", `${this.lanePath(repositoryId, laneId)}/pull-request`, request);

  mergePullRequest = (repositoryId: string, laneId: string, request: MergePullRequestRequest) =>
    this.request<LaneGitResult>("POST", `${this.lanePath(repositoryId, laneId)}/pull-request/merge`, request);

  openLaneInEditor = (repositoryId: string, laneId: string, path?: string) =>
    this.request<void>("POST", `${this.lanePath(repositoryId, laneId)}/open-in-editor`, { path: path ?? null });

  getAgents = (query: AgentSessionQuery = {}) => {
    const params = new URLSearchParams();
    if (query.after) {
      params.set("after", query.after);
    }

    if (query.take !== undefined) {
      params.set("take", String(query.take));
    }

    if (query.includeArchived) {
      params.set("includeArchived", "true");
    }

    if (query.laneId) {
      params.set("laneId", query.laneId);
    }

    const search = params.toString();
    return this.request<AgentSessionPage>("GET", search ? `/api/agents?${search}` : "/api/agents");
  };

  getAgent = (id: string) => this.request<AgentSession>("GET", `/api/agents/${id}`);

  startAgent = (request: StartAgentRequest) => this.request<AgentSession>("POST", "/api/agents", request);

  sendMessage = (id: string, prompt: string, attachmentIds: string[] = [], purpose?: AgentRunPurpose) =>
    this.request<AgentSession>("POST", `/api/agents/${id}/messages`, {
      prompt,
      ...(attachmentIds.length > 0 && { attachmentIds }),
      ...(purpose && { purpose })
    });

  uploadAttachment = async (file: File): Promise<UploadedAttachment> => {
    const response = await this.fetcher(`${this.baseUrl}/api/attachments?name=${encodeURIComponent(file.name)}`, {
      method: "POST",
      headers: { Authorization: this.authorization, "Content-Type": file.type || "application/octet-stream" },
      body: file
    });
    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return (await response.json()) as UploadedAttachment;
  };

  uploadTaskAttachment = async (taskId: string, file: File): Promise<UploadTaskAttachmentResponse> => {
    const response = await this.fetcher(`${this.baseUrl}${this.taskPath(taskId)}/attachments?name=${encodeURIComponent(file.name)}`, {
      method: "POST",
      headers: { Authorization: this.authorization, "Content-Type": file.type || "application/octet-stream" },
      body: file
    });
    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return (await response.json()) as UploadTaskAttachmentResponse;
  };

  getTaskAttachmentContent = async (taskId: string, attachmentId: string): Promise<Blob> => {
    const response = await this.fetcher(`${this.baseUrl}${this.taskPath(taskId)}/attachments/${encodeURIComponent(attachmentId)}/content`, {
      method: "GET",
      headers: { Authorization: this.authorization }
    });
    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return await response.blob();
  };

  deleteTaskAttachment = (taskId: string, attachmentId: string) =>
    this.request<TaskContract>("DELETE", `${this.taskPath(taskId)}/attachments/${encodeURIComponent(attachmentId)}`);

  deleteAttachment = (attachmentId: string) => this.request<void>("DELETE", `/api/attachments/${attachmentId}`);

  getAgentAttachment = async (agentId: string, attachmentId: string): Promise<Blob> => {
    const response = await this.fetcher(`${this.baseUrl}/api/agents/${agentId}/attachments/${attachmentId}`, {
      method: "GET",
      headers: { Authorization: this.authorization }
    });
    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return await response.blob();
  };

  getAgentMedia = (agentId: string, query: AgentMediaQuery = {}) => {
    const params = new URLSearchParams();
    const values: [string, string | undefined][] = [
      ["kind", query.kind],
      ...(query.sources ?? []).map((source): [string, string] => ["source", source]),
      ["q", query.search],
      ["before", query.before],
      ["around", query.around],
      ["limit", query.limit === undefined ? undefined : String(query.limit)]
    ];
    for (const [name, value] of values) {
      if (value) {
        params.append(name, value);
      }
    }

    const search = params.toString();
    return this.request<AgentMediaPage>("GET", `/api/agents/${agentId}/media${search ? `?${search}` : ""}`);
  };

  getAgentMediaContent = async (agentId: string, mediaId: string): Promise<Blob> => {
    const response = await this.fetcher(`${this.baseUrl}/api/agents/${agentId}/media/${mediaId}/content`, {
      method: "GET",
      headers: { Authorization: this.authorization }
    });
    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return await response.blob();
  };

  openAgentMedia = (agentId: string, mediaId: string) =>
    this.request<void>("POST", `/api/agents/${agentId}/media/${mediaId}/open`);

  revealAgentMedia = (agentId: string, mediaId: string) =>
    this.request<void>("POST", `/api/agents/${agentId}/media/${mediaId}/reveal`);

  cancelQueuedMessage = (id: string, messageId: string) =>
    this.request<AgentSession>("DELETE", `/api/agents/${id}/messages/${messageId}`);

  stopAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/stop`);
  interruptAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/interrupt`);
  clearAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/clear`);
  changeAgentMode = (id: string, mode: AgentMode) =>
    this.request<AgentSession>("POST", `/api/agents/${id}/mode`, { mode });
  changeAgentModel = (id: string, request: ChangeAgentModelRequest) =>
    this.request<AgentSession>("POST", `/api/agents/${id}/model`, request);

  archiveAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/archive`);
  unarchiveAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/unarchive`);
  markAgentRead = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/read`);

  continueAgent = (id: string, request: ContinueAgentRequest) =>
    this.request<AgentSession>("POST", `/api/agents/${id}/continue`, request);

  getAgentEvents = (id: string, after: number, limit: number) =>
    this.request<AgentEvent[]>("GET", `/api/agents/${id}/events?after=${after}&limit=${limit}`);

  getAgentEventTail = (id: string, limit: number) =>
    this.request<AgentEvent[]>("GET", `/api/agents/${id}/events?limit=${limit}`);

  getAgentEventsBefore = (id: string, before: number, limit: number) =>
    this.request<AgentEvent[]>("GET", `/api/agents/${id}/events?before=${before}&limit=${limit}`);

  getPendingInputs = (query: PendingInputQuery = {}) => {
    const params = new URLSearchParams();
    if (query.state) {
      params.set("state", query.state);
    }

    if (query.laneId) {
      params.set("laneId", query.laneId);
    }

    if (query.limit !== undefined) {
      params.set("limit", String(query.limit));
    }

    const search = params.toString();
    return this.request<PendingInput[]>("GET", search ? `/api/pending-inputs?${search}` : "/api/pending-inputs");
  };

  answerPendingInput = (id: string, answer: AnswerPendingInputRequest) =>
    this.request<PendingInput>("POST", `/api/pending-inputs/${encodeURIComponent(id)}/answer`, answer);

  dismissPendingInput = (id: string) =>
    this.request<PendingInput>("POST", `/api/pending-inputs/${encodeURIComponent(id)}/dismiss`);

  getSettings = () => this.request<Settings>("GET", "/api/settings");

  updateSettings = (settings: UpdateSettingsRequest) => this.request<Settings>("PUT", "/api/settings", settings);

  getEditors = () => this.request<EditorsResponse>("GET", "/api/settings/editors");

  getLaneTokens = (query: LaneTokensQuery) => {
    const params = new URLSearchParams({ from: query.from });
    if (query.to) {
      params.set("to", query.to);
    }

    if (query.agent) {
      params.set("agent", query.agent);
    }

    if (query.repositoryId) {
      params.set("repositoryId", query.repositoryId);
    }

    return this.request<GetLaneTokensResponse>("GET", `/api/costs/lanes?${params.toString()}`);
  };

  getAgentCatalog = () => this.request<AgentCatalog>("GET", "/api/agent-catalog");
  getAgentModels = () => this.request<AgentModelsResponse>("GET", "/api/agent-catalog/models");
  refreshAgentModels = () => this.request<AgentModelsResponse>("POST", "/api/agent-catalog/models/refresh");

  checkAgent = (agentId: string) =>
    this.request<AgentCatalogEntry>("POST", `/api/agent-catalog/${encodeURIComponent(agentId)}/check`);

  installAgentHooks = (agentId: string) =>
    this.request<AgentCatalogEntry>("POST", `/api/agent-catalog/${encodeURIComponent(agentId)}/hooks`);

  removeAgentHooks = (agentId: string) =>
    this.request<AgentCatalogEntry>("DELETE", `/api/agent-catalog/${encodeURIComponent(agentId)}/hooks`);

  getUsageLimits = () => this.request<GetUsageLimitsResponse>("GET", "/api/usage-limits");

  refreshUsageLimits = (agentId?: string) =>
    this.request<GetUsageLimitsResponse>(
      "POST",
      agentId ? `/api/usage-limits/refresh?agentId=${encodeURIComponent(agentId)}` : "/api/usage-limits/refresh"
    );

  getTasks = (repositoryId?: string) =>
    this.request<TaskContract[]>("GET", repositoryId ? `/api/tasks?repositoryId=${encodeURIComponent(repositoryId)}` : "/api/tasks");

  getArchivedTasks = (repositoryId?: string, cursor?: string, take?: number) =>
    this.request<TaskPage>("GET", `/api/tasks/archived${this.taskQuery({ repositoryId, cursor, take: take?.toString() })}`);

  getTrashedTasks = (repositoryId?: string, cursor?: string, take?: number) =>
    this.request<TaskPage>("GET", `/api/tasks/trash${this.taskQuery({ repositoryId, cursor, take: take?.toString() })}`);

  getTask = (id: string) => this.request<TaskContract>("GET", this.taskPath(id));

  createTask = (request: CreateTaskRequest) => this.request<TaskContract>("POST", "/api/tasks", request);

  updateTask = (id: string, request: UpdateTaskRequest) => this.request<TaskContract>("PATCH", this.taskPath(id), request);

  moveTask = (id: string, request: MoveTaskRequest) => this.request<TaskContract>("POST", `${this.taskPath(id)}/move`, request);

  changeTaskState = (id: string, action: TaskStateAction, revision: number) =>
    this.request<TaskContract>("POST", `${this.taskPath(id)}/${action}`, { revision } satisfies RevisionRequest);

  purgeTask = (id: string) => this.request<void>("DELETE", this.taskPath(id));

  emptyTaskTrash = (repositoryId?: string) => this.request<void>("DELETE", `/api/tasks/trash${this.taskQuery({ repositoryId })}`);

  linkTaskIssue = (id: string, number: number) => this.request<TaskContract>("POST", `${this.taskPath(id)}/issue`, { number } satisfies LinkTaskIssueRequest);

  linkTaskLane = (id: string, laneId: string) =>this.request<TaskContract>("POST", `${this.taskPath(id)}/lanes`, { laneId });

  unlinkTaskLane = (id: string, laneId: string) =>
    this.request<TaskContract | undefined>("DELETE", `${this.taskPath(id)}/lanes/${encodeURIComponent(laneId)}`);

  startTaskLane = (id: string, request: StartTaskLaneRequest) =>
    this.request<StartTaskLaneResponse>("POST", `${this.taskPath(id)}/start-lane`, request);

  checkTaskItem = (id: string, request: CheckTaskItemRequest) =>
    this.request<TaskContract>("POST", `${this.taskPath(id)}/check-item`, request);

  refreshTaskFromIssue = (id: string, revision: number) =>
    this.request<TaskContract>("POST", `${this.taskPath(id)}/refresh-from-issue`, { revision } satisfies RevisionRequest);

  getRepositoryLabels = (repositoryId: string) => this.request<TaskLabel[]>("GET", `/api/repos/${encodeURIComponent(repositoryId)}/labels`);

  createRepositoryLabel = (repositoryId: string, request: CreateLabelRequest) =>
    this.request<TaskLabel>("POST", `/api/repos/${encodeURIComponent(repositoryId)}/labels`, request);

  updateLabel = (id: string, request: UpdateLabelRequest) => this.request<TaskLabel>("PATCH", `/api/labels/${encodeURIComponent(id)}`, request);

  deleteLabel = (id: string) => this.request<void>("DELETE", `/api/labels/${encodeURIComponent(id)}`);

  getTaskPrefixes = (repositoryId: string) =>
    this.request<RepositoryTaskPrefix[]>("GET", `/api/repos/${encodeURIComponent(repositoryId)}/task-prefixes`);

  addTaskPrefix = (repositoryId: string, prefix: string) =>
    this.request<Repository>("POST", `/api/repos/${encodeURIComponent(repositoryId)}/task-prefixes`, { prefix } satisfies TaskPrefixRequest);

  makeDefaultTaskPrefix = (repositoryId: string, prefix: string) =>
    this.request<Repository>("PUT", `/api/repos/${encodeURIComponent(repositoryId)}/task-prefixes/default`, { prefix } satisfies TaskPrefixRequest);

  removeTaskPrefix = (repositoryId: string, prefix: string) =>
    this.request<Repository>("DELETE", `/api/repos/${encodeURIComponent(repositoryId)}/task-prefixes/${encodeURIComponent(prefix)}`);

  getIssueRepositories = () => this.request<string[]>("GET", "/api/tasks/issue-repositories");

  getRepositoryIssues = (repositoryId: string) =>
    this.request<GitHubIssue[]>("GET", `/api/repos/${encodeURIComponent(repositoryId)}/issues`);

  importRepositoryIssues = (repositoryId: string, numbers: number[]) =>
    this.request<TaskContract[]>("POST", `/api/repos/${encodeURIComponent(repositoryId)}/issues/import`, { numbers } satisfies ImportIssuesRequest);

  private taskPath(id: string): string {
    return `/api/tasks/${encodeURIComponent(id)}`;
  }

  private taskQuery(values: Record<string, string | undefined>): string {
    const params = new URLSearchParams();
    for (const [name, value] of Object.entries(values)) {
      if (value) {
        params.set(name, value);
      }
    }

    const search = params.toString();
    return search ? `?${search}` : "";
  }

  private lanePath(repositoryId: string, laneId: string): string {
    return `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}`;
  }

  private laneGitPath(repositoryId: string, laneId: string): string {
    return `${this.lanePath(repositoryId, laneId)}/git`;
  }

  private readonly inFlightReads = new Map<string, Promise<unknown>>();

  private request<T>(method: Method, path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
    if (method !== "GET" || signal) {
      return this.send<T>(method, path, body, signal);
    }

    const pending = this.inFlightReads.get(path);
    if (pending) {
      return pending as Promise<T>;
    }

    const read = this.send<T>(method, path).finally(() => this.inFlightReads.delete(path));
    this.inFlightReads.set(path, read);
    return read;
  }

  private async send<T>(method: Method, path: string, body?: unknown, signal?: AbortSignal): Promise<T> {
    const headers: Record<string, string> = { Authorization: this.authorization };
    if (body !== undefined) {
      headers["Content-Type"] = "application/json";
    }

    const response = await this.fetcher(`${this.baseUrl}${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal
    });

    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return response.status === 204 ? (undefined as T) : ((await response.json()) as T);
  }
}
