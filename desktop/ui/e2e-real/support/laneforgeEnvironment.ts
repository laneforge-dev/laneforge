import { ApiClient } from "../../src/api/apiClient";
import { HostProcess } from "./hostProcess";
import { type AgentInstall, Sandbox } from "./sandbox";
import { UiServer } from "./uiServer";

const resetPath = "/api/test/reset";

export class LaneforgeEnvironment {
  readonly sandbox: Sandbox;
  readonly ui: UiServer;
  private currentHost: HostProcess;

  private constructor(sandbox: Sandbox, host: HostProcess, ui: UiServer) {
    this.sandbox = sandbox;
    this.currentHost = host;
    this.ui = ui;
  }

  get host(): HostProcess {
    return this.currentHost;
  }

  get hostUrl(): string {
    return `http://127.0.0.1:${this.currentHost.port}`;
  }

  client(): ApiClient {
    return new ApiClient({ port: this.currentHost.port, token: this.currentHost.token });
  }

  static async start(): Promise<LaneforgeEnvironment> {
    const sandbox = Sandbox.create();
    const uiUrl = await UiServer.reserve();
    const host = await HostProcess.start(sandbox, uiUrl);
    try {
      let environment: LaneforgeEnvironment | null = null;
      const ui = await UiServer.start(uiUrl, () => {
        const current = environment?.host ?? host;
        return { port: current.port, token: current.token };
      });
      environment = new LaneforgeEnvironment(sandbox, host, ui);
      return environment;
    } catch (error) {
      await host.stop();
      throw error;
    }
  }

  async reset(agents: AgentInstall = "fake"): Promise<void> {
    this.sandbox.useAgentSeed(agents);
    const response = await fetch(`${this.hostUrl}${resetPath}`, {
      method: "POST",
      headers: { Authorization: `Bearer ${this.currentHost.token}` }
    });
    if (response.status !== 204) {
      throw new Error(`Reset failed with ${response.status}: ${await response.text()}\n${this.currentHost.log.join("")}`);
    }
    this.sandbox.clearPerTestFiles();
  }

  async restart(): Promise<void> {
    await this.currentHost.stop();
    this.currentHost = await HostProcess.start(this.sandbox, this.ui.url);
  }

  async stop(keepFiles: boolean): Promise<void> {
    await this.ui.stop();
    await this.currentHost.stop();
    if (!keepFiles) {
      this.sandbox.dispose();
    }
  }
}
