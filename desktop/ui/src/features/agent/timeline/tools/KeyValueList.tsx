interface KeyValueListProps {
  fields: [string, string][];
}

export function KeyValueList({ fields }: KeyValueListProps) {
  if (fields.length === 0) {
    return null;
  }

  return (
    <dl className="m-0 grid grid-cols-[max-content_minmax(0,1fr)] gap-x-3 gap-y-1 text-xs">
      {fields.map(([key, value]) => (
        <div key={key} className="contents">
          <dt className="text-muted-foreground">{key}</dt>
          <dd className="m-0 max-h-40 overflow-auto font-mono whitespace-pre-wrap [word-break:break-word]">{value}</dd>
        </div>
      ))}
    </dl>
  );
}
