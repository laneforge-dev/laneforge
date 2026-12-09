import { ApiError } from "./apiError";
import type { HostConnection } from "./hostConnection";
import type {
  AgentEvent,
  AgentMode,
  AgentSession,
  AgentVendor,
  ContinueAgentRequest,
  CreatePullRequestRequest,
  CreatePullRequestResponse,
  StartAgentRequest,
  UploadedAttachment
} from "./types/agents";
import type { BudgetConfiguration, BudgetStatus, CostQuery, CostSummary, UpdateBudgetsRequest } from "./types/costs";
import type { AnswerPendingInputRequest, PendingInput, PendingInputQuery } from "./types/pendingInputs";
import type { Health } from "./types/health";
import type { AgentMediaPage, AgentMediaQuery } from "./types/media";
import type { GetPluginsResponse } from "./types/plugins";
import type { LaneDiff, LaneFile, LaneHistory, LaneRevisionFile, RadarSnapshot, RevisionKind } from "./types/radar";
import type { RegisterRepositoryRequest, Repository, RepositoryBranches } from "./types/repositories";
import type { AgentTools, Settings, UpdateSettingsRequest } from "./types/settings";
import type { GetUsageLimitsResponse } from "./types/usageLimits";

type Method = "GET" | "POST" | "PUT" | "DELETE";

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

  removeRepository = (id: string) => this.request<void>("DELETE", `/api/repos/${id}`);

  removeLane = (repositoryId: string, laneId: string, deleteFromDisk: boolean) =>
    this.request<void>(
      "DELETE",
      `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}?deleteFromDisk=${deleteFromDisk}`
    );

  getRepositoryBranches = (repositoryId: string) =>
    this.request<RepositoryBranches>("GET", `/api/repos/${repositoryId}/branches`);

  getRadar = (repositoryId: string) => this.request<RadarSnapshot>("GET", `/api/repos/${repositoryId}/radar`);

  getLaneDiff = (repositoryId: string, laneId: string) =>
    this.request<LaneDiff>("GET", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/diff`);

  getLaneFile = (repositoryId: string, laneId: string, path: string) =>
    this.request<LaneFile>(
      "GET",
      `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/file?path=${encodeURIComponent(path)}`
    );
  getLaneHistory = (repositoryId: string, laneId: string) =>
    this.request<LaneHistory>("GET", `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/history`);

  getLaneRevisionFile = (repositoryId: string, laneId: string, kind: RevisionKind, sha: string, path: string) =>
    this.request<LaneRevisionFile>(
      "GET",
      `/api/repos/${repositoryId}/lanes/${encodeURIComponent(laneId)}/${kind === "commit" ? "commits" : "stashes"}/${encodeURIComponent(sha)}/file?path=${encodeURIComponent(path)}`
    );

  getAgents = () => this.request<AgentSession[]>("GET", "/api/agents");

  getAgent = (id: string) => this.request<AgentSession>("GET", `/api/agents/${id}`);

  startAgent = (request: StartAgentRequest) => this.request<AgentSession>("POST", "/api/agents", request);

  sendMessage = (id: string, prompt: string, attachmentIds: string[] = []) =>
    this.request<AgentSession>(
      "POST",
      `/api/agents/${id}/messages`,
      attachmentIds.length === 0 ? { prompt } : { prompt, attachmentIds }
    );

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

  archiveAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/archive`);
  unarchiveAgent = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/unarchive`);
  markAgentRead = (id: string) => this.request<AgentSession>("POST", `/api/agents/${id}/read`);

  continueAgent = (id: string, request: ContinueAgentRequest) =>
    this.request<AgentSession>("POST", `/api/agents/${id}/continue`, request);

  createPullRequest = (id: string, request: CreatePullRequestRequest) =>
    this.request<CreatePullRequestResponse>("POST", `/api/agents/${id}/pull-request`, request);

  getAgentEvents = (id: string, after: number, limit: number) =>
    this.request<AgentEvent[]>("GET", `/api/agents/${id}/events?after=${after}&limit=${limit}`);

  getAgentEventTail = (id: string, limit: number) => this.getAgentEventsBefore(id, 0, limit);

  getAgentEventsBefore = (id: string, before: number, limit: number) =>
    this.request<AgentEvent[]>("GET", `/api/agents/${id}/events?before=${before}&limit=${limit}`);

  getPendingInputs = (query: PendingInputQuery = {}) => {
    const params = new URLSearchParams();
    if (query.state) {
      params.set("state", query.state);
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

  getAgentTools = () => this.request<AgentTools>("GET", "/api/settings/tools");

  getCosts = (query: CostQuery) => {
    const params = new URLSearchParams({ from: query.from, to: query.to, tzOffset: String(query.tzOffset) });
    if (query.repositoryId) {
      params.set("repositoryId", query.repositoryId);
    }

    if (query.vendor) {
      params.set("vendor", query.vendor);
    }

    return this.request<CostSummary>("GET", `/api/costs?${params.toString()}`);
  };

  getBudgets = (timeZoneOffset: number) => this.request<BudgetStatus[]>("GET", "/api/costs/budgets?tzOffset=" + timeZoneOffset);

  applyCostInsight = (kind: string) =>
    this.request<Settings>("POST", `/api/costs/insights/${encodeURIComponent(kind)}/apply`);

  updateBudgets = (budgets: UpdateBudgetsRequest) => this.request<BudgetConfiguration>("PUT", "/api/costs/budgets", budgets);

  getPlugins = () => this.request<GetPluginsResponse>("GET", "/api/plugins");

  recheckPlugins = () => this.request<GetPluginsResponse>("POST", "/api/plugins/recheck");

  installPlugin = (vendor: AgentVendor) =>
    this.request<GetPluginsResponse>("POST", "/api/plugins/install", { vendor });

  removePlugin = (vendor: AgentVendor) =>
    this.request<GetPluginsResponse>("POST", "/api/plugins/remove", { vendor });

  getUsageLimits = () => this.request<GetUsageLimitsResponse>("GET", "/api/usage-limits");

  refreshUsageLimits = (provider?: AgentVendor) =>
    this.request<GetUsageLimitsResponse>(
      "POST",
      provider ? `/api/usage-limits/refresh?provider=${encodeURIComponent(provider)}` : "/api/usage-limits/refresh"
    );

  private async request<T>(method: Method, path: string, body?: unknown): Promise<T> {
    const headers: Record<string, string> = { Authorization: this.authorization };
    if (body !== undefined) {
      headers["Content-Type"] = "application/json";
    }

    const response = await this.fetcher(`${this.baseUrl}${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body)
    });

    if (!response.ok) {
      throw await ApiError.fromResponse(response);
    }

    return response.status === 204 ? (undefined as T) : ((await response.json()) as T);
  }
}
