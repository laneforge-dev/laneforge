import path from "node:path";

const uiRoot = path.resolve(import.meta.dirname, "..", "..");
const fakeBin = path.resolve(uiRoot, "e2e-real", "fixtures", "bin");

export function fakeTool(name: "claude" | "codex" | "gh"): string {
  return path.join(fakeBin, process.platform === "win32" ? `${name}.cmd` : name);
}

export const paths = {
  uiRoot,
  repoRoot: path.resolve(uiRoot, "..", ".."),
  fakeBin,
  uiBuild: path.resolve(uiRoot, "test-results", "e2e-real-ui"),
  hostProject: path.resolve(uiRoot, "..", "..", "backend", "src", "Laneforge.Server", "Laneforge.Server.csproj"),
  hostAssembly: path.resolve(uiRoot, "..", "..", "backend", "src", "Laneforge.Server", "bin", "Debug", "net10.0", "Laneforge.Server.dll")
};
