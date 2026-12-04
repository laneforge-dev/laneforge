const paths = {
  plus: "M8 3v10M3 8h10",
  search: "M7 12a5 5 0 1 0 0-10 5 5 0 0 0 0 10zM11 11l3.5 3.5",
  warning: "M8 2 1.5 13.5h13L8 2zM8 6.5v3.5M8 11.8v.2",
  chevronRight: "M6 3.5 10.5 8 6 12.5",
  chevronDown: "M3.5 6 8 10.5 12.5 6",
  stop: "M4.5 4.5h7v7h-7z",
  agents: "M3 4.5h10v8H3zM6 2.5v2M10 2.5v2M6 8h.01M10 8h.01",
  branch: "M5 2.5v11M5 13.5a1.5 1.5 0 1 0 0 .01M11 5.5a1.5 1.5 0 1 0 0-.01M11 7c0 3-6 2-6 5",
  settings: "M8 10.2a2.2 2.2 0 1 0 0-4.4 2.2 2.2 0 0 0 0 4.4zM8 1.5v2M8 12.5v2M1.5 8h2M12.5 8h2M3.4 3.4l1.4 1.4M11.2 11.2l1.4 1.4M3.4 12.6l1.4-1.4M11.2 4.8l1.4-1.4",
  file: "M4 1.5h5l3 3v10H4zM9 1.5v3h3",
  close: "M4 4l8 8M12 4l-8 8",
  folder: "M1.5 4h5l1.5 1.5h6.5v8h-13z",
  send: "M2 8h11M9 4l4 4-4 4"
} as const;

export type IconName = keyof typeof paths;

interface IconProps {
  name: IconName;
  size?: number;
  className?: string;
}

export function Icon({ name, size = 14, className }: IconProps) {
  return (
    <svg
      className={className}
      width={size}
      height={size}
      viewBox="0 0 16 16"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.4"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d={paths[name]} />
    </svg>
  );
}
