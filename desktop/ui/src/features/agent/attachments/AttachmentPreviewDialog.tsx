import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { useRetainedValue } from "../../../lib/useRetainedValue";

export interface PreviewImage {
  name: string;
  src: string;
  detail: string;
}

interface AttachmentPreviewDialogProps {
  image: PreviewImage | null;
  onClose: () => void;
}

export function AttachmentPreviewDialog({ image: openImage, onClose }: AttachmentPreviewDialogProps) {
  const image = useRetainedValue(openImage);
  return (
    <Dialog open={openImage !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[min(92vw,1200px)]">
        <DialogTitle className="pr-8 text-[15px] [overflow-wrap:anywhere]">{image?.name}</DialogTitle>
        <DialogDescription className="text-xs">{image?.detail}</DialogDescription>
        {image && <img src={image.src} alt={image.name} className="mx-auto max-h-[75vh] max-w-full rounded-sm object-contain" />}
      </DialogContent>
    </Dialog>
  );
}
