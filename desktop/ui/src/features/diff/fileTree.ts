import type { ChangedFile } from "../../api/types/radar";

export interface FileTreeFolder<T extends { path: string } = ChangedFile> {
  name: string;
  path: string;
  folders: FileTreeFolder<T>[];
  files: T[];
}

function emptyFolder<T extends { path: string }>(name: string, path: string): FileTreeFolder<T> {
  return { name, path, folders: [], files: [] };
}

function compress<T extends { path: string }>(folder: FileTreeFolder<T>): FileTreeFolder<T> {
  const folders = folder.folders.map(compress);
  if (folder.path !== "" && folder.files.length === 0 && folders.length === 1) {
    const only = folders[0];
    return { ...only, name: `${folder.name}/${only.name}` };
  }

  return { ...folder, folders };
}

function sortFolder<T extends { path: string }>(folder: FileTreeFolder<T>): FileTreeFolder<T> {
  return {
    ...folder,
    folders: [...folder.folders].sort((left, right) => left.name.localeCompare(right.name)).map(sortFolder),
    files: [...folder.files].sort((left, right) => fileName(left.path).localeCompare(fileName(right.path)))
  };
}

export function fileName(path: string): string {
  return path.slice(path.lastIndexOf("/") + 1);
}

export function buildFileTree<T extends { path: string }>(files: T[]): FileTreeFolder<T> {
  const root = emptyFolder<T>("", "");
  for (const file of files) {
    const parts = file.path.split("/");
    let folder = root;
    for (const part of parts.slice(0, -1)) {
      const path = folder.path === "" ? part : `${folder.path}/${part}`;
      let next = folder.folders.find((candidate) => candidate.path === path);
      if (!next) {
        next = emptyFolder(part, path);
        folder.folders.push(next);
      }
      folder = next;
    }
    folder.files.push(file);
  }

  return sortFolder(compress(root));
}

export function ancestorPaths(path: string | null): string[] {
  if (!path) {
    return [];
  }

  const parts = path.split("/").slice(0, -1);
  return parts.map((_, index) => parts.slice(0, index + 1).join("/"));
}

export function folderPaths<T extends { path: string }>(folder: FileTreeFolder<T>): string[] {
  return folder.folders.flatMap((child) => [child.path, ...folderPaths(child)]);
}

export function folderItems<T extends { path: string }>(folder: FileTreeFolder<T>): T[] {
  return [...folder.files, ...folder.folders.flatMap(folderItems)];
}
