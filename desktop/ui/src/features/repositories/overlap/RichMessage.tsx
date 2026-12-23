import { Fragment, type ReactNode } from "react";
import { getLocale, t, type MessageKey, type MessageValues } from "@/i18n";

const marker = "\u2063";
const markerPattern = new RegExp(`${marker}(\\d+)${marker}`);

export function Mono({ children }: { children: ReactNode }) {
  return <code className="font-mono text-[12.5px] text-text [overflow-wrap:anywhere]">{children}</code>;
}

export function monoList(names: string[]): ReactNode[] {
  return names.map((name) => <Mono key={name}>{name}</Mono>);
}

interface RichMessageProps {
  id: MessageKey;
  values?: MessageValues;
  parts?: Record<string, ReactNode | ReactNode[]>;
}

export function RichMessage({ id, values = {}, parts = {} }: RichMessageProps) {
  const nodes: ReactNode[] = [];
  const token = (node: ReactNode) => `${marker}${nodes.push(node) - 1}${marker}`;
  const tokens: MessageValues = {};
  for (const [name, part] of Object.entries(parts)) {
    tokens[name] = Array.isArray(part) ? new Intl.ListFormat(getLocale(), { type: "conjunction" }).format(part.map(token)) : token(part);
  }
  const text = t(id, { ...values, ...tokens });
  const pieces = text.split(markerPattern);
  return (
    <>
      {pieces.map((piece, index) => (
        <Fragment key={index}>{index % 2 === 1 ? nodes[Number(piece)] : piece}</Fragment>
      ))}
    </>
  );
}
