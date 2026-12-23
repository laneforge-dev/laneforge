import { inTopmostLayer } from "../../lib/overlays";

interface ModelPickerOpener {
  open: () => void;
  anchor: () => Element | null;
}

const openers: ModelPickerOpener[] = [];

export function registerModelPicker(open: () => void, anchor: () => Element | null = () => null): () => void {
  const opener = { open, anchor };
  openers.push(opener);
  return () => {
    const index = openers.lastIndexOf(opener);
    if (index >= 0) {
      openers.splice(index, 1);
    }
  };
}

export function openActiveModelPicker(): boolean {
  const opener = [...openers].reverse().find((candidate) => inTopmostLayer(candidate.anchor()));
  opener?.open();
  return opener !== undefined;
}
