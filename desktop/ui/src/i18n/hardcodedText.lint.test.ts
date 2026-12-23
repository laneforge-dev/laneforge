import path from "node:path";
import { ESLint } from "eslint";
import { describe, expect, it } from "vitest";
import { migratedFolders } from "../../eslint.migrated.js";

const root = path.resolve(import.meta.dirname, "../..");
const eslint = new ESLint({ cwd: root, overrideConfigFile: path.join(root, "eslint.config.js") });

async function messagesFor(code: string, folder: string): Promise<string[]> {
  const [result] = await eslint.lintText(code, { filePath: path.join(root, folder, "Sample.tsx") });
  return result.messages.map((message) => message.message);
}

describe("hardcoded text rule", () => {
  const migrated = migratedFolders[0];

  it("flags_jsx_text", async () => {
    expect(await messagesFor("export const A = () => <p>Save changes</p>;", migrated)).toEqual([expect.stringContaining("Hardcoded UI text")]);
  });

  it("flags_text_attributes", async () => {
    const messages = await messagesFor('export const A = () => <img alt="Logo" title="Laneforge" aria-label="Close" placeholder="Name" />;', migrated);
    expect(messages).toHaveLength(4);
  });

  it("allows_translated_and_symbol_only_text", async () => {
    const code = 'import { t } from "@/i18n";\nexport const A = () => <p title={t("app.name")}>{t("app.name")} · 12</p>;';
    expect(await messagesFor(code, migrated)).toEqual([]);
  });

  it("does_not_apply_outside_migrated_folders", async () => {
    expect(await messagesFor("export const A = () => <p>Save changes</p>;", "src/features/notMigrated")).toEqual([]);
  });
});
