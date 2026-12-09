export interface MediaViewer {
  sessionId: string;
  open: (around: string) => void;
}
