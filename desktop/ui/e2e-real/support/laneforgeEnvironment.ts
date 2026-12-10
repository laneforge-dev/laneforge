import { HostProcess } from "./hostProcess";
import { Sandbox } from "./sandbox";
import { UiServer } from "./uiServer";

export class LaneforgeEnvironment {
  readonly sandbox: Sandbox;
  private currentHost: HostProcess;
  private currentUi: UiServer;

  private constructor(sandbox: Sandbox, host: HostProcess, ui: UiServer) {
    this.sandbox = sandbox;
    this.currentHost = host;
    this.currentUi = ui;
  }

  get host(): HostProcess {
    return this.currentHost;
  }

  get ui(): UiServer {
    return this.currentUi;
  }

  static async start(): Promise<LaneforgeEnvironment> {
    const sandbox = Sandbox.create();
    const uiUrl = await UiServer.reserve();
    const host = await HostProcess.start(sandbox, uiUrl);
    try {
      const ui = await UiServer.start(uiUrl, host.port, host.token);
      return new LaneforgeEnvironment(sandbox, host, ui);
    } catch (error) {
      await host.stop();
      throw error;
    }
  }

  /** Closes the app like a user would and opens it again on the same database and UI URL. */
  async restart(): Promise<void> {
    const uiUrl = this.currentUi.url;
    await this.currentUi.stop();
    await this.currentHost.stop();
    this.currentHost = await HostProcess.start(this.sandbox, uiUrl);
    this.currentUi = await UiServer.start(uiUrl, this.currentHost.port, this.currentHost.token);
  }

  async stop(keepFiles: boolean): Promise<void> {
    await this.currentUi.stop();
    await this.currentHost.stop();
    if (!keepFiles) {
      this.sandbox.dispose();
    }
  }
}
