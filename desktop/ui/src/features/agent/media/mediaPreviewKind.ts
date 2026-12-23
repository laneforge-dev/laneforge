export type MediaPreviewKind = "image" | "markdown" | "csv" | "json" | "text" | "pdf" | "audio" | "video" | "none";

interface MediaPreviewSubject {
  kind: "Image" | "File";
  name: string;
  mediaType: string;
}

const megabyte = 1024 * 1024;

export const previewLimits: Record<MediaPreviewKind, number> = {
  image: Number.POSITIVE_INFINITY,
  markdown: 2 * megabyte,
  csv: 2 * megabyte,
  json: 2 * megabyte,
  text: 2 * megabyte,
  pdf: 50 * megabyte,
  audio: 100 * megabyte,
  video: 100 * megabyte,
  none: 0
};

const textMediaTypes = new Set([
  "application/xml",
  "application/yaml",
  "application/x-yaml",
  "application/javascript",
  "application/typescript",
  "application/toml",
  "application/sql",
  "application/x-sh",
  "application/x-shellscript"
]);

const textExtensions = new Set([
  "txt", "log", "yaml", "yml", "xml", "html", "htm", "css", "scss", "js", "mjs", "cjs", "jsx", "ts", "tsx", "py", "cs", "go", "rs",
  "java", "kt", "swift", "rb", "php", "c", "h", "cpp", "hpp", "sh", "zsh", "bash", "ps1", "toml", "ini", "cfg", "conf", "env", "sql",
  "graphql", "proto", "gradle", "csproj", "props", "targets", "slnx", "svg", "diff", "patch", "gitignore", "dockerfile", "lock"
]);

const byExtension: Record<string, MediaPreviewKind> = {
  md: "markdown",
  markdown: "markdown",
  csv: "csv",
  json: "json",
  jsonl: "text",
  pdf: "pdf",
  mp3: "audio",
  wav: "audio",
  m4a: "audio",
  ogg: "audio",
  mp4: "video",
  mov: "video",
  webm: "video"
};

function extensionOf(name: string): string {
  const dot = name.lastIndexOf(".");
  return dot < 0 ? name.toLowerCase() : name.slice(dot + 1).toLowerCase();
}

function kindOfMediaType(mediaType: string): MediaPreviewKind | null {
  const type = mediaType.split(";", 1)[0].trim().toLowerCase();
  if (type === "text/markdown") {
    return "markdown";
  }
  if (type === "text/csv") {
    return "csv";
  }
  if (type === "application/json" || type.endsWith("+json")) {
    return "json";
  }
  if (type === "application/pdf") {
    return "pdf";
  }
  if (type.startsWith("audio/")) {
    return "audio";
  }
  if (type.startsWith("video/")) {
    return "video";
  }
  if (type.startsWith("text/") || textMediaTypes.has(type) || type.endsWith("+xml")) {
    return "text";
  }
  return null;
}

export function mediaPreviewKind(media: MediaPreviewSubject): MediaPreviewKind {
  if (media.kind === "Image") {
    return "image";
  }

  const extension = extensionOf(media.name);
  const byName = byExtension[extension] ?? (textExtensions.has(extension) ? "text" : null);
  const declared = kindOfMediaType(media.mediaType);
  if (!declared) {
    return byName ?? "none";
  }
  if (declared === "text" && byName && isTextPreview(byName)) {
    return byName;
  }
  if ((declared === "audio" || declared === "video") && byName === "text") {
    return "text";
  }
  return declared;
}

export function isTextPreview(kind: MediaPreviewKind): boolean {
  return kind === "markdown" || kind === "csv" || kind === "json" || kind === "text";
}

export function exceedsPreviewLimit(kind: MediaPreviewKind, sizeBytes: number | null): boolean {
  return sizeBytes !== null && sizeBytes > previewLimits[kind];
}
