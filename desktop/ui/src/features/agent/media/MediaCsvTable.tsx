import { useMemo } from "react";
import { t } from "@/i18n";
import { csvRows } from "./csvRows";

const maxRows = 1000;

interface MediaCsvTableProps {
  text: string;
  name: string;
}

export function MediaCsvTable({ text, name }: MediaCsvTableProps) {
  const { rows, truncated } = useMemo(() => csvRows(text, name, maxRows + 1), [text, name]);
  const [header = [], ...body] = rows;
  const columns = Math.max(0, ...rows.map((row) => row.length));
  const cell = "border-b border-divider px-2.5 py-1 text-left align-top whitespace-pre-wrap";

  return (
    <div className="selectable size-full overflow-auto">
      <table aria-label={name} className="min-w-full border-collapse text-[12px] tabular-nums">
        <thead className="sticky top-0 bg-raised">
          <tr>
            {Array.from({ length: columns }, (_, index) => (
              <th key={index} scope="col" className={`${cell} font-medium text-text`}>
                {header[index] ?? ""}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {body.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {Array.from({ length: columns }, (_, index) => (
                <td key={index} className={cell}>
                  {row[index] ?? ""}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
      {truncated && <p className="m-0 px-2.5 py-2 text-xs text-muted-foreground">{t("agent.media.csvTruncated", { count: String(maxRows) })}</p>}
    </div>
  );
}
