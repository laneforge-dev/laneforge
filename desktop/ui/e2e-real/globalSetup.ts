import { execFileSync } from "node:child_process";
import { paths } from "./support/paths";

export default function globalSetup(): void {
  if (process.env.LANEFORGE_E2E_SKIP_BUILD) {
    return;
  }

  execFileSync("dotnet", ["build", paths.hostProject, "--nologo", "-v", "quiet"], { cwd: paths.repoRoot, stdio: "inherit" });
}
