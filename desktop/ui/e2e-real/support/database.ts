import { DatabaseSync, type SQLInputValue } from "node:sqlite";

export function queryRows<T>(databasePath: string, sql: string, ...parameters: SQLInputValue[]): T[] {
  const database = new DatabaseSync(databasePath, { readOnly: true });
  try {
    return database.prepare(sql).all(...parameters) as T[];
  } finally {
    database.close();
  }
}
