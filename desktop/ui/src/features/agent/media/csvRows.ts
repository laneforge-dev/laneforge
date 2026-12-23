interface CsvRows {
  rows: string[][];
  truncated: boolean;
}

function delimiterOf(text: string, name: string): string {
  if (name.toLowerCase().endsWith(".tsv")) {
    return "\t";
  }

  const firstLine = text.slice(0, text.indexOf("\n") < 0 ? text.length : text.indexOf("\n"));
  return firstLine.split(";").length > firstLine.split(",").length ? ";" : ",";
}

export function csvRows(text: string, name: string, maxRows: number): CsvRows {
  const delimiter = delimiterOf(text, name);
  const rows: string[][] = [];
  let row: string[] = [];
  let cell = "";
  let quoted = false;
  let index = 0;

  const endRow = () => {
    row.push(cell);
    cell = "";
    if (row.length > 1 || row[0] !== "") {
      rows.push(row);
    }
    row = [];
  };

  while (index < text.length && rows.length < maxRows) {
    const char = text[index];
    if (quoted) {
      if (char === '"' && text[index + 1] === '"') {
        cell += '"';
        index++;
      } else if (char === '"') {
        quoted = false;
      } else {
        cell += char;
      }
    } else if (char === '"' && cell === "") {
      quoted = true;
    } else if (char === delimiter) {
      row.push(cell);
      cell = "";
    } else if (char === "\n") {
      endRow();
    } else if (char !== "\r") {
      cell += char;
    }
    index++;
  }

  const truncated = rows.length >= maxRows && text.slice(index).trim() !== "";
  if (!truncated && (cell !== "" || row.length > 0)) {
    endRow();
  }

  return { rows, truncated };
}
