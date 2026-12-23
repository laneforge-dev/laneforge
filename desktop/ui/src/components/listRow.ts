const listRowBaseClass =
  "flex min-h-8 w-full min-w-0 items-center gap-2 rounded-md px-2 text-left text-[13px] text-text outline-none transition-colors duration-fast focus-ring-inset aria-[current=page]:bg-raised";

export const listRowClass = `${listRowBaseClass} hover:bg-raised data-[active=true]:active-row`;

export const commandRowClass = `${listRowBaseClass} data-[selected=true]:active-row`;
