const laneNameMaxLength = 80;
const branchSlugMaxLength = 48;
const fallbackBranchSlug = "lane";

const reservedName = "main";
const controlCharacter = /\p{Cc}/u;
const nonSpacingMarks = /\p{Mn}/gu;
const transliterations: Record<string, string> = { ß: "ss", æ: "ae", œ: "oe", ø: "o", ł: "l", đ: "d", ð: "d", þ: "th", ı: "i" };

export function normalizeLaneName(name: string): string {
  return name.trim();
}

export function isValidLaneName(name: string): boolean {
  const trimmed = normalizeLaneName(name);
  return trimmed !== "" && trimmed.length <= laneNameMaxLength && trimmed.toLowerCase() !== reservedName && !controlCharacter.test(trimmed);
}

export function shortenLaneName(text: string): string {
  const flat = text.replace(/\p{Cc}/gu, " ").trim();
  return flat.length <= laneNameMaxLength ? flat : flat.slice(0, laneNameMaxLength).trimEnd();
}

function truncateSlug(slug: string, maxLength: number): string {
  if (slug.length <= maxLength) {
    return slug;
  }

  let cut = slug.slice(0, maxLength);
  const lastDash = cut.lastIndexOf("-");
  if (lastDash > Math.floor(maxLength / 2)) {
    cut = cut.slice(0, lastDash);
  }
  return cut.replace(/^-+|-+$/g, "");
}

export function branchSlug(text: string, maxLength = branchSlugMaxLength): string {
  if (text.trim() === "") {
    return "";
  }

  let slug = "";
  let pendingDash = false;
  for (const character of text.normalize("NFD").replace(nonSpacingMarks, "")) {
    const lower = character.toLowerCase();
    const letters = /^[a-z0-9]$/.test(lower) ? lower : transliterations[lower];
    if (letters === undefined) {
      pendingDash = true;
      continue;
    }

    if (pendingDash && slug !== "") {
      slug += "-";
    }
    slug += letters;
    pendingDash = false;
  }
  return truncateSlug(slug, maxLength);
}

export function uniqueBranch(prefix: string, slug: string, taken: ReadonlySet<string>): string {
  const root = slug === "" ? fallbackBranchSlug : slug;
  if (!taken.has(prefix + root)) {
    return prefix + root;
  }

  for (let attempt = 2; ; attempt++) {
    const suffix = `-${attempt}`;
    const candidate = `${prefix}${truncateSlug(root, branchSlugMaxLength - suffix.length)}${suffix}`;
    if (!taken.has(candidate)) {
      return candidate;
    }
  }
}

export function taskBranchSlug(key: string, name: string): string {
  const keySlug = branchSlug(key);
  const nameSlug = branchSlug(name, Math.max(0, branchSlugMaxLength - keySlug.length - 1));
  return [keySlug, nameSlug].filter(Boolean).join("-");
}
