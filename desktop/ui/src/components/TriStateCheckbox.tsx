import { useEffect, useRef } from "react";

export function TriStateCheckbox({
  indeterminate,
  ...props
}: Omit<React.ComponentProps<"input">, "type"> & { indeterminate: boolean }) {
  const ref = useRef<HTMLInputElement>(null);
  useEffect(() => {
    if (ref.current) {
      ref.current.indeterminate = indeterminate;
    }
  }, [indeterminate]);
  return <input ref={ref} type="checkbox" className="size-3.5 flex-none accent-[var(--accent)]" {...props} />;
}
