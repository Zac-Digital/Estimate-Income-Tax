# Walkthrough: Story 1 — Accessible validation, fractional inputs, and GOV.UK navigation shell

Target: branch `feat/accessible-validation-and-govuk-shell` (commit `7f42e2f74dc3d89744172c8aee5dd931ea831389` over `docs/plan-journey-hardening-epic` `dcca4a6ba7a90d2547abb290fadfaa54160c9bf8`)

Current block: **Complete**

## Block 1 — Intent
- [x] **done** (unchanged during review)

> Users receive accessible GOV.UK error summaries, inline errors, plain British-English copy, fractional hours and days support, service navigation, back links, and compliant page titles across all question pages. All valid and invalid form states pass WCAG 2.2 AA Axe checks across eight Playwright browser projects.

*Source:* Verbatim from the Story 1 ticket ([story-accessible-validation-fractional-inputs-and-gov-uk-navigatio.md](../tickets/story-accessible-validation-fractional-inputs-and-gov-uk-navigatio.md)), tracing `REQ-01`–`REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `INV-1`, `INV-2`, and `OKR-1`. Story 2 (`REQ-13`–`REQ-26`, typed `JourneyState`, `CheckAnswers` form removal, `/start` reset, error pages, `CookieService` hardening) and Story 3 (`REQ-31`–`REQ-36`, CSP/security headers, container hardening) remain intentionally out of scope.

## Block 2 — Broad strokes
- [x] **done** (unchanged during review)

Story 1 moves form parsing, canonical formatting, and server-side Back-link resolution into `IncomeTax.Application`, upgrades the shared layout shell to GOV.UK Frontend v6.6.0, and switches all four question pages to raw string binding with accessible error summaries and inline field errors.

1. [JourneyInputParser.cs](../../../../src/IncomeTax.Application/Journey/JourneyInputParser.cs#L8) — deterministic raw-string parser enforcing strict four-step validation precedence and verbatim British-English error copy across every form field.
2. [JourneyBackLinkResolver.cs](../../../../src/IncomeTax.Application/Journey/JourneyBackLinkResolver.cs#L6) — server-computed linear and `?from=check-answers` Back-link routing without JavaScript.
3. [_Layout.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml#L1) — GOV.UK v6.6.0 page shell adding the `BeforeContent` landmark slot, page-owned two-thirds grid, and single ES module initialisation.
4. [Salary.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/Salary.cshtml.cs#L47) — reference PageModel pattern: raw `string?` binding, non-short-circuiting validation synced to `ModelState` and `ErrorSummaryItem`, canonical formatting, and `?from=check-answers` preservation across invalid POSTs.

## Block 3 — Application parsing, formatting, and Back-link rules
- [x] **done** (changed during review)

All validation, currency/decimal formatting, and Back-link rules now live in `IncomeTax.Application` with zero upward dependencies from `IncomeTax.Domain` (`INV-1`). Numeric parsers trim raw input, match non-backtracking ASCII `[0-9]` `[GeneratedRegex]` patterns, check decimal places (`<= 2`) before range checks, and route `decimal.TryParse` overflow to the appropriate out-of-range message.

- [JourneyInputParser.cs — `TryParseSalaryAmount`](../../../../src/IncomeTax.Application/Journey/JourneyInputParser.cs#L20) — parses `£0.01`–`£9,999,999.99` with optional `£` and valid thousand commas; rejects scientific notation, `+`, malformed commas, and non-ASCII digits.
- [JourneyInputParser.cs — `TryParseSalaryPeriod` / `TryParseStatePension`](../../../../src/IncomeTax.Application/Journey/JourneyInputParser.cs#L80) — validates exact `SalaryPeriod` string constants and ordinal ignore-case `true`/`false` radio values.
- [JourneyInputParser.cs — `TryParseDaysWorked` / `TryParseHoursWorked`](../../../../src/IncomeTax.Application/Journey/JourneyInputParser.cs#L111) — shared decimal measure helper covering `0.01`–`7` days and `0.01`–`168` hours up to 2 decimal places.
- [JourneyDisplayFormatter.cs](../../../../src/IncomeTax.Application/Journey/JourneyDisplayFormatter.cs#L5) — `en-GB` salary display (stripping `.00` on whole pounds), salary input pre-population, `0.##` trailing-zero trimming for days/hours, and `Yes`/`No` State Pension formatting.
- [JourneyBackLinkResolver.cs](../../../../src/IncomeTax.Application/Journey/JourneyBackLinkResolver.cs#L6) — returns `CheckAnswers` only when `returnToCheckAnswers` is set and the journey is complete, while guarding `Index` (`null`) and `CheckAnswers` (`StatePension`) against self-loops.

## Block 4 — GOV.UK Frontend v6.6.0 shared shell and partials
- [x] **done** (changed during review)

The shared templates now implement the GOV.UK Frontend v6.6.0 page chrome consistently across all six pages, keeping dynamic `<title>` prefixes tied to `ModelState.IsValid` and placing the Back link inside a `<nav aria-label="Back">` landmark so Axe `best-practice` `region` checks pass.

- [_Head.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_Head.cshtml#L1) — formats `<title>` as `<Heading> - Estimate your Income Tax for the current year - GOV.UK` (omitting the heading prefix on `/` and prefixing `Error: ` when invalid) and emits an absolute `og:image` URL only when `Request.Scheme` and `Request.Host` are present, encoding and trimming `PathBase`.
- [_Header.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_Header.cshtml#L1) — removes v5 `data-module="govuk-header"` and adds `govuk-service-navigation` linking to `asp-page="/Index"`.
- [_Layout.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml#L8) — adds the `BeforeContent` section inside `.govuk-width-container`, adds `govuk-main-wrapper--auto-spacing` on `<main>`, moves `.govuk-grid-row`/`.govuk-grid-column-two-thirds` into individual pages, and removes the duplicate `govuk-frontend.min.js` script tag.
- [_ErrorSummary.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_ErrorSummary.cshtml#L1) & [ErrorSummaryItem.cs](../../../../src/IncomeTax.Presentation.Web/ViewModels/ErrorSummaryItem.cs#L3) — shared GOV.UK error summary (`role="alert"`, `data-module="govuk-error-summary"`) rendering anchor links in explicit DOM order.
- [_BackLink.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Shared/_BackLink.cshtml#L1) — shared server-computed Back link wrapped in `<nav aria-label="Back">`.

## Block 5 — Question forms, fractional inputs, and Check Answers
- [x] **done** (changed during review)

All four question pages switched from typed DataAnnotations binding to raw `string?` binding so invalid text is preserved verbatim and each field emits at most one British-English message linked via `aria-describedby`, with `novalidate` on every `<form>`, `xl` page headings, `#period`/`#pensioner` first-radio IDs, and `?from=check-answers` preserved across invalid POSTs.

- **Worked example (multi-field text + radios):** [Salary.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Salary.cshtml#L1) & [Salary.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/Salary.cshtml.cs#L11) — validates both `Amount` and `Period` without short-circuiting, assigns `id="period"` (keeping `data-testid="period-1"`), upgrades `<h1>` to `govuk-heading-xl`, and formats/pre-populates via `JourneyDisplayFormatter`.
- **Worked example (fractional decimal input):** [HowManyHoursWorked.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/HowManyHoursWorked.cshtml#L1) & [HowManyHoursWorked.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/HowManyHoursWorked.cshtml.cs#L11) — `inputmode="decimal"`, `govuk-input--width-4`, updated decimal hint (`do not`, `37.5`), and `decimal.TryParse` + `FormatDecimalMeasure` on `OnGet()`.
- **Same treatment applied to:**
  - [HowManyDaysWorked.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/HowManyDaysWorked.cshtml#L1) & [HowManyDaysWorked.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/HowManyDaysWorked.cshtml.cs#L11) (`govuk-input--width-3`, `0.01`–`7`, decimal hint `3.5`).
  - [StatePension.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/StatePension.cshtml#L1) & [StatePension.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/StatePension.cshtml.cs#L10) (`id="pensioner"`, `"Yes"`/`"No"` ↔ `"true"`/`"false"` mapping, `<fieldset>` `aria-describedby` omitted when valid).
  - [Index.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/Index.cshtml#L1) (two-thirds grid wrapper, cleared `ViewData["Title"]`, retained *Lorem ipsum* and existing form).
  - [CheckAnswers.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/CheckAnswers.cshtml#L1) & [CheckAnswers.cshtml.cs](../../../../src/IncomeTax.Presentation.Web/Pages/CheckAnswers.cshtml.cs#L9) (`govuk-heading-m` section headings, sentence-case keys and visually hidden suffixes, Back link to `/state-pension`, `asp-route-from="check-answers"` on core `Change` links; Story 2 form/optional-row cleanup left untouched).

## Block 6 — Automated verification (unit, mutation, and Playwright Axe)
- [x] **done** (changed during review)

Unit tests lock down every boundary, precedence order, non-ASCII digit rejection, overflow, canonical decimal format, and Back-link branch in `IncomeTax.Application`, while Playwright tests verify end-to-end validation, fractional journeys, navigation shell compliance, and zero `wcag22aa`/`best-practice` Axe violations across all 8 browser/device projects with JavaScript both enabled and disabled.

- [JourneyInputParserTests.cs](../../../../test/IncomeTax.Application.Unit/Journey/JourneyInputParserTests.cs#L6) — boundary, malformed, non-ASCII digit, `>2 d.p.` precedence, and overflow theories for all five parser methods.
- [JourneyDisplayFormatterTests.cs](../../../../test/IncomeTax.Application.Unit/Journey/JourneyDisplayFormatterTests.cs#L7) — currency round-tripping with `SalarySplit`, whole-pound stripping, and `0.##` trailing-zero trimming.
- [JourneyBackLinkResolverTests.cs](../../../../test/IncomeTax.Application.Unit/Journey/JourneyBackLinkResolverTests.cs#L11) — linear, complete-journey linear, Change-mode complete, Change-mode incomplete fallback, and no-self-loop tests.
- [validation.spec.ts](../../../../test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts#L1) — shell compliance, blank/malformed/out-of-range error recovery, fractional inputs, Change-mode Back links across invalid POSTs, and JS-disabled journeys.
- [accessibility.spec.ts](../../../../test/IncomeTax.Presentation.Web.Functional/tests/accessibility.spec.ts#L1) — Axe scans across every valid and invalid form page with JS enabled and via script-stripped server HTML snapshot when JS is disabled.
- [core-end-to-end.spec.ts](../../../../test/IncomeTax.Presentation.Web.Functional/tests/core-end-to-end.spec.ts#L1) — stable `data-testid` summary-row assertions plus fractional daily and hourly end-to-end journeys.

## Block 7 — Periphery
- [x] **done** (changed during review)

- [Program.cs](../../../../src/IncomeTax.Presentation.Web/Program.cs#L46) — registers `JourneyBackLinkResolver` as a scoped DI service.
- [_ViewImports.cshtml](../../../../src/IncomeTax.Presentation.Web/Pages/_ViewImports.cshtml#L2) — imports `IncomeTax.Presentation.Web.ViewModels` for `ErrorSummaryItem`.
- [story-accessible-validation-fractional-inputs-and-gov-uk-navigatio-plan.md](../tickets/story-accessible-validation-fractional-inputs-and-gov-uk-navigatio-plan.md) — Story 1 build plan marked `built` with triage log and verification record.
