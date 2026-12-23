import i18next from "i18next";
import ICU from "i18next-icu";
import { defaultLocale, getLocale, subscribeLocale } from "./locale";
import { messages, type MessageKey } from "./resources";

export type MessageValues = Record<string, string | number | boolean | Date | null | undefined>;

const numericValueNames = new Set(["count", "minimum", "maximum", "start", "end", "number"]);

void i18next.use(new ICU()).init({
  lng: defaultLocale,
  fallbackLng: defaultLocale,
  resources: { [defaultLocale]: { translation: messages } },
  keySeparator: false,
  nsSeparator: false,
  interpolation: { escapeValue: false },
  initAsync: false
});

subscribeLocale(() => {
  void i18next.changeLanguage(getLocale());
});

export function hasMessage(code: string | null | undefined): code is MessageKey {
  return !!code && Object.hasOwn(messages, code);
}

export function t(key: MessageKey, values?: MessageValues): string {
  return i18next.t(key as never, values as never) as unknown as string;
}

export function translate(code: string | null | undefined, values: Record<string, string> | undefined, fallback: string): string {
  if (!hasMessage(code)) {
    return fallback;
  }

  try {
    const text = t(code, toMessageValues(values));
    return text === messages[code] && text.includes("{") ? fallback : text;
  } catch {
    return fallback;
  }
}

export function toMessageValues(values: Record<string, string> | undefined): MessageValues {
  const result: MessageValues = {};
  if (!values) {
    return result;
  }

  for (const [name, value] of Object.entries(values)) {
    result[name] = numericValueNames.has(name) && value.trim() !== "" && !Number.isNaN(Number(value)) ? Number(value) : value;
  }
  return result;
}
