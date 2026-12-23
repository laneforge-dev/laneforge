import { Toaster as SonnerToaster, toast, type ToasterProps as SonnerToasterProps } from "sonner";
import { CircleCheck, CircleX, Info, LoaderCircle, TriangleAlert } from "lucide-react";
import { useToastBottomOffset } from "./toastClearance";
import { dedupeIdenticalToasts } from "./toast-dedupe";

export const toastDurationMs = 4000;

dedupeIdenticalToasts(toast);

const toastIcons = {
  success: <CircleCheck aria-hidden="true" />,
  error: <CircleX aria-hidden="true" />,
  warning: <TriangleAlert aria-hidden="true" />,
  info: <Info aria-hidden="true" />,
  loading: <LoaderCircle aria-hidden="true" className="animate-spin" />
};

type ToasterProps = Omit<SonnerToasterProps, "toastOptions" | "icons" | "closeButton" | "position"> & {
  closeButtonAriaLabel: string;
};

export function Toaster({ closeButtonAriaLabel, ...props }: ToasterProps) {
  const bottomOffset = useToastBottomOffset();
  return (
    <SonnerToaster
      offset={{ bottom: bottomOffset }}
      {...props}
      position="bottom-right"
      closeButton
      icons={toastIcons}
      toastOptions={{ unstyled: true, className: "lf-toast", closeButtonAriaLabel, duration: toastDurationMs }}
    />
  );
}
