import path from "node:path";
import { Linter } from "eslint";
import { describe, expect, it } from "vitest";
import { boundariesPlugin } from "./importBoundaries.js";

const source = path.resolve(import.meta.dirname, "..", "src");

function lint(code: string, file: string): string[] {
  const linter = new Linter();
  const messages = linter.verify(
    code,
    [{ files: ["**/*.ts"], plugins: { boundaries: boundariesPlugin }, rules: { "boundaries/import-boundaries": "error" } }],
    { filename: path.join(source, file) }
  );
  return messages.map((message) => message.message);
}

describe("import boundaries", () => {
  it("rejects_a_feature_importing_another_feature", () => {
    expect(lint('import { a } from "../radar/RadarView";', "features/repositories/Page.ts")).toHaveLength(1);
  });

  it("rejects_an_alias_import_of_another_feature", () => {
    expect(lint('import { a } from "@/features/radar/RadarView";', "features/repositories/Page.ts")).toHaveLength(1);
  });

  it("rejects_a_dynamic_import_and_a_re_export_of_another_feature", () => {
    expect(lint('const a = import("../radar/RadarView");', "features/repositories/Page.ts")).toHaveLength(1);
    expect(lint('export { a } from "../radar/RadarView";', "features/repositories/Page.ts")).toHaveLength(1);
  });

  it("rejects_state_and_domain_importing_a_feature", () => {
    expect(lint('import { a } from "../features/radar/RadarView";', "state/actions.ts")).toHaveLength(1);
    expect(lint('import { a } from "../../features/radar/RadarView";', "domain/lanes/laneModel.ts")).toHaveLength(1);
  });

  it("rejects_a_shared_component_importing_a_feature", () => {
    expect(lint('import { a } from "../../features/radar/RadarView";', "components/shell/AppRail.ts")).toHaveLength(1);
  });

  it("allows_a_feature_to_import_itself_domain_state_and_components", () => {
    const file = "features/repositories/git/Panel.ts";
    expect(lint('import { a } from "../LaneView";', file)).toEqual([]);
    expect(lint('import { a } from "../../../domain/lanes/laneModel";', file)).toEqual([]);
    expect(lint('import { a } from "../../../state/stores";', file)).toEqual([]);
    expect(lint('import { a } from "@/components/ui/button";', file)).toEqual([]);
  });

  it("allows_the_app_to_import_features", () => {
    expect(lint('import { a } from "../features/radar/RadarView";', "app/App.ts")).toEqual([]);
  });
});
