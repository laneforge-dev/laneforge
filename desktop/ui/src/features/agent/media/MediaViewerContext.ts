import { createContext } from "react";
import type { MediaViewer } from "./MediaViewer";

export const MediaViewerContext = createContext<MediaViewer | null>(null);
