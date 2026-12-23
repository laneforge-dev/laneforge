export const maximumTitleLength = 500;

type BranchNameProblem = "empty" | "invalid";

const forbiddenCharacters = /[\s~^:?*[\\\x00-\x1f\x7f]/;

export function branchNameProblem(name: string): BranchNameProblem | null {
  if (name.trim() === "") {
    return "empty";
  }

  const invalid =
    forbiddenCharacters.test(name) ||
    name.includes("..") ||
    name.includes("@{") ||
    name.includes("//") ||
    name === "@" ||
    name.startsWith("/") ||
    name.startsWith("-") ||
    name.endsWith("/") ||
    name.endsWith(".") ||
    name.endsWith(".lock") ||
    name.split("/").some((part) => part.startsWith(".") || part.endsWith(".lock"));
  return invalid ? "invalid" : null;
}

const prefixPattern = /^[A-Z0-9]{2,6}$/;

export function normalizePrefix(value: string): string {
  return value.trim().toUpperCase();
}

export function isValidPrefix(value: string): boolean {
  return prefixPattern.test(value);
}

const maximumPrefixLength = 6;
const singleWordPrefixLength = 3;

export function suggestedPrefix(repositoryName: string): string {
  const words = repositoryName
    .replace(/([a-z0-9])([A-Z])/g, "$1 $2")
    .split(/[^A-Za-z0-9]+/)
    .filter(Boolean);
  if (words.length === 0) {
    return "";
  }

  const initials = words.map((word) => word[0]).join("").slice(0, maximumPrefixLength);
  const candidate = normalizePrefix(words.length > 1 && initials.length >= 2 ? initials : words[0].slice(0, singleWordPrefixLength));
  return isValidPrefix(candidate) ? candidate : "";
}

const maximumSlugLength = 48;

export function suggestedBranchName(key: string, title: string): string {
  const slug = title
    .normalize("NFKD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .slice(0, maximumSlugLength)
    .replace(/-+$/, "");
  const prefix = key
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
  return [prefix, slug].filter(Boolean).join("-");
}
