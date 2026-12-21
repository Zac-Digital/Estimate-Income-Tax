---
title: 'Accessible validation, fractional inputs, and GOV.UK navigation shell'
type: feature
ticket: 1
created: '2026-12-21'
status: built
baseline_revision: 'dcca4a6ba7a90d2547abb290fadfaa54160c9bf8'
route: full
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
  - src/AGENTS.md
  - test/AGENTS.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09, REQ-10, REQ-11, REQ-12, REQ-27, REQ-28, REQ-29, REQ-30, REQ-37, INV-1, INV-2, OKR-1

**Problem:** All four journey forms silently re-render on invalid input with zero GOV.UK error summary, inline error messages, or `Error:` titles; `/days` and `/hours` reject fractional values; and the layout lacks GOV.UK Service Navigation, server-computed Back links, compliant page titles, and v6 markup consistency.

**Approach:** Move deterministic raw-string parsing, canonical decimal/currency formatting, and server-side back-link resolution into `IncomeTax.Application`, then update the Razor Pages shell and four question forms to render accessible GOV.UK Frontend v6.6.0 validation and navigation backed by xUnit and 8-project Playwright Axe tests.

## Boundaries & Constraints

**Always:**
- `INV-1`: `IncomeTax.Application` owns all business parsing, formatting, and back-link rules; `IncomeTax.Domain` holds zero upward project references.
- `INV-2`: Every valid and invalid form page passes `@axe-core/playwright` (`wcag22aa`) across all 8 Playwright browser projects.
- Use British English throughout code, copy, and tests; follow `.editorconfig` (file-scoped namespaces, explicit types, primary constructors, sealed classes) and preserve existing `data-testid` hooks.

**Never:**
- Do not reach into **Story 2** (`2`): `SalaryPeriod` enum / typed `JourneyState` cutover, deleting `SalarySplit`, `JourneyWorkflow`, stage-typed validators, `JourneyFilter` unit tests, `CheckAnswers` `<form>` or optional-row link removal (`REQ-13`, `REQ-14`), `Index` Start-now anchor or `/start` reset (`REQ-15`, `REQ-16`), `400`/`404`/`405`/`500` error pages (`REQ-17`–`REQ-19`), or `CookieService` hardening (`REQ-23`–`REQ-26`).
- Do not reach into **Story 3** (`3`): CSP/security-headers middleware, `no-store`, 16 KB/256 B limits, `__Host-` cookies, HSTS, 60-minute absolute cookie cap, `SetApplicationName`, or container hardening (`REQ-31`–`REQ-36`, `REQ-40`).
- Do not replace *Lorem ipsum* copy on `Index.cshtml`, edit `src/IncomeTax.Presentation.Web/wwwroot/` directly, or add third-party mocking libraries.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
| --- | --- | --- | --- | --- |
| REQ-01..05, REQ-07 | Blank submits on all 4 forms | Empty POST on `/salary`, `/days`, `/hours`, `/state-pension` | HTTP 200; `"Error: "` `<title>`; `govuk-error-summary` linking `#amount`, `#period`, `#days-worked`, `#hours-worked`, `#pensioner`; inline `govuk-error-message` via `aria-describedby` | Exact verbatim British-English copy from `EXPERIENCE.md` |
| REQ-06..08 | Salary parsing valid & invalid | Valid: `£18.50`, `£50,000.00`, `0.01`, `9999999.99`; Invalid: `1e2`, `+100`, `1,2.5`, `££10`, `.5`, `100.`, `100.000`, `0`, `-10`, `10000000`, overflow | Valid values parse and store formatted `en-GB` currency; invalid values preserve raw text | Strict 1 error/field in order: Missing → Malformed → >2 d.p. → Out of range (`<=0` vs `>9,999,999.99`) |
| REQ-09, REQ-11, REQ-12 | Fractional weekly hours | Valid: `0.01`, `37.50`, `40.00`, `168`; Invalid: blank, `abc`, `4e1`, `+40`, `37,5`, `37.555`, `0`, `-1`, `168.01` | `inputmode="decimal"`, `govuk-input--width-4`; stored/rendered as `0.01`, `37.5`, `40`, `168` | Single verbatim error message per failure class; raw text preserved |
| REQ-10, REQ-11, REQ-12 | Fractional weekly days | Valid: `0.01`, `3.50`, `5.00`, `7`; Invalid: blank, `abc`, `1e1`, `+3`, `3,5`, `3.555`, `0`, `-1`, `7.01` | `inputmode="decimal"`, `govuk-input--width-3`; stored/rendered as `0.01`, `3.5`, `5`, `7` | Single verbatim error message per failure class; raw text preserved |
| REQ-27..30 | Navigation shell, titles & Back links | Linear navigation across `/`, `/salary`, `/days`, `/hours`, `/state-pension`, `/check-answers`, plus `?from=check-answers` Change mode | Service navigation on all pages; exact `<title>`; server-computed Back link (`?from=check-answers` returns to `/check-answers` only when journey complete, preserved across invalid POSTs); `xl` `<h1>`; single script init; absolute `og:image` | Incomplete state with `?from=check-answers` falls back to linear prior stage |
| REQ-37, INV-2 | WCAG 2.2 AA accessibility gate | Every valid and invalid form page across all 8 browser projects | Zero `@axe-core/playwright` (`wcag22aa`) violations | Any Axe violation fails the build |

</frozen-after-approval>

## Code Map

- `src/IncomeTax.Domain/Journey/JourneyStage.cs` & `SalaryPeriod.cs` -- Existing stage enum and `const string` period constants; reuse as-is in Story 1 (do not break Story 2 boundary).
- `src/IncomeTax.Application/Journey/JourneyStateRules.cs` -- Existing internal completeness and period checks (`TryValidateComplete`, `HasPeriod`); reuse in `JourneyBackLinkResolver`.
- `src/IncomeTax.Application/Common/SalarySplit.cs` -- Existing stored-salary splitter; keep intact for Story 1 `OnGet` pre-population and existing validators (deleted in Story 2).
- `src/IncomeTax.Presentation.Web/Program.cs` -- DI registration; register scoped `JourneyBackLinkResolver`.
- `src/IncomeTax.Presentation.Web/Pages/Shared/_Head.cshtml`, `_Header.cshtml`, `_Layout.cshtml` -- Shared page template: `<title>` lacks service name and `"Error: "` prefix; relative `og:image`; v5 `data-module="govuk-header"` without service navigation; two-thirds grid baked into layout; no `BeforeContent` Back-link slot; duplicate `govuk-frontend.min.js` `<script>`.
- `src/IncomeTax.Presentation.Web/Pages/Index.cshtml`, `Salary.cshtml(.cs)`, `HowManyDaysWorked.cshtml(.cs)`, `HowManyHoursWorked.cshtml(.cs)`, `StatePension.cshtml(.cs)`, `CheckAnswers.cshtml(.cs)` -- Current Razor Pages: DataAnnotations on typed `decimal?`/`int?`/`bool?` with zero error markup, `int?` + `inputmode="numeric"` on days/hours, `period-1`/`pensioner-1` IDs, `govuk-heading-l` on `/salary`, title-case headings on `CheckAnswers`.
- `test/IncomeTax.Application.Unit/` -- Existing xUnit suite (`DefaultHttpContext`, `EphemeralDataProtectionProvider`, `FakeTimeProvider`); add parser, formatter, and back-link unit tests here.
- `test/IncomeTax.Presentation.Web.Functional/tests/` -- Existing Playwright 8-project suite (`accessibility.spec.ts`, `core-end-to-end.spec.ts`, `journey-guards.spec.ts`); add validation, fractional input, navigation shell, and error-state Axe coverage.

## Tasks & Acceptance

**Execution:**
- [x] `src/IncomeTax.Application/Journey/JourneyInputParser.cs` -- Create `public static partial class` with `[GeneratedRegex(..., RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]` trimming raw inputs and parsing salary amount, period (`TryParseSalaryPeriod(string? raw, out string? period, out string? errorMessage)` matching `SalaryPeriod.*` constants), days, hours, and State Pension in strict precedence `(1) Missing → (2) Malformed → (3) >2 d.p. → (4) Out of range` (mapping regex-matching `decimal.TryParse` overflow on salary, days, and hours to rule 4) with verbatim `EXPERIENCE.md` copy -- Centralises deterministic validation in Application (`REQ-04`, `REQ-06`–`REQ-10`, `INV-1`).
- [x] `src/IncomeTax.Application/Journey/JourneyDisplayFormatter.cs` -- Create `public static class` with `FormatSalary(decimal amount, string period)` (compatible with `SalarySplit.Split`, stripping `.00`), `FormatSalaryInput(decimal amount)` (whole pounds without `.00`, fractional to 2 d.p.), `FormatDecimalMeasure(decimal value)` (`0.##` invariant), and `FormatStatePension(bool overStatePensionAge)` -- Removes business formatting from Razor Pages (`REQ-12`, `INV-1`).
- [x] `src/IncomeTax.Application/Journey/JourneyBackLinkResolver.cs` & `src/IncomeTax.Presentation.Web/Program.cs` -- Create `public sealed class JourneyBackLinkResolver(CookieService cookieService)` returning `JourneyStage?` for linear and `?from=check-answers` targets (ignoring `returnToCheckAnswers` on `Index` → `null` and `CheckAnswers` → `StatePension` to prevent self-loops) and register scoped in DI -- Server-computed Back links without JS (`REQ-29`, `INV-1`).
- [x] `src/IncomeTax.Presentation.Web/Models/ErrorSummaryItem.cs`, `Pages/Shared/_ErrorSummary.cshtml`, `Pages/Shared/_BackLink.cshtml` -- Add shared error summary (`data-testid="error-summary"`) and back-link partials matching GOV.UK Frontend v6.6.0; wrap `_BackLink.cshtml` in `<nav aria-label="Back">` so `BeforeContent` passes Axe `best-practice` `region` and `landmark-unique` rules -- Eliminates duplicated markup and satisfies WCAG/Axe (`REQ-01`, `REQ-29`, `REQ-37`, `INV-2`).
- [x] `src/IncomeTax.Presentation.Web/Pages/Shared/_Head.cshtml`, `_Header.cshtml`, `_Layout.cshtml` -- Format `<title>` as `<Heading> - Estimate your Income Tax for the current year - GOV.UK` (omitting heading prefix on `/` when `ViewData["Title"]` is null/empty) with `"Error: "` prefix when `!ViewData.ModelState.IsValid`; emit absolute `og:image` only when `Context.Request.Host.HasValue` using `Scheme`, `Host.ToUriComponent()`, and `PathBase`; drop v5 `data-module="govuk-header"` and add `govuk-service-navigation` (`data-testid="service-navigation"`); add `BeforeContent` section, move `.govuk-grid-row`/`.govuk-grid-column-two-thirds` into all 6 pages, and keep a single ES module `initAll()` -- Satisfies GOV.UK v6 shell (`REQ-03`, `REQ-27`, `REQ-28`, `REQ-30`).
- [x] `src/IncomeTax.Presentation.Web/Pages/Index.cshtml`, `Salary.cshtml(.cs)`, `HowManyDaysWorked.cshtml(.cs)`, `HowManyHoursWorked.cshtml(.cs)`, `StatePension.cshtml(.cs)`, `CheckAnswers.cshtml(.cs)` -- Wrap all 6 pages in `.govuk-grid-row`/`.govuk-grid-column-two-thirds`; clear `ViewData["Title"]` on `Index.cshtml`; bind raw `string?` + `From` on question pages; parse stored cookie decimals with `decimal.TryParse` + `FormatDecimalMeasure` on `/days`/`/hours` `OnGet()` and map `"Yes"`/`"No"` to `"true"`/`"false"` on `/state-pension` `OnGet()`; validate both `Amount` and `Period` on `/salary` without short-circuiting, adding errors to `ModelState` and building fixed DOM-order `ErrorSummaryItem` lists; render `_ErrorSummary` above `<form>`/`<h1>`, inline `govuk-error-message` (inside `<fieldset>` after `</legend>` for radios, omitting `aria-describedby` on valid radio fieldsets), `govuk-form-group--error`, `govuk-input--error`, first-radio IDs `id="period"`/`id="pensioner"` while preserving `data-testid="period-1"`/`"pensioner-1"`, decimal inputs (`width-3`/`width-4`), updated British-English hints, `xl`/`m` heading scales, `novalidate`, and Back links resolved on both `OnGet()` and invalid `OnPost()`. On `CheckAnswers.cshtml`: set `ViewData["Title"] = "Check your answers"`, Back link to `/state-pension`, `govuk-heading-m` on both `<h2>`s, sentence-case headings/keys/visually hidden suffixes (` gross income`, ` days worked a week`, ` hours worked a week`, ` whether you are over State Pension age`, ` tax code`), and `asp-route-from="check-answers"` on the 4 core `Change` links (leaving `<form>`, optional links, and optional lead-in text untouched for Story 2) -- Delivers accessible forms and navigation (`REQ-01`–`REQ-12`, `REQ-28`–`REQ-30`).
- [x] `test/IncomeTax.Application.Unit/Journey/JourneyInputParserTests.cs`, `JourneyDisplayFormatterTests.cs`, `JourneyBackLinkResolverTests.cs` -- Unit-test every I/O Matrix boundary, precedence case (`>2 d.p.` before out-of-range, trimming, salary/days/hours `decimal` overflow), canonical decimal format, and Back-link branch (including `Index`/`CheckAnswers` no-self-loop guards) -- Locks down Application behaviour and Stryker coverage (`REQ-06`–`REQ-10`, `REQ-12`, `REQ-29`).
- [x] `test/IncomeTax.Presentation.Web.Functional/tests/accessibility.spec.ts`, `validation.spec.ts`, `core-end-to-end.spec.ts` -- Add validation error, fractional hours/days, service navigation, `<title>`, Back link, Change-mode Back link, and invalid-state `wcag22aa` Axe checks across all 8 projects, including `test.describe` blocks with `test.use({ javaScriptEnabled: false })` in `validation.spec.ts` and `accessibility.spec.ts` -- Proves end-to-end compliance with JS on and JS off (`REQ-01`–`REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `INV-2`, `OKR-1`).

**Acceptance Criteria:**
- REQ-01, REQ-02, REQ-03, REQ-05, REQ-07: WHEN any form page receives invalid POST data, the system shall return HTTP 200 with `"Error: "` prefixed to `<title>`, a `govuk-error-summary` linking to the exact field or first radio ID in DOM order, inline `govuk-error-message` bound via `aria-describedby` (hint ID before error ID), and at most one error per invalid field while preserving raw submitted text.
- REQ-27, REQ-28, REQ-29, REQ-30: WHEN a user navigates any page with JavaScript enabled or disabled, the system shall render `govuk-service-navigation`, exact `<title>` strings, server-computed `govuk-back-link` targets, `xl` page headings, sentence-case copy, single script initialisation, and an absolute `og:image` URL.
- REQ-37, INV-2, OKR-1: WHEN the 8-project Playwright suite runs `@axe-core/playwright` (`wcag22aa`) against all valid and invalid form states, the system shall report zero accessibility violations.

## Implementation Notes

- Implemented all Story 1 tasks cleanly within the Story 1 / Story 2 boundary (`JourneyInputParser`, `JourneyDisplayFormatter`, `JourneyBackLinkResolver`, GOV.UK Frontend v6.6.0 shell, accessible form validation, fractional hours/days inputs, and full unit + 8-project Playwright coverage).
- Patched all 4 Pass 1 `quick` review findings (`[0-9]` ASCII digit regexes, JS-disabled Axe scans on all four valid form states, complete-journey linear Back-link tests, and trailing newline on `_Header.cshtml`).
- Final verification: `dotnet test --configuration Release` (369 passed, 0 failed, 0 warnings), `dotnet-stryker` (99.53%, 211/212 killed), and full 8-project Playwright suite (392 passed, 0 failed, 0 Axe violations across JS-enabled and JS-disabled states).

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — Verdicts: 0 high, 3 medium, 1 low, 0 false, 0 maybe-false

| Finding | Verdict | Route | Evidence |
| --- | --- | --- | --- |
| `src/IncomeTax.Application/Journey/JourneyInputParser.cs` (`\d` matches non-ASCII Unicode digits) | `medium` | `patch` | Verified `\d` matches Unicode `\p{Nd}` while `decimal.TryParse` requires ASCII `0-9`, misclassifying non-ASCII digits as Rule 3/Rule 4 instead of Rule 2 malformed; patching regexes to `[0-9]` and adding unit tests. |
| `test/IncomeTax.Presentation.Web.Functional/tests/accessibility.spec.ts` (JS-disabled block omits 4 valid form pages) | `medium` | `patch` | Verified `Accessibility (JavaScript disabled)` omits valid `/salary`, `/days`, `/hours`, and `/state-pension` scans required by `REQ-37` / `EXPERIENCE.md`; adding all 4 valid-page JS-disabled Axe tests. |
| `test/IncomeTax.Application.Unit/Journey/JourneyBackLinkResolverTests.cs` (missing linear complete-journey tests) | `medium` | `patch` | Verified no test runs `returnToCheckAnswers: false` against a complete journey, leaving the 1 surviving Stryker mutant on `JourneyBackLinkResolver` line 14; adding linear complete-journey unit tests. |
| `src/IncomeTax.Presentation.Web/Pages/Shared/_Header.cshtml` (missing final newline) | `low` | `patch` | Verified `\ No newline at end of file` violates `.editorconfig` `insert_final_newline = true`; adding trailing LF. |

## Design Notes

- **Raw `string?` binding + central parser (AD-2):** Replacing `[Required]`/`[Range]` on `decimal?`/`int?`/`bool?` with raw `string?` properties parsed explicitly by `JourneyInputParser` avoids ASP.NET model-binding messages and duplicate errors, preserves attempted input verbatim, and keeps every validation rule unit-testable in `IncomeTax.Application`.
- **Single-pass Story 1 vs Story 2 separation:** Keeping `SalaryPeriod` (`const string`), `SalarySplit`, `CookieService`, and `OnGet`/`OnPostJourneyValidator` signatures intact avoids colliding with Story 2's typed `JourneyState` cutover (`REQ-20`–`REQ-26`). `JourneyInputParser`, `JourneyDisplayFormatter`, and `JourneyBackLinkResolver` cleanly adapt to Story 2's typed models with minimal signature updates later.
- **Shared partials over repeated Razor boilerplate:** `_ErrorSummary.cshtml` and `_BackLink.cshtml` avoid repeating GOV.UK error summary and back-link markup across 4–5 pages while keeping inline field markup explicit and readable per page.
- **Change-mode `?from=check-answers` preservation:** Question PageModels declare `[BindProperty(SupportsGet = true)] public string? From { get; set; }` and emit `<input type="hidden" name="from" value="@Model.From">` when `string.Equals(Model.From, "check-answers", StringComparison.Ordinal)` so Back still targets `/check-answers` after an invalid POST.

## Verification

**Commands:**
- `dotnet test --configuration Release` -- expected: all unit tests and `.editorconfig` build checks pass with 0 warnings/errors.
- `dotnet tool restore && dotnet tool run dotnet-stryker -- --configuration Release -f .github/stryker-mutator-config.json -O StrykerOutput --skip-version-check` -- expected: mutation score clears CI thresholds (target >= 80% on `IncomeTax.Application`).
- `cd test/IncomeTax.Presentation.Web.Functional && npm test -- --project "Google Chrome"` -- expected: fast iteration pass across end-to-end, validation, guard, and Axe specs (JS on and JS off).
- `cd test/IncomeTax.Presentation.Web.Functional && npm test` -- expected: full 8-project Playwright and `wcag22aa` Axe matrix passes with 0 failures and 0 violations.


## Code Review

### 2026-12-21

**Code review complete.** 0 `decision-needed`, 12 `patch`, 2 `defer`, 11 rejected.

- [x] [Review][Patch] Leading-zero comma-grouped salary amounts silently parse as inflated pounds [src/IncomeTax.Application/Journey/JourneyInputParser.cs:214]
- [x] [Review][Patch] Salary period-only validation error path is unverified in Playwright [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:39]
- [x] [Review][Patch] HowManyDaysWorked and StatePension Change-mode and invalid-POST Back links are unverified in Playwright [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:91]
- [x] [Review][Patch] Linear Back-link navigation from CheckAnswers on a complete journey is unverified in Razor Pages [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:210]
- [x] [Review][Patch] CheckAnswers sentence-case heading and Change-link checks in Playwright are case-insensitive [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:211]
- [x] [Review][Patch] GOV.UK v6 heading scale classes and JS-disabled question-page shell checks are unverified [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:34]
- [x] [Review][Patch] StatePension pre-population for stored "Yes" answer is unverified [test/IncomeTax.Presentation.Web.Functional/tests/core-end-to-end.spec.ts:123]
- [x] [Review][Patch] GOV.UK Frontend JS init, HTTP 200 on invalid POST, and error-summary focus transfer are unverified [test/IncomeTax.Presentation.Web.Functional/tests/validation.spec.ts:34]
- [x] [Review][Patch] No-JS Axe helper drops device emulation, uses glob URL routing, and omits conditional CheckAnswers rows [test/IncomeTax.Presentation.Web.Functional/tests/accessibility.spec.ts:17]
- [x] [Review][Patch] Missing govuk-main-wrapper--auto-spacing on main element [src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml:10]
- [x] [Review][Patch] PathBase and scheme guards in _Head.cshtml og:image and _Header.cshtml service navigation link [src/IncomeTax.Presentation.Web/Pages/Shared/_Head.cshtml:8]
- [x] [Review][Patch] Stale from=check-answers hidden input rendered on incomplete journeys [src/IncomeTax.Presentation.Web/Pages/Salary.cshtml:24]
- [x] [Review][Defer] Pre-existing POST /check-answers without OnPost blanks summary values and omits Back link [src/IncomeTax.Presentation.Web/Pages/CheckAnswers.cshtml:18] — deferred: pre-existing defect explicitly owned by Story 2 (REQ-13)
- [x] [Review][Defer] src/AGENTS.md still prescribes framework validation attributes on Razor Page handlers [src/AGENTS.md:21] — deferred: agent-context file edit; refresh via bmad-project-context

#### Rejected

- R4 (`low`): `JourneyBackLinkResolver` optional-stage period guards are unreachable over HTTP because `JourneyFilter` runs `OnGetJourneyValidator` upstream; extra branching adds complexity without runtime benefit.
- R5 (`false`): `govuk-input--width-3` and `govuk-input--width-4` are explicitly required by `DESIGN.md:175` and Story 1 `REQ-11`.
- R6 (`low`): All four PageModels bind raw `string?` with no DataAnnotations and sync error state in one handler; adding a shared base abstraction adds complexity ahead of Story 2.
- R7 (`low`): `FormatSalary` negative/zero inputs are unreachable because `Salary.OnPost` gates on `TryParseSalaryAmount` (`>= 0.01m`), and `StatePension` string cookie mapping is replaced by typed `bool?` in Story 2.
- R13 (`false`): `"Enter your gross income"` vs `"Gross amount..."` copy is verbatim required by `EXPERIENCE.md:312-316`.
- R14 (`low`): `asp-page="/@Model.Value"` matches existing `JourneyStage` naming convention across `JourneyFilter` and validators and is verified end-to-end in Playwright.
- R17 (`low`): Duplicate of R7 — `FormatSalary` `< 0.01m` is unreachable from any caller in the codebase.
- R21 (`false`): `_ErrorSummary.cshtml` cannot receive a null model because every PageModel initialises non-nullable `Errors` to `[]` with `private set`.
- R30 (`false`): `400`/`404`/`405`/`500` error pages are explicitly deferred to Story 2 by Story 1's `Scope hand-off`.
- R31 (`false`): Start page `<title>` omits duplicated heading per `EXPERIENCE.md` and GOV.UK page-template convention.
- R34 (`low`): `£50,000.00`, `168`, and `7` are exhaustively unit-tested at 100% mutation kill rate and Playwright exercises currency prefix, commas, `.00` stripping, and decimal trimming end-to-end.
