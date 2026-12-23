export const shellItemClass =
  "relative w-full min-w-0 max-w-full justify-start font-normal hover:bg-raised hover:shadow-none active:scale-100";

export const navActiveAttribute = "data-nav-active";

export function navActiveProps(active: boolean): Record<string, string> {
  return active ? { [navActiveAttribute]: "" } : {};
}
