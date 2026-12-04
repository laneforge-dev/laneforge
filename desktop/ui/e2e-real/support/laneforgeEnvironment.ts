import { HostProcess } from "./hostProcess";
import { Sandbox } from "./sandbox";
import { UiServer } from "./uiServer";

export class LaneforgeEnvironment {
  readonly sandbox: Sandbox;
  readonly host: HostProcess;
  readonly ui: UiServer;

  private constructor(sandbox: Sandbox, host: HostProcess, ui: UiServer) {
    this.sandbox = sandbox;
    this.host = host;
    this.ui = ui;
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

  async stop(keepFiles: boolean): Promise<void> {
    await this.ui.stop();
    await this.host.stop();
    if (!keepFiles) {
      this.sandbox.dispose();
    }
  }
}
