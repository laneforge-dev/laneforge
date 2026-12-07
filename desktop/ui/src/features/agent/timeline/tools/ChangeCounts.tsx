interface ChangeCountsProps {
  added: number;
  removed: number;
}

export function ChangeCounts({ added, removed }: ChangeCountsProps) {
  return (
    <span className="flex-none font-mono text-xs" aria-label={`${added} added, ${removed} removed`}>
      <span className="text-good">+{added}</span> <span className="text-warn">−{removed}</span>
    </span>
  );
}
