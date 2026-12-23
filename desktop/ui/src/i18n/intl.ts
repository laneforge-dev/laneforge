import { getLocale } from "./locale";

type Factory<TOptions, TFormat> = (locale: string, options: TOptions) => TFormat;

function cached<TOptions extends object, TFormat>(create: Factory<TOptions, TFormat>) {
  const byOptions = new WeakMap<TOptions, Map<string, TFormat>>();
  const withoutOptions = new Map<string, TFormat>();

  return (options?: TOptions, locale: string = getLocale()): TFormat => {
    if (!options) {
      let format = withoutOptions.get(locale);
      if (!format) {
        format = create(locale, {} as TOptions);
        withoutOptions.set(locale, format);
      }
      return format;
    }

    let perLocale = byOptions.get(options);
    if (!perLocale) {
      perLocale = new Map();
      byOptions.set(options, perLocale);
    }

    let format = perLocale.get(locale);
    if (!format) {
      format = create(locale, options);
      perLocale.set(locale, format);
    }
    return format;
  };
}

export const dateTimeFormat = cached<Intl.DateTimeFormatOptions, Intl.DateTimeFormat>((locale, options) => new Intl.DateTimeFormat(locale, options));
export const numberFormat = cached<Intl.NumberFormatOptions, Intl.NumberFormat>((locale, options) => new Intl.NumberFormat(locale, options));
export const relativeTimeFormat = cached<Intl.RelativeTimeFormatOptions, Intl.RelativeTimeFormat>((locale, options) => new Intl.RelativeTimeFormat(locale, options));
export const collator = cached<Intl.CollatorOptions, Intl.Collator>((locale, options) => new Intl.Collator(locale, options));
