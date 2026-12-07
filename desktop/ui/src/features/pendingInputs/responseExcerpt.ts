export function responseExcerpt(text: string, length: number, flatten = true): string {
  const source = flatten ? text.replace(/\s+/g, " ").trim() : text.trim();
  return source.length > length ? `${source.slice(0, length).trimEnd()}…` : source;
}
