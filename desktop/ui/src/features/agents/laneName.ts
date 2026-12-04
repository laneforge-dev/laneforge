const pattern = /^[a-z0-9][a-z0-9-]{0,63}$/;

export function isValidLaneName(name: string): boolean {
  return pattern.test(name);
}

export function suggestLaneName(prompt: string): string {
  return prompt
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .split("-")
    .slice(0, 4)
    .join("-")
    .slice(0, 40)
    .replace(/-+$/, "");
}
