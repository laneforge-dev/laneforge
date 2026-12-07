import { bundledLanguagesInfo } from "shiki/langs";

const byExtension: Record<string, string> = {
  cjs: "javascript",
  mjs: "javascript",
  jsx: "jsx",
  csproj: "xml",
  fsproj: "xml",
  vbproj: "xml",
  props: "xml",
  targets: "xml",
  slnx: "xml",
  xaml: "xml",
  axaml: "xml",
  resx: "xml",
  nuspec: "xml",
  config: "xml",
  svg: "xml",
  plist: "xml",
  h: "c",
  hpp: "cpp",
  hh: "cpp",
  cc: "cpp",
  cxx: "cpp",
  ps1: "powershell",
  psm1: "powershell",
  psd1: "powershell",
  bash: "shellscript",
  zsh: "shellscript",
  jsonc: "jsonc",
  json5: "json5",
  lock: "json",
  editorconfig: "ini",
  env: "dotenv",
  htm: "html",
  mdx: "mdx",
  kts: "kotlin",
  gradle: "groovy",
  tf: "terraform"
};

const byFileName: Record<string, string> = {
  dockerfile: "docker",
  makefile: "make",
  justfile: "just",
  "cargo.lock": "toml",
  "pnpm-lock.yaml": "yaml",
  ".editorconfig": "ini",
  ".env": "dotenv"
};

const languageIds = new Map<string, string>();
for (const info of bundledLanguagesInfo) {
  languageIds.set(info.id, info.id);
  for (const alias of info.aliases ?? []) {
    if (!languageIds.has(alias)) {
      languageIds.set(alias, info.id);
    }
  }
}

export function syntaxLanguageFor(path: string): string | null {
  const name = path.split(/[\\/]/).pop()?.toLowerCase() ?? "";
  const known = byFileName[name];
  if (known) {
    return known;
  }

  const dot = name.lastIndexOf(".");
  if (dot < 0) {
    return null;
  }

  const extension = name.slice(dot + 1);
  const language = byExtension[extension] ?? languageIds.get(extension) ?? null;
  return language && languageIds.has(language) ? languageIds.get(language)! : null;
}
