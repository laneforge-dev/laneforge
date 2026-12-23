import type { CSSProperties, ReactElement, ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Hint } from "./Hint";

type DataAttributes = Record<`data-${string}`, string>;

export interface FitLabel {
  key: string;
  full: string;
  compact: string;
  hint?: string;
  icon?: ReactElement;
  leading?: ReactElement;
  frame?: { className: string; width: string };
  className?: string;
  attributes?: DataAttributes;
}

interface FitLabelsProps {
  labels: FitLabel[];
  gap?: string;
  characterScale?: number;
  className?: string;
  attributes?: DataAttributes;
}

const compactIconWidth = "1rem";

function characters(labels: FitLabel[], variant: "full" | "compact"): number {
  return labels.reduce((sum, label) => sum + Array.from(label[variant]).length + 1, 0);
}

function fixedWidth(labels: FitLabel[], gap: string): string {
  const frames = labels.flatMap((label) => (label.frame ? [label.frame.width] : []));
  return ["0px", `${Math.max(labels.length - 1, 0)} * ${gap}`, ...frames].join(" + ");
}

function Framed({ label, children }: { label: FitLabel; children: ReactNode }) {
  return (
    <span className={cn("inline-flex items-center gap-1", label.frame?.className)}>
      {label.leading}
      {children}
    </span>
  );
}

function FitLabelItem({ label }: { label: FitLabel }) {
  const item = (
    <span {...label.attributes} className={cn("grid", label.className)}>
      <span data-fit-full="" className="col-start-1 row-start-1 max-w-[max(0px,calc((100cqw-var(--fit-full)+0.5px)*9999))] overflow-hidden">
        <Framed label={label}>{label.full}</Framed>
      </span>
      <span aria-hidden="true" data-fit-compact="" className="col-start-1 row-start-1 inline-flex max-w-[max(0px,calc((var(--fit-full)-100cqw)*9999))] overflow-hidden">
        <Framed label={label}>
          {label.icon}
          {label.compact}
        </Framed>
      </span>
    </span>
  );
  return label.hint ? <Hint label={label.hint}>{item}</Hint> : item;
}

export function FitLabels({ labels, gap = "0.75rem", characterScale = 1, className, attributes }: FitLabelsProps) {
  if (labels.length === 0) {
    return null;
  }

  const fullCharacters = characters(labels, "full");
  const icons = labels.filter((label) => label.icon).length;
  const fixed = fixedWidth(labels, gap);
  const style = {
    "--fit-full": `calc(${fullCharacters * characterScale}ch + ${fixed})`,
    minWidth: `calc(${characters(labels, "compact") * characterScale}ch + ${icons} * ${compactIconWidth} + ${fixed})`
  } as CSSProperties;
  return (
    <span {...attributes} style={style} className={cn("grid min-w-0", className)}>
      <span aria-hidden="true" className="invisible col-start-1 row-start-1 h-0 overflow-hidden break-all whitespace-normal" style={{ fontSize: `${characterScale}em`, paddingRight: `calc(${fixed})` }}>
        {"0".repeat(fullCharacters)}
      </span>
      <span className="@container col-start-1 row-start-1 flex min-w-0 items-center" style={{ columnGap: gap }}>
        {labels.map((label) => (
          <FitLabelItem key={label.key} label={label} />
        ))}
      </span>
    </span>
  );
}
