import { execFileSync } from "node:child_process";
import { paths } from "./support/paths";
import { buildUi } from "./support/uiBuild";

export default async function globalSetup(): Promise<void> {
  if (!process.env.LANEFORGE_E2E_SKIP_BUILD) {
    execFileSync("dotnet", ["build", paths.hostProject, "--nologo", "-v", "quiet"], { cwd: paths.repoRoot, stdio: "inherit" });
  }

  await buildUi();
}
