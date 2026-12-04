import path from "node:path";

const uiRoot = path.resolve(import.meta.dirname, "..", "..");

export const paths = {
  uiRoot,
  repoRoot: path.resolve(uiRoot, "..", ".."),
  fakeBin: path.resolve(uiRoot, "e2e-real", "fixtures", "bin"),
  hostProject: path.resolve(uiRoot, "..", "..", "backend", "src", "Laneforge.Host", "Laneforge.Host.csproj"),
  hostAssembly: path.resolve(uiRoot, "..", "..", "backend", "src", "Laneforge.Host", "bin", "Debug", "net10.0", "Laneforge.Host.dll")
};
