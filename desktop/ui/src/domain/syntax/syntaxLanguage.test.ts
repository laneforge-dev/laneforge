import { describe, expect, it } from "vitest";
import { syntaxLanguageFor } from "./syntaxLanguage";

describe("syntaxLanguageFor", () => {
  it("maps_extensions_and_aliases", () => {
    expect(syntaxLanguageFor("src/a.ts")).toBe("typescript");
    expect(syntaxLanguageFor("src/App.tsx")).toBe("tsx");
    expect(syntaxLanguageFor("C:\\repo\\Program.cs")).toBe("csharp");
    expect(syntaxLanguageFor("main.rs")).toBe("rust");
    expect(syntaxLanguageFor("ci.yml")).toBe("yaml");
    expect(syntaxLanguageFor("README.MD")).toBe("markdown");
  });

  it("maps_project_files_and_well_known_names", () => {
    expect(syntaxLanguageFor("backend/Laneforge.slnx")).toBe("xml");
    expect(syntaxLanguageFor("src/App.csproj")).toBe("xml");
    expect(syntaxLanguageFor("scripts/dev.ps1")).toBe("powershell");
    expect(syntaxLanguageFor("vite.config.mjs")).toBe("javascript");
    expect(syntaxLanguageFor("Dockerfile")).toBe("docker");
    expect(syntaxLanguageFor("desktop/shell/Cargo.lock")).toBe("toml");
  });

  it("returns_null_for_unknown_files", () => {
    expect(syntaxLanguageFor("notes.unknown")).toBeNull();
    expect(syntaxLanguageFor("LICENSE")).toBeNull();
  });
});
