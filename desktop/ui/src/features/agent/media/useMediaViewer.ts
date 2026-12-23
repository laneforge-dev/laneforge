import { useContext } from "react";
import type { MediaViewer } from "./MediaViewer";
import { MediaViewerContext } from "./MediaViewerContext";

export function useMediaViewer(): MediaViewer | null {
  return useContext(MediaViewerContext);
}
