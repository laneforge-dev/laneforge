import { onTestFinished, vi } from "vitest";
import { answerFolderPath, folderPathRequestStore } from "../lib/folderPathRequest";

export function answerFolderPaths(path: string | null) {
  const answer = vi.fn((_prompt: string): string | null => path);
  const stop = folderPathRequestStore.subscribe(() => {
    const request = folderPathRequestStore.get();
    if (request) {
      queueMicrotask(() => answerFolderPath(answer(request.prompt)));
    }
  });
  onTestFinished(() => {
    stop();
    folderPathRequestStore.set(null);
  });
  return answer;
}
