import type { ComponentPropsWithoutRef } from "react";
import ReactMarkdown, { type Components, type Options } from "react-markdown";
import remarkGfm from "remark-gfm";
import "./MarkdownText.css";

const components: Components = {
  a: ({ href, children }: ComponentPropsWithoutRef<"a">) => (
    <span className="markdown__link" title={href}>
      {children}
    </span>
  ),
  table: ({ children }: ComponentPropsWithoutRef<"table">) => (
    <div className="markdown__table-scroll">
      <table>{children}</table>
    </div>
  ),
  img: ({ alt }: ComponentPropsWithoutRef<"img">) => <span className="markdown__image">{alt ? `[${alt}]` : "[image]"}</span>
};

interface MarkdownTextProps {
  text: string;
  components?: Components;
  remarkPlugins?: Options["remarkPlugins"];
}

export function MarkdownText({ text, components: overrides, remarkPlugins = [] }: MarkdownTextProps) {
  return (
    <div className="markdown selectable">
      <ReactMarkdown remarkPlugins={[remarkGfm, ...(remarkPlugins ?? [])]} components={overrides ? { ...components, ...overrides } : components} skipHtml>
        {text}
      </ReactMarkdown>
    </div>
  );
}
