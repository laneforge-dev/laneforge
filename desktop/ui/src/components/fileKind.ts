export type FileKind = "code" | "data" | "doc" | "config" | "image" | "script" | "lock" | "database" | "other";

const byExtension: Record<string, FileKind> = {
  ts: "code",
  tsx: "code",
  js: "code",
  jsx: "code",
  mjs: "code",
  cs: "code",
  rs: "code",
  go: "code",
  py: "code",
  java: "code",
  kt: "code",
  swift: "code",
  c: "code",
  cpp: "code",
  h: "code",
  css: "code",
  scss: "code",
  html: "code",
  axaml: "code",
  json: "data",
  jsonl: "data",
  csv: "data",
  md: "doc",
  mdx: "doc",
  txt: "doc",
  rst: "doc",
  yml: "config",
  yaml: "config",
  toml: "config",
  ini: "config",
  xml: "config",
  csproj: "config",
  props: "config",
  targets: "config",
  slnx: "config",
  sln: "config",
  editorconfig: "config",
  gitignore: "config",
  env: "config",
  png: "image",
  jpg: "image",
  jpeg: "image",
  gif: "image",
  svg: "image",
  webp: "image",
  ico: "image",
  icns: "image",
  sh: "script",
  zsh: "script",
  bash: "script",
  ps1: "script",
  lock: "lock",
  db: "database",
  sqlite: "database",
  sql: "database"
};

export function fileKind(path: string): FileKind {
  const name = path.slice(path.lastIndexOf("/") + 1).toLowerCase();
  if (name === "dockerfile" || name === "makefile") {
    return "config";
  }

  const extension = name.includes(".") ? name.slice(name.lastIndexOf(".") + 1) : "";
  return byExtension[extension] ?? "other";
}
