# Codebase Audit Findings (`Domain`, `Application`, `Presentation.Web`)

**Date:** 2026-12-21
**Baseline commit:** `development` (including PR #206)
**Reviewers:** Winston (architecture & correctness), Security Reviewer (ASP.NET Core & container hardening), Sally & Murat (GOV.UK Design System, WCAG 2.2 AA, and testability).

## Critical Findings

1. **Silent form validation failures (`Salary`, `HowManyDaysWorked`, `HowManyHoursWorked`, `StatePension`, `_Head`):**
   - `src/IncomeTax.Presentation.Web/Pages/Salary.cshtml:10-75`, `HowManyDaysWorked.cshtml:9-24`, `HowManyHoursWorked.cshtml:9-24`, `StatePension.cshtml:9-37`, `Shared/_Head.cshtml:3`, and all four `*.cshtml.cs` files.
   - Invalid `POST` submissions return `Page()` (HTTP 200) with zero `govuk-error-summary`, `govuk-form-group--error`, `govuk-error-message`, `govuk-input--error`, error `aria-describedby` wiring, or `Error: ` `<title>` prefix. DataAnnotations omit plain British-English `ErrorMessage` strings. First radios use `id="period-1"` / `id="pensioner-1"` rather than `#period` / `#pensioner`.

2. **Unhandled `POST /check-answers` blanks all displayed answers:**
   - `src/IncomeTax.Presentation.Web/Pages/CheckAnswers.cshtml:12,130-132`, `CheckAnswers.cshtml.cs:8-30`.
   - `CheckAnswers.cshtml` wraps summary lists and `"Calculate take-home pay"` in `<form method="post">`, but `CheckAnswers.cshtml.cs` defines only `OnGet()`. Submitting falls through without running `OnGet()`, rendering HTTP 200 with all display properties `null`.
   - **Owner decision (2026-12-21):** Remove `<form method="post">` from `CheckAnswers` for now until the calculation results stage exists.

3. **Missing Production error/status-code handling and global `JourneyFilter` crash on non-journey pages:**
   - `src/IncomeTax.Presentation.Web/Program.cs:16-17,69-82`, `Filters/JourneyFilter.cs:27-32`, `src/IncomeTax.Application/Journey/OnGetJourneyValidator.cs:9-17`.
   - Neither `UseExceptionHandler` nor `UseStatusCodePagesWithReExecute` is configured, so `400`, `404`, `405`, and `500` return empty 0-byte responses. Global `JourneyFilter` passes every `ViewEnginePath` to `OnGetJourneyValidator.IsValid`, throwing `ArgumentOutOfRangeException` on any non-journey Razor Page (such as `/Error`).

4. **Zero unit or functional tests cover validation failures or error-state accessibility:**
   - `test/IncomeTax.Presentation.Web.Functional/tests/core-end-to-end.spec.ts`, `accessibility.spec.ts`.
   - All Playwright tests submit valid happy-path data only; `@axe-core/playwright` (`wcag22aa`) is never run against invalid `ModelState` responses.

## Important Findings

### Architecture & Correctness

5. **Business rules, canonical formatting, forward routing, and tax constants leak into untested `PageModel`s:**
   - `Salary.cshtml.cs:37-52`, `StatePension.cshtml.cs:16-22,33`, `CheckAnswers.cshtml.cs:14`, `.github/workflows/sonarqube.yml:68`.
   - `Salary.OnPost` owns currency serialisation (`$"{Amount?.ToString("C", Culture).Replace(".00", "")} {Period}"`), stale optional-stage eviction (`Remove(HowManyHoursWorked)` / `Remove(HowManyDaysWorked)`), and forward route selection. `CheckAnswers` hardcodes `TaxCode = "1257L"`. `Presentation.Web` is excluded from xUnit, Stryker, and SonarQube coverage (`Pages/**`).

6. **`[RegularExpression]` on `decimal? Salary.Amount` validates post-binding `ToString()` and triggers duplicate `ModelState` errors:**
   - `Salary.cshtml.cs:14-19`, `HowManyDaysWorked.cshtml.cs:12-15`, `HowManyHoursWorked.cshtml.cs:12-15`.
   - `FloatingPointTypeModelBinder` parses strings before `[RegularExpression(@"^\d+(\.\d{1,2})?$")]` runs on `Amount.ToString()`. Scientific notation (`1e2`), `+100`, and malformed commas (`1,2.5`) pass silently; `100.000` fails with a raw regex message; pasted `£32,768.64` fails binding; and non-numeric inputs fire both conversion and `[Required]` errors simultaneously.

7. **Clicking "Start now" keeps prior journey cookies, causing `OnPostJourneyValidator` to skip steps:**
   - `Index.cshtml.cs:9-12`, `JourneyFilter.cs:36-44`, `OnPostJourneyValidator.cs:7-20`.
   - Re-entering from `/` within the 10-minute idle timeout pre-fills the prior salary and, on submission, satisfies `TryValidateComplete` against stale `StatePension` / optional-stage cookies, jumping straight from `/salary` to `/check-answers`.

8. **Presentation `ViewEnginePath` strings leak into `IncomeTax.Application` validators:**
   - `JourneyFilter.cs:29,41-43`, `OnGetJourneyValidator.cs:7-18`, `OnPostJourneyValidator.cs:7-20`, `Index.cshtml.cs:7`.
   - Both validators accept and return raw Razor path strings rather than `JourneyStage` / `JourneyStage?`. `Index.cshtml.cs` is named `IndexModel` while other pages match `JourneyStage` names.

9. **Fractional working hours and days (`37.5` hours, `3.5` days) are rejected:**
   - `HowManyHoursWorked.cshtml:17-19` & `.cshtml.cs:12-15`; `HowManyDaysWorked.cshtml:17-19` & `.cshtml.cs:12-15`.
   - Both bind as `int?` with `inputmode="numeric"` (suppressing `.` on mobile keypads) and oversized `govuk-input--width-10`.
   - **Owner decision (2026-12-21):** Support fractional values on both `/hours` and `/days`.

### Security & Production Readiness

10. **Data Protection configuration in containerised runtime:**
    - `Program.cs:31`, `CookieService.cs:16-17`, `Dockerfile:31-38`, `compose.yaml:1-14`.
    - Bare `AddDataProtection()` lacks `SetApplicationName(...)` and writes plaintext XML keys to ephemeral `/home/app/.aspnet/DataProtection-Keys`.
    - **Owner decision (2026-12-21):** Skip external KMS/Redis key stores and public rate-limiting middleware; keep single-container reference patterns (`SetApplicationName`, optional local Docker volume if appropriate) and **keep `ModuleVersionId` in `CookieService.ProtectorPurpose`** so journey cookies invalidate on every fresh deployment.

11. **Missing request body and form limits (6x reflected-response amplification DoS):**
    - `Program.cs:15-48`, `Caddyfile:5-8`, `Salary.cshtml:16-17`, `HowManyDaysWorked.cshtml:18-19`, `HowManyHoursWorked.cshtml:18-19`.
    - Default Kestrel (~28.6 MiB) and `FormOptions` (4 MiB per value, 1,024 values) limits remain open despite legitimate forms being under 512 bytes. Failed binding echoes `ModelState.AttemptedValue` via `asp-for`, expanding `"` to `&#x22;` (6x).

12. **Missing Content-Security-Policy (CSP) and standard HTTP security headers:**
    - `Program.cs:69-82`, `Shared/_Layout.cshtml:5,19-23`, `Caddyfile:5-8`.
    - Missing `Content-Security-Policy` (with script nonces/hashes for the inline `<script>` blocks in `_Layout.cshtml`), `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`, explicit `X-Frame-Options: DENY` (`SuppressXFrameOptionsHeader = true` in antiforgery), and explicit `Cache-Control: no-store` on dynamic pages.

13. **Overly broad `ForwardedHeaders` trust boundary and missing `__Host-` cookie prefix:**
    - `compose.yaml:9-11`, `Program.cs:23-42,50-67`.
    - `compose.yaml` trusts all RFC 1918 space (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`) instead of a scoped ingress proxy subnet/IP. Non-Development cookies omit the `__Host-` prefix.

### GOV.UK Design System, Accessibility & Test Gaps

14. **Missing Service Navigation, GOV.UK Back links, and compliant `<title>` format:**
    - `Shared/_Head.cshtml:3`, `Shared/_Header.cshtml:1-29`, `Shared/_Layout.cshtml:7-16`, all page views.
    - `<title>` omits the service name (`Estimate your Income Tax for the current year`) and uses Title Case instead of `<h1 text> - <Service name> - GOV.UK`. No `govuk-service-navigation` header and no `BeforeContent` / `govuk-back-link` slot exist.

15. **`Index` Start button pattern and dead `href="#"` links on `CheckAnswers`:**
    - `Index.cshtml:9-46`, `Index.cshtml.cs:7-13`, `CheckAnswers.cshtml:81,92,103,114,125`.
    - `Index` uses `<form method="post"><button type="submit">` instead of a GOV.UK Start link (`<a role="button" class="govuk-button govuk-button--start">`). `CheckAnswers` renders five dead `href="#"` links (`Tax Code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`).
    - **Owner decision (2026-12-21):** Keep Lorem ipsum placeholder copy on `Index.cshtml`.

16. **Untested Web flows and brittle CSS selectors in Playwright:**
    - `JourneyFilter.cs:9-13,36-46`, `test/IncomeTax.Presentation.Web.Functional/tests/core-end-to-end.spec.ts:25-99`, `journey-guards.spec.ts:4-17`.
    - `JourneyFilter` carries `[ExcludeFromCodeCoverage]` despite non-trivial branching (`OnPageHandlerExecuted` CheckAnswers fast-forward is untested). Period switching, `OnGet()` pre-population, whole-pound `.00` stripping, `Month`/`EveryFourWeeks`/`Week`, and `StatePension = Yes` are untested. `journey-guards.spec.ts` omits `/check-answers`, `/` and `/salary`, and `core-end-to-end.spec.ts` locates elements via `.govuk-summary-list__row` CSS selectors contrary to `test/AGENTS.md`.

## Minor Findings

17. **Stringly-typed cookie state and double `SalarySplit.Split` parsing:** `CookieService.cs`, `SalarySplit.cs`, `JourneyStateRules.cs` (`HasValue` checks non-whitespace only; case-sensitivity mismatch with `[AllowedValues]`).
18. **`CookieService` subtle edge cases & test gap:** `Remove` calling `DeleteCookie` when emptying state does not strip earlier `Set-Cookie` headers written in the same request; `Get`/`LoadState` mutate headers without checking `!Response.HasStarted`; `Update` lacks `ArgumentNullException.ThrowIfNull(value)`; `CookieServiceTests` omits sibling cookie prefix preservation (`.IncomeTax.Journey.Other=`).
19. **HSTS, HTTPS redirection, and absolute cookie lifetime cap:** Default 30-day HSTS without `includeSubDomains`; no `UseHttpsRedirection()`; sliding-only 10-minute idle timeout with no absolute maximum lifetime.
20. **Container & proxy hardening:** Caddy runs as `root` bound to `0.0.0.0`, without `cap_drop: [ALL]`, `no-new-privileges`, `read_only`, memory/PID limits, `header -Server` / `AddServerHeader = false`, proxy timeouts, or pinned Alpine `icu` package versions.
21. **GOV.UK v6 template, typography, and docs tidy-ups:** `Salary.cshtml:8` uses `govuk-heading-l` vs `--xl` elsewhere; `CheckAnswers.cshtml` uses Title Case headings/keys and capitalised visually hidden action text; `_Head.cshtml:12` has relative `og:image`; `_Layout.cshtml:19` loads `govuk-frontend.min.js` twice and hardcodes two-thirds grid column; `_Header.cshtml:2` retains removed v5 `data-module="govuk-header"`; `src/IncomeTax.Presentation.Web.Node/README.md:17` omits `--ignore-scripts`.
