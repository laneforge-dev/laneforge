type Fields = Record<string, unknown>;

function isPlainObject(value: unknown): value is Fields {
  return typeof value === "object" && value !== null && Object.getPrototypeOf(value) === Object.prototype;
}

function isEqual(left: unknown, right: unknown): boolean {
  if (Object.is(left, right)) {
    return true;
  }

  if (Array.isArray(left) && Array.isArray(right)) {
    return left.length === right.length && left.every((item, index) => isEqual(item, right[index]));
  }

  if (left instanceof Set && right instanceof Set) {
    return left.size === right.size && [...left].every((item) => right.has(item));
  }

  if (!isPlainObject(left) || !isPlainObject(right)) {
    return false;
  }

  const keys = Object.keys(left);
  return keys.length === Object.keys(right).length && keys.every((key) => key in right && isEqual(left[key], right[key]));
}

export function keepEqual<T>(previous: T | undefined, next: T): T {
  return previous !== undefined && isEqual(previous, next) ? previous : next;
}

export function keepEqualItems<T>(previous: T[] | undefined, next: T[], keyOf: (item: T) => string): T[] {
  const known = new Map(previous?.map((item) => [keyOf(item), item]));
  return keepEqual(previous, next.map((item) => keepEqual(known.get(keyOf(item)), item)));
}

export function keepEqualSelector<T, S>(select: (state: T) => S): (state: T) => S {
  let last: { state: T; selected: S } | undefined;
  return (state) => {
    if (!last || !Object.is(last.state, state)) {
      last = { state, selected: keepEqual(last?.selected, select(state)) };
    }

    return last.selected;
  };
}
