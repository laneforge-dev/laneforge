import { TruncatedText } from "@/components/TruncatedText";

export function HeaderSubtitle({ text, fullText = text }: { text: string; fullText?: string }) {
  return (
    <TruncatedText text={fullText} className="block">
      {text}
    </TruncatedText>
  );
}
