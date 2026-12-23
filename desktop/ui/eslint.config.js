import tseslint from "typescript-eslint";
import { boundariesPlugin } from "./eslint/importBoundaries.js";
import { migratedFolders } from "./eslint.migrated.js";

const rawControls = ["button", "input", "select", "textarea"];

const rawControlRules = rawControls.map((name) => ({
  selector: `JSXOpeningElement[name.name='${name}']`,
  message: `Use the shared ${name} primitive from @/components instead of a raw <${name}>.`
}));

const hardcodedTextRules = [
  {
    selector: "JSXText[value=/[A-Za-z]{2}/]",
    message: "Hardcoded UI text. Use t() or <DisplayText> from @/i18n."
  },
  {
    selector: "JSXAttribute[name.name=/^(placeholder|title|aria-label|alt)$/] > Literal",
    message: "Hardcoded UI text in an attribute. Use t() from @/i18n."
  }
];

const languageOptions = { parser: tseslint.parser, parserOptions: { ecmaFeatures: { jsx: true } } };
const primitivesFolder = "src/components/ui";
const notChecked = ["**/*.test.tsx", "**/*.stories.tsx"];

export default [
  { ignores: ["dist/**", "dist-bench/**", "storybook-static/**", "src/design/**", "node_modules/**"] },
  {
    files: ["src/features/**/*.{ts,tsx}", "src/state/**/*.{ts,tsx}", "src/domain/**/*.{ts,tsx}", "src/components/**/*.{ts,tsx}"],
    languageOptions,
    plugins: { boundaries: boundariesPlugin },
    rules: { "boundaries/import-boundaries": "error" }
  },
  {
    files: ["src/features/**/*.tsx"],
    ignores: ["**/*.test.tsx"],
    languageOptions,
    rules: { "no-restricted-syntax": ["warn", ...rawControlRules] }
  },
  {
    files: migratedFolders.map((folder) => `${folder}/**/*.tsx`),
    ignores: [...notChecked, `${primitivesFolder}/**`],
    languageOptions,
    rules: { "no-restricted-syntax": ["error", ...rawControlRules, ...hardcodedTextRules] }
  },
  {
    files: [`${primitivesFolder}/**/*.tsx`],
    ignores: notChecked,
    languageOptions,
    rules: { "no-restricted-syntax": ["error", ...hardcodedTextRules] }
  }
];
