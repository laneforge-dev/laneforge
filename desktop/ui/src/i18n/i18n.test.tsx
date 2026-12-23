import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { ApiError } from "@/api/apiError";
import { collator, DisplayText, dateTimeFormat, defaultLocale, formatFieldError, formatProblem, getLocale, hasMessage, numberFormat, setLocale, t, toMessageValues, translate } from "@/i18n";

afterEach(() => {
  setLocale(defaultLocale);
});

function problem(errorCode: string | null, values: Record<string, string> = {}, detail = "Server detail"): ApiError {
  return new ApiError(400, "Bad request", detail, errorCode, {}, [], values);
}

describe("t", () => {
  it("fills_icu_placeholders", () => {
    expect(t("Validation.OutOfRange", { minimum: 1, maximum: 9 })).toBe("The value must be between 1 and 9.");
  });
});

describe("DisplayText", () => {
  it("translates_known_code_with_values", () => {
    render(<DisplayText value={{ code: "Validation.PeriodTooLong", text: "fallback", values: { maximum: "31" } }} />);
    expect(screen.getByText(/31/)).toBeInTheDocument();
    expect(screen.queryByText("fallback")).not.toBeInTheDocument();
  });

  it("shows_the_sign_in_command_as_plain_text", () => {
    render(<DisplayText value={{ code: "Readiness.NotSignedIn", text: "fallback", values: { agent: "Claude", command: "claude auth login" } }} />);
    expect(screen.getByText("Claude is not signed in. Run claude auth login in a terminal, then check again.")).toBeInTheDocument();
  });

  it("falls_back_to_text_for_unknown_code", () => {
    render(<DisplayText value={{ code: "Unknown.Code", text: "Plain fallback", values: {} }} />);
    expect(screen.getByText("Plain fallback")).toBeInTheDocument();
  });
});

describe("formatProblem", () => {
  it("translates_by_error_code_and_values", () => {
    expect(formatProblem(problem("Validation.PeriodTooLong", { maximum: "31" }))).toContain("31");
    expect(formatProblem(problem("Validation.PeriodTooLong", { maximum: "31" }))).not.toBe("Server detail");
  });

  it("falls_back_to_detail_for_unknown_code", () => {
    expect(formatProblem(problem("Unknown.Code"))).toBe("Server detail");
  });

  it("translates_agent_unavailable_by_its_reason_code", () => {
    expect(formatProblem(problem("Agent.Unavailable", { reason: "Readiness.HooksMissing", agent: "Claude" }))).toBe(
      t("Readiness.HooksMissing", { agent: "Claude" })
    );
  });

  it("keeps_agent_unavailable_text_for_unknown_reason", () => {
    expect(formatProblem(problem("Agent.Unavailable", { reason: "Unknown.Reason" }))).toBe(t("Agent.Unavailable"));
  });

  it("falls_back_to_detail_without_code", () => {
    expect(formatProblem(problem(null))).toBe("Server detail");
  });

  it("falls_back_to_title_without_detail", () => {
    expect(formatProblem(problem(null, {}, ""))).toBe("Bad request");
  });
});

describe("formatFieldError", () => {
  it("translates_known_code", () => {
    expect(formatFieldError({ field: "path", code: "Validation.PeriodTooLong", text: "fallback", values: { maximum: "7" } })).toContain("7");
  });

  it("falls_back_to_text", () => {
    expect(formatFieldError({ field: "path", code: "Nope", text: "fallback", values: {} })).toBe("fallback");
  });
});

describe("translate", () => {
  it("falls_back_when_a_required_value_is_missing", () => {
    expect(translate("Readiness.SignInExpiresSoon", {}, "fallback text")).toBe("fallback text");
  });
});

describe("hasMessage", () => {
  it("is_false_for_empty_and_unknown_codes", () => {
    expect(hasMessage(null)).toBe(false);
    expect(hasMessage("")).toBe(false);
    expect(hasMessage("constructor")).toBe(false);
    expect(hasMessage("Validation.Required")).toBe(true);
  });
});

describe("toMessageValues", () => {
  it("converts_numeric_names_only", () => {
    expect(toMessageValues({ maximum: "31", version: "1.2", agent: "7" })).toEqual({ maximum: 31, version: "1.2", agent: "7" });
  });
});

describe("locale", () => {
  it("starts_as_en_us_and_sets_html_lang", () => {
    expect(getLocale()).toBe("en-US");
    setLocale("de-DE");
    expect(document.documentElement.lang).toBe("de-DE");
  });

  it("feeds_intl_factories", () => {
    const date = new Date(Date.UTC(2030, 0, 5, 12));
    const options: Intl.DateTimeFormatOptions = { month: "short", day: "numeric", timeZone: "UTC" };
    expect(dateTimeFormat(options).format(date)).toBe("Jan 5");
    setLocale("de-DE");
    expect(dateTimeFormat(options).format(date)).toBe("5. Jan.");
    expect(numberFormat().format(1234.5)).toBe("1.234,5");
    expect(collator().resolvedOptions().locale).toBe("de");
  });

  it("caches_one_formatter_per_options_and_locale", () => {
    const options: Intl.NumberFormatOptions = { maximumFractionDigits: 1 };
    expect(numberFormat(options)).toBe(numberFormat(options));
    expect(numberFormat(options, "fr-FR")).not.toBe(numberFormat(options, "en-US"));
  });
});
