import { createStore } from "../state/createStore";

interface FolderPathRequest {
  title: string;
  prompt: string;
  resolve: (path: string | null) => void;
}

export const folderPathRequestStore = createStore<FolderPathRequest | null>(null);

export function askForFolderPath(title: string, prompt: string): Promise<string | null> {
  folderPathRequestStore.get()?.resolve(null);
  return new Promise((resolve) => {
    folderPathRequestStore.set({ title, prompt, resolve });
  });
}

export function answerFolderPath(path: string | null): void {
  const request = folderPathRequestStore.get();
  folderPathRequestStore.set(null);
  request?.resolve(path?.trim() || null);
}
