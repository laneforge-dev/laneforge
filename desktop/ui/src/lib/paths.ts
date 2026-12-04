interface Segment {
  text: string;
  start: number;
}

function parts(path: string): Segment[] {
  return [...path.matchAll(/[^\\/]+/g)].map((match) => ({ text: match[0], start: match.index }));
}

function isWindowsPath(path: string): boolean {
  return /^[A-Za-z]:/.test(path) || path.includes("\\");
}

function sameSegment(left: string, right: string, ignoreCase: boolean): boolean {
  return ignoreCase ? left.localeCompare(right, undefined, { sensitivity: "accent" }) === 0 : left === right;
}

function runIndex(list: string[], run: string[], ignoreCase: boolean): number {
  for (let index = 0; index + run.length <= list.length; index++) {
    if (run.every((segment, offset) => sameSegment(list[index + offset], segment, ignoreCase))) {
      return index;
    }
  }

  return -1;
}

export function segments(path: string): string[] {
  return parts(path).map((segment) => segment.text);
}

export function baseName(path: string): string {
  return segments(path).at(-1) ?? path.slice(0, 1);
}

export function containsSegment(path: string, ...run: string[]): boolean {
  return runIndex(segments(path), run, isWindowsPath(path)) >= 0;
}

export function segmentsAfter(path: string, ...run: string[]): string[] | null {
  const list = segments(path);
  const index = runIndex(list, run, isWindowsPath(path));
  return index < 0 ? null : list.slice(index + run.length);
}

export function pathBefore(path: string, ...run: string[]): string | null {
  const list = parts(path);
  const index = runIndex(
    list.map((segment) => segment.text),
    run,
    isWindowsPath(path)
  );
  return index < 0 ? null : trimSeparators(path.slice(0, list[index].start));
}

export function trimSeparators(path: string): string {
  return path.replace(/(?<=.)[\\/]+$/, "");
}

export function isUnder(path: string, root: string): boolean {
  const rootSegments = segments(root);
  const pathSegments = segments(path);
  const ignoreCase = isWindowsPath(path) || isWindowsPath(root);
  return rootSegments.length <= pathSegments.length && rootSegments.every((segment, index) => sameSegment(pathSegments[index], segment, ignoreCase));
}

export function relativeTo(root: string, path: string): string | null {
  const rest = segments(path).slice(segments(root).length);
  return isUnder(path, root) && rest.length > 0 ? rest.join("/") : null;
}
