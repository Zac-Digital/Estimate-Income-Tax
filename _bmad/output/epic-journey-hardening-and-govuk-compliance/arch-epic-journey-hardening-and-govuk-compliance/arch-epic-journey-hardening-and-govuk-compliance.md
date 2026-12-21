---
title: "Epic Technical Design — Harden journey UX, reliability, and security"
template: arch-epic
label: "Epic Technical Design"
version: 1.1.0
status: final
created: "2026-12-21"
updated: "2026-12-21"
sources:
  - ../epic-journey-hardening-and-govuk-compliance.md
  - ../audit-findings.md
  - ../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - ../ux-epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance.md
  - ../ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - ../ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
---

# Epic Technical Design — Harden journey UX, reliability, and security

## Table of Contents

- [Context and inherited spine](#context-and-inherited-spine) — Upstream links, standalone architecture spine, OKR targets, and invariants
- [Codebase grounding](#codebase-grounding) — Live .NET 10, Razor Pages, test, CI, and container modules inspected
- [Story seam contracts](#story-seam-contracts) — Shared Domain/Application C# contracts, HTTP routes, test seam, and REQ map
- [Data schema and migrations](#data-schema-and-migrations) — Typed cookie payload schema, lifetime bounds, key storage, and rollout safety
- [Component and state flows](#component-and-state-flows) — Middleware pipeline, journey state transitions, and CookieService lifecycle
- [Invariants and decisions](#invariants-and-decisions) — Architectural Decision Records (`AD-1`–`AD-11`) verified against OKRs and invariants
- [Stack](#stack) — Verified pinned runtime, package, tooling, and container image versions
- [Spine impact and deferred](#spine-impact-and-deferred) — Standalone scope confirmation and details deferred to `bmad-build`
- [Open questions](#open-questions) — Confirmation that all epic questions are settled and future-epic hand-off
- [Assumptions](#assumptions) — Settled engineering defaults recorded during headless authoring

## Context and inherited spine

This technical design settles `OQ-2` from [the Epic PRD](../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#open-questions) plus `UX-OQ-1` and `UX-OQ-2` from [the Epic UX Design](../ux-epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance.md#open-questions). It defines the concrete C#, HTTP, security, and container contracts for [the epic brief](../epic-journey-hardening-and-govuk-compliance.md), grounded in [the codebase audit](../audit-findings.md) and aligned with [`EXPERIENCE.md`](../ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md) and [`DESIGN.md`](../ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md).

### Standalone architecture spine

No parent `arch-spine` exists for this standalone repository. The service operates under a single-deployment Clean Architecture spine:

- **Architectural paradigm:** Server-rendered .NET 10 Razor Pages monolith split into three unidirectional layers (`IncomeTax.Presentation.Web` → `IncomeTax.Application` → `IncomeTax.Domain`), with zero client-side state storage and full JavaScript-disabled parity.
- **Operational boundary:** Single containerised ASP.NET Core process behind a local Caddy v2 TLS-terminating reverse proxy (`compose.yaml`, `Caddyfile`), with no external database, distributed cache, or cloud KMS (binding owner decision, 2026-12-21).
- **Verification and telemetry hook:** Deterministic automated gates prove every OKR band without external telemetry backends — `dotnet test` (xUnit), `dotnet-stryker` (>= 80% mutation score), SonarCloud coverage, and the 8-project Playwright + `@axe-core/playwright` (`wcag22aa`) Docker Compose suite (`REQ-37`–`REQ-40`).

### Driving requirements, target OKRs, and invariants

This design covers all 40 PRD requirements (`REQ-01`–`REQ-40`), directly owning backend architecture, cookie integrity, security, and testability (`REQ-06`–`REQ-10`, `REQ-12`–`REQ-26`, `REQ-31`–`REQ-36`, `REQ-38`–`REQ-40`) and supporting the UX layer (`REQ-01`–`REQ-05`, `REQ-11`, `REQ-27`–`REQ-30`, `REQ-37`).

Preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#okrs) (**target band: `Excellent`**):

| ID | Measure | Baseline | Passable | Good | Excellent | How Measured |
| --- | --- | --- | --- | --- | --- | --- |
| OKR-1 | Validation & WCAG 2.2 AA compliance on valid and invalid form states | 0/4 forms render errors; 0 error-state Axe checks | 4/4 forms render GOV.UK errors & `Error:` titles with 0 Axe violations | All 4 forms support fractional hours/days & pass Axe across 8 browser projects | Full GOV.UK navigation, back links, `<title>`, and error pages pass 8-project Axe suite | Playwright + `@axe-core/playwright` (`wcag22aa`) in CI |
| OKR-2 | Journey reliability, clean boundaries & mutation coverage | `POST /check-answers` blanks data; `JourneyFilter` excluded from coverage; 0 Change/error-page tests | 0 broken form/status responses; business formatting/eviction in `IncomeTax.Application`; `JourneyFilter` unit-tested | Stryker score >= 80% on `IncomeTax.Application`; Playwright covers Change fast-forward, period switching, pre-population, and all 6 route guards | Typed journey state with zero stringly-typed re-parsing and zero CSS-class E2E selectors | `dotnet test`, `dotnet-stryker`, and Playwright full matrix |
| OKR-3 | HTTP, cookie, and container security posture | No CSP/security headers, 28.6 MiB body cap, full RFC 1918 proxy trust, root Caddy on `0.0.0.0` | Nonce-based CSP, core security headers, `Cache-Control: no-store`, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies | Strong HSTS, HTTPS redirection, absolute cookie lifetime cap, `SetApplicationName`, and container `cap_drop`/`no-new-privileges`/`127.0.0.1` bind | All hardening checks verified by automated Playwright header/limit assertions across 8 projects | Automated functional header/security tests & container stack run |

Binding invariants preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#invariants):

- **INV-1 — Layer isolation:** `IncomeTax.Application` shall own all business formatting, parsing, and journey rules without upward dependencies from `IncomeTax.Domain`.
- **INV-2 — Accessible GOV.UK output:** Every rendered HTML page, including validation errors and error status pages, shall pass `@axe-core/playwright` `wcag22aa` checks across all eight projects.
- **INV-3 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN `CookieService` shall delete the browser cookie and return empty state.
- **INV-4 — Per-deployment cookie invalidation:** `CookieService` shall retain `ModuleVersionId` in its Data Protection purpose string so journey cookies invalidate on every new build.
- **INV-5 — No plaintext financial caching:** Every dynamic Razor Page response shall send `Cache-Control: no-store` and reject disallowed HTTP methods before antiforgery validation.

## Codebase grounding

Live inspection of `src/`, `test/`, `.github/`, and container manifests confirmed the exact baseline this design modifies:

| Module / file | Inspected baseline | Gap resolved by this design |
| --- | --- | --- |
| `src/IncomeTax.Domain/` | `JourneyStage` enum (6 members), `SalaryPeriod` `const string` class, `CookieServiceOptions` (`IdleTimeout` + `CookieBuilder`); references `Microsoft.AspNetCore.App` only. | Lacks `SalaryPeriod` enum, `SalaryAnswer`, typed `JourneyState`, `TaxDefaults.DefaultTaxCode`, and `AbsoluteTimeout` (`AD-1`, `AD-6`). |
| `src/IncomeTax.Application/` | `CookieService` stores `Dictionary<string, string>` with `ModuleVersionId` purpose; `SalarySplit` re-parses formatted currency strings; `OnGetJourneyValidator` / `OnPostJourneyValidator` accept and return raw `string` paths; `JourneyStateRules` checks non-whitespace strings. | Stringly-typed state, double parsing, leaking Razor view paths, missing `Clear()`, `AbsoluteTimeout`, `!Response.HasStarted`, `ArgumentNullException`, and `DeleteCookie` header deduplication (`AD-1`–`AD-3`, `AD-6`). |
| `src/IncomeTax.Presentation.Web/Program.cs` | Registers `JourneyFilter`, bare `AddDataProtection()`, `.IncomeTax.Journey` cookie, `ForwardedHeaders`, default `UseHsts()`, `en-GB` localisation, `MapStaticAssets()`, and `MapRazorPages()`. | Lacks `SecurityHeadersMiddleware`, Kestrel/`FormOptions` 16 KB caps, `AddServerHeader = false`, `UseExceptionHandler`, `UseStatusCodePages`, `UseHttpsRedirection`, 365-day HSTS, `SetApplicationName`, `__Host-` prefix, and `/start` endpoint (`AD-5`, `AD-7`–`AD-10`). |
| `src/IncomeTax.Presentation.Web/Filters/JourneyFilter.cs` | Implements `IAuthorizationFilter` + `IPageFilter`; carries `[ExcludeFromCodeCoverage]`; passes raw `ViewEnginePath.TrimStart('/')` directly to `OnGetJourneyValidator`. | Crashes with `ArgumentOutOfRangeException` on non-journey pages (`/Error`), lacks explicit `IOrderedFilter` priority ahead of antiforgery, and has zero unit tests (`AD-4`). |
| `src/IncomeTax.Presentation.Web/Pages/` | `Salary.cshtml.cs` formats currency, evicts stale stages, and uses `[RegularExpression]` on `decimal?`; `HowManyDaysWorked`/`Hours` bind `int?`; `CheckAnswers.cshtml` wraps a dead `<form method="post">` and hardcodes `TaxCode = "1257L"`; `_Layout.cshtml` loads `govuk-frontend.min.js` twice without CSP nonces; no `Error.cshtml` exists. | Violates `INV-1`, breaks fractional inputs, emits duplicate/missing errors, loses answers on `POST /check-answers`, and lacks GOV.UK error pages (`AD-2`, `AD-5`, `AD-7`, `AD-9`). |
| `src/IncomeTax.Presentation.Web.Node/` | `application.scss` (`@use "govuk" as *;`) and `esbuild.config.js` emit compiled CSS/JS/assets to `wwwroot/`; verified zero `data:` URIs in compiled `application.css`. | Permits strict `img-src 'self'` CSP without `data:` (`AD-7`). |
| `test/` & `.github/` | `IncomeTax.Application.Unit` uses `DefaultHttpContext`, `EphemeralDataProtectionProvider`, and hand-written `FakeTimeProvider` (zero mocking libs). `playwright.config.ts` hashes checkout paths to isolate `COMPOSE_PROJECT_NAME` and `INGRESS_PORT`. `sonarqube.yml` excludes `Pages/**` (not `Filters/**`). `stryker-mutator-config.json` has no `mutate` exclusions. | Needs `IncomeTax.Presentation.Web.Unit` for `JourneyFilter` and `SecurityHeadersMiddleware`, Stryker `Pages/**` exclusion matching SonarQube, and hashed `INGRESS_SUBNET` in Playwright (`AD-4`, `AD-10`). |
| `Dockerfile`, `compose.yaml`, `Caddyfile` | Multi-stage Alpine build installs unpinned `icu-libs icu-data-full` (`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`, `USER app`). `compose.yaml` trusts all RFC 1918 CIDRs and runs root Caddy on `0.0.0.0:${INGRESS_PORT}:443`. | Needs narrow `/28` bridge subnet, non-root Caddy on `127.0.0.1` + container port `8443`, `cap_drop: [ALL]`, `no-new-privileges`, `read_only` + `tmpfs`, timeouts, stripped `Server` header, and pinned Alpine packages (`AD-8`, `AD-10`, `AD-11`). |

## Story seam contracts

No `contract.yaml` companion is emitted because this service is a server-rendered Razor Pages application with no external JSON API, webhook, or event bus. All cross-story and cross-layer boundaries are strongly typed in-process C# contracts and HTTP/HTML conventions.

### 1. Domain layer contracts (`IncomeTax.Domain`)

`IncomeTax.Domain` retains its sole `Microsoft.AspNetCore.App` framework reference (for `CookieBuilder`) and zero project references (`INV-1`).

```csharp
namespace IncomeTax.Domain.Journey;

public enum JourneyStage
{
    Index,
    Salary,
    StatePension,
    HowManyDaysWorked,
    HowManyHoursWorked,
    CheckAnswers
}

public enum SalaryPeriod
{
    Year,
    Month,
    EveryFourWeeks,
    Week,
    Day,
    Hour
}

public sealed record SalaryAnswer(decimal Amount, SalaryPeriod Period);

public sealed record JourneyState(
    SalaryAnswer? Salary = null,
    decimal? DaysWorked = null,
    decimal? HoursWorked = null,
    bool? OverStatePensionAge = null)
{
    public bool IsEmpty =>
        Salary is null &&
        DaysWorked is null &&
        HoursWorked is null &&
        OverStatePensionAge is null;
}

public static class TaxDefaults
{
    public const string DefaultTaxCode = "1257L";
}
```

```csharp
namespace IncomeTax.Domain.Cookies;

public sealed class CookieServiceOptions
{
    public TimeSpan IdleTimeout { get; set; }
    public TimeSpan AbsoluteTimeout { get; set; }
    public CookieBuilder Cookie { get; } = new();
}
```

### 2. Application layer contracts (`IncomeTax.Application`)

`SalarySplit.cs` is deleted on cutover — zero stringly-typed re-parsing remains (`OKR-2`). Every business rule lives in `IncomeTax.Application`:

| Type | Public contract | Responsibility |
| --- | --- | --- |
| `CookieService` (`IncomeTax.Application.Cookies`) | `JourneyState GetState()`<br>`void SaveState(JourneyState state)`<br>`void Clear()` | Encrypts/decrypts `JourneyCookiePayload`, enforces 10-min idle + 60-min absolute timeout, slides idle timeout once per request, deletes fail-closed, deduplicates `Set-Cookie`, checks `!Response.HasStarted`, and throws `ArgumentNullException` on null `state` (`AD-6`). |
| `JourneyInputParser` (`IncomeTax.Application.Journey`) | `static bool TryParseSalaryAmount(string? raw, out decimal amount, out string? errorMessage)`<br>`static bool TryParseSalaryPeriod(string? raw, out SalaryPeriod period, out string? errorMessage)`<br>`static bool TryParseDaysWorked(string? raw, out decimal days, out string? errorMessage)`<br>`static bool TryParseHoursWorked(string? raw, out decimal hours, out string? errorMessage)`<br>`static bool TryParseStatePension(string? raw, out bool overStatePensionAge, out string? errorMessage)` | Pure deterministic parsing in strict precedence `(1) Missing → (2) Malformed → (3) > 2 d.p. → (4) Out of range`, emitting the exact British-English copy from [`EXPERIENCE.md`](../ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#exact-validation-error-messages-req-04-req-07) (`AD-2`). |
| `JourneyDisplayFormatter` (`IncomeTax.Application.Journey`) | `static string FormatSalary(SalaryAnswer salary)`<br>`static string FormatSalaryInput(decimal amount)`<br>`static string FormatDecimalMeasure(decimal value)`<br>`static string FormatStatePension(bool overStatePensionAge)`<br>`static CheckAnswersSummary BuildCheckAnswersSummary(JourneyState state)` | Formats `en-GB` currency (`£50,000 a year`, `£18.50 an hour`), trims trailing decimal zeros (`37.5`, `40`, `3.5`), formats input pre-population strings, and populates `CheckAnswersSummary` with `TaxDefaults.DefaultTaxCode` and `"Not provided"` (`AD-2`). |
| `JourneyWorkflow` (`IncomeTax.Application.Journey`) | `JourneyStage SaveSalary(SalaryAnswer salary)`<br>`JourneyStage SaveDaysWorked(decimal days)`<br>`JourneyStage SaveHoursWorked(decimal hours)`<br>`JourneyStage SaveStatePension(bool overStatePensionAge)` | Applies typed updates to `CookieService`, evicts stale `DaysWorked` / `HoursWorked` when `Period` changes, and returns the next linear `JourneyStage` (`AD-3`). |
| `JourneyBackLinkResolver` (`IncomeTax.Application.Journey`) | `static JourneyStage? Resolve(JourneyStage currentStage, JourneyState state, bool returnToCheckAnswers)` | Computes deterministic server-side `Back` target without JavaScript, honouring `returnToCheckAnswers` only when `JourneyStateRules.TryValidateComplete(state, out _)` succeeds (`AD-5`). |
| `OnGetJourneyValidator` (`IncomeTax.Application.Journey`) | `bool IsValid(JourneyStage currentStage, out JourneyStage? redirectStage)` | Validates stage prerequisites against typed `JourneyState` and returns typed `JourneyStage?` redirect target (`AD-3`). |
| `OnPostJourneyValidator` (`IncomeTax.Application.Journey`) | `bool ShouldNavigateToCheckAnswers(JourneyStage currentStage)` | Determines whether a valid `POST` fast-forwards directly to `JourneyStage.CheckAnswers` (`AD-3`). |

#### Exact `JourneyInputParser` syntax and bounds contract

All regexes use compile-time `[GeneratedRegex(..., RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]` (eliminating ReDoS risk):

| Method | Trimmed regex | Accepted range | Precedence & edge rules |
| --- | --- | --- | --- |
| `TryParseSalaryAmount` | `^(?:(?<neg>-)?£?\|£(?<neg>-)?)(?:\d{1,3}(?:,\d{3})+\|\d+)(?:\.(?<frac>\d+))?$` | `0.01m` to `9_999_999.99m` (<= 2 d.p.) | Rejects `1e2`, `+100`, `1,2.5`, `££10`, `.5`, `100.`; strips optional `£` and valid thousand commas; decimal overflow routes to rule (4) (`<= 0` message if `neg` matched, else `> 9,999,999.99` message). |
| `TryParseSalaryPeriod` | Explicit `switch` over `nameof(SalaryPeriod.Year)`..`nameof(SalaryPeriod.Hour)` | Six `SalaryPeriod` members | Rejects blank, numeric strings (`"0"`), mixed-case variants, and unknown values (`REQ-04`). |
| `TryParseDaysWorked` | `^-?[0-9]+(?:\.(?<frac>[0-9]+))?$` | `1m` to `7m` (<= 2 d.p.) | Rejects commas (`3,5`), `1e1`, `+3`, `> 2 d.p.`; `< 1` or `> 7` routes to rule (4). |
| `TryParseHoursWorked` | `^-?[0-9]+(?:\.(?<frac>[0-9]+))?$` | `1m` to `168m` (<= 2 d.p.) | Rejects commas (`37,5`), `4e1`, `+40`, `> 2 d.p.`; `< 1` or `> 168` routes to rule (4). |
| `TryParseStatePension` | `"true"` / `"false"` (`StringComparison.OrdinalIgnoreCase`) | `true` / `false` | Rejects blank or any non-boolean token. |

#### `CheckAnswersSummary` DTO (`IncomeTax.Application.Journey`)

```csharp
public sealed record CheckAnswersSummary(
    string GrossIncome,
    string? DaysWorkedPerWeek,
    string? HoursWorkedPerWeek,
    string OverStatePensionAge,
    string TaxCode,
    string ScottishIncomeTax,
    string PensionContributions,
    string StudentLoan,
    string PostgraduateLoan);
```

### 3. Presentation & HTTP route contracts (`IncomeTax.Presentation.Web`)

| Route | Handler / endpoint | Methods | Journey guard | `Back` target | Notes |
| --- | --- | --- | --- | --- | --- |
| `/` | `Pages/Index.cshtml` | `GET`, `HEAD` | Always valid | None | `Start now` `<a href="/start">` anchor; retains *Lorem ipsum* copy (`REQ-15`). |
| `/start` | Minimal endpoint (`MapMethods`) | `GET`, `HEAD` | Bypassed (non-Razor) | N/A | Calls `CookieService.Clear()`, emits `Cache-Control: no-store`, redirects `302` to `/salary` (`AD-5`). |
| `/salary` | `Pages/Salary.cshtml` | `GET`, `HEAD`, `POST` | Always valid | `/` or `/check-answers` (cookie-backed Change mode) | Binds raw `string? Amount`, `string? Period`; delegates to `JourneyInputParser` + `JourneyWorkflow`. Clean URL with zero query parameters. |
| `/days` | `Pages/HowManyDaysWorked.cshtml` | `GET`, `HEAD`, `POST` | Requires `Period == Day` | `/salary` or `/check-answers` (cookie-backed Change mode) | Binds raw `string? DaysWorked`; delegates to `JourneyInputParser` + `JourneyWorkflow`. Clean URL with zero query parameters. |
| `/hours` | `Pages/HowManyHoursWorked.cshtml` | `GET`, `HEAD`, `POST` | Requires `Period == Hour` | `/salary` or `/check-answers` (cookie-backed Change mode) | Binds raw `string? HoursWorked`; delegates to `JourneyInputParser` + `JourneyWorkflow`. Clean URL with zero query parameters. |
| `/state-pension` | `Pages/StatePension.cshtml` | `GET`, `HEAD`, `POST` | Requires valid pre-pension state | `/days`, `/hours`, `/salary`, or `/check-answers` (cookie-backed Change mode) | Binds raw `string? Pensioner`; delegates to `JourneyInputParser` + `JourneyWorkflow`. Clean URL with zero query parameters. |
| `/check-answers` | `Pages/CheckAnswers.cshtml` | `GET`, `HEAD` (`POST` removed) | Requires complete state | `/state-pension` | Renders `CheckAnswersSummary`; Change links target `/check-answers/change/{stage}` which records return stage in the encrypted cookie and `302` redirects to the clean target URL; zero `<form>` and zero `href="#"` (`REQ-13`, `REQ-14`). |
| `/check-answers/change/{stage}` | Minimal endpoint (`MapGet`) | `GET` | Validated by `JourneyBackLinkResolver.BeginChange` | N/A | Validates complete journey and stage eligibility, records `ReturnToCheckAnswersStage` in the encrypted cookie, emits `Cache-Control: no-store`, and `302` redirects to the clean target route (`/salary`, `/days`, `/hours`, `/state-pension`); returns `404` for unknown stages (`AD-5`). |
| `/error/{statusCode:int?}` | `Pages/Error.cshtml` | Re-executed (`GET`/`HEAD`) | Bypassed (`TryResolveStage == false`) | None | `[IgnoreAntiforgeryToken]`; renders GOV.UK `400`, `404`, `405`, or `500` copy (`EXPERIENCE.md`), defaulting unknown codes to `500` (`AD-9`). |

*(Note: `JourneyFilter.OnAuthorization` enforces per-page allowed methods before antiforgery: `GET, HEAD` on `Index`, `CheckAnswers`, and direct non-journey pages; `GET, HEAD, POST` on the four question pages. Disallowed verbs return `405 Method Not Allowed` with the matching `Allow` header, blocking raw `POST /check-answers` from rendering blank `200` HTML.)*

### 4. Presentation unit-test seam (`IncomeTax.Presentation.Web.Unit`)

- Add `test/IncomeTax.Presentation.Web.Unit/IncomeTax.Presentation.Web.Unit.csproj` to `IncomeTax.slnx`, referencing `src/IncomeTax.Presentation.Web/IncomeTax.Presentation.Web.csproj` and the centrally managed xUnit packages in `Directory.Packages.props`.
- Remove `[ExcludeFromCodeCoverage]` from `JourneyFilter`.
- `IncomeTax.Presentation.Web.Unit` tests `JourneyFilter` (method guards, `Order`, `Allow` header, re-execution bypass, non-journey page bypass, `OnPageHandlerExecuting` redirects, `OnPageHandlerExecuted` Change fast-forward) and `SecurityHeadersMiddleware` (nonce randomness, CSP policy in Development vs Production, security headers, dynamic `Cache-Control: no-store`, static asset cache preservation) using `DefaultHttpContext`, `EphemeralDataProtectionProvider`, and `FakeTimeProvider` (zero mocking libraries, matching `test/AGENTS.md`).
- Update `.github/stryker-mutator-config.json` to add `"mutate": ["!**/src/IncomeTax.Presentation.Web/Pages/**"]`, aligning Stryker directly with `.github/workflows/sonarqube.yml`'s `Pages/**` coverage exclusion so solution-level mutation testing covers `Domain`, `Application`, `JourneyFilter`, and `SecurityHeadersMiddleware` cleanly (`REQ-38`, `OKR-2`).

### 5. Requirement-to-architecture coverage matrix

| PRD Requirement(s) | Owning decision(s) | Verification surface |
| --- | --- | --- |
| `REQ-01`–`REQ-05`, `REQ-11`, `REQ-27`–`REQ-30` | `AD-2`, `AD-5`, `AD-7`, `AD-9` (+ `EXPERIENCE.md` / `DESIGN.md`) | Playwright 8-project + Axe (`REQ-37`) |
| `REQ-06`–`REQ-10`, `REQ-12` | `AD-1`, `AD-2` | `IncomeTax.Application.Unit` + Stryker + Playwright |
| `REQ-13`, `REQ-14` | `AD-5` (`[ADOPTED]`) | Playwright `CheckAnswers` & `405` check |
| `REQ-15`, `REQ-16` | `AD-5`, `AD-6` | `IncomeTax.Application.Unit` + Playwright `UJ-2` |
| `REQ-17`, `REQ-18`, `REQ-19` | `AD-4`, `AD-9` | `IncomeTax.Presentation.Web.Unit` + Playwright `UJ-3` |
| `REQ-20`, `REQ-21`, `REQ-22` | `AD-1`, `AD-2`, `AD-3` | `IncomeTax.Application.Unit` + Stryker (`REQ-38`) |
| `REQ-23`–`REQ-26` | `AD-6` | `IncomeTax.Application.Unit` + Stryker (`REQ-38`) |
| `REQ-31` | `AD-7` | `IncomeTax.Presentation.Web.Unit` + Playwright (`REQ-40`) |
| `REQ-32` | `AD-8` | Playwright 16 KB & 256-byte limit checks (`REQ-40`) |
| `REQ-33` | `AD-6`, `AD-10` | `IncomeTax.Application.Unit` + Docker/Playwright (`REQ-40`) |
| `REQ-34` | `AD-9` | `IncomeTax.Presentation.Web.Unit` + Playwright (`REQ-40`) |
| `REQ-35` | `AD-6`, `AD-10` | `IncomeTax.Application.Unit` + container startup |
| `REQ-36` | `AD-8`, `AD-11` | Hardened `compose.yaml` + Playwright (`REQ-40`) |
| `REQ-37`–`REQ-40` | `AD-4`, `AD-5`, `AD-9`, `AD-10`, `AD-11` | `dotnet test`, `dotnet-stryker`, 8-project Playwright |

## Data schema and migrations

The service stores no relational database tables; all user journey persistence resides in one encrypted, authenticated browser cookie protected by ASP.NET Core Data Protection.

### Encrypted cookie payload schema (`JourneyCookiePayload`)

```json
{
  "IdleExpiresAtUtc": "2026-12-21T12:10:00+00:00",
  "AbsoluteExpiresAtUtc": "2026-12-21T13:00:00+00:00",
  "State": {
    "Salary": {
      "Amount": 18.50,
      "Period": 5
    },
    "DaysWorked": null,
    "HoursWorked": 37.5,
    "OverStatePensionAge": false
  }
}
```

| Field | Type | Constraints | Semantics |
| --- | --- | --- | --- |
| `IdleExpiresAtUtc` | `DateTimeOffset` | `> MinValue`; `<= AbsoluteExpiresAtUtc` | Sliding expiry reset to `Min(now + 10m, AbsoluteExpiresAtUtc)` once per request on read or write. |
| `AbsoluteExpiresAtUtc` | `DateTimeOffset` | `> MinValue`; immutable after session creation | Hard session cap (`createdAt + 60m`); cleared only on `Clear()` or fail-closed expiry (`REQ-35`). |
| `State` | `JourneyState` | Non-null; `Salary.Period` must satisfy `Enum.IsDefined` | Typed answers across all stages; serialised with `System.Text.Json` and protected with `IDataProtector`. |

### Cookie attributes by environment

| Attribute | Development | Non-Development (Docker Compose / Production) |
| --- | --- | --- |
| Journey cookie name | `.IncomeTax.Journey` | `__Host-IncomeTax.Journey` (`REQ-33`) |
| Antiforgery cookie name | `.IncomeTax.Antiforgery` | `__Host-IncomeTax.Antiforgery` (`REQ-33`) |
| `HttpOnly` | `true` | `true` |
| `SecurePolicy` | `SameAsRequest` | `Always` |
| `Path` | `/` | `/` |
| `Domain` | `null` (host-only) | `null` (required by `__Host-` prefix) |
| `SameSite` | `Lax` (journey), `Strict` (antiforgery) | `Lax` (journey), `Strict` (antiforgery) |
| `IsEssential` | `true` | `true` |

### Schema migration and rollback safety

- **Zero-migration cutover (`INV-4`):** Replacing the legacy `Dictionary<string, string>` payload with typed `JourneyCookiePayload` requires no data migration. Because `CookieService.ProtectorPurpose` retains `ModuleVersionId`, every new build produces a distinct cryptographic purpose string (`INV-4`), causing pre-upgrade cookies to fail `Unprotect` cleanly and trigger fail-closed deletion + empty `JourneyState` (`INV-3`).
- **Rollback safety:** Rolling back to an earlier image build changes `ModuleVersionId` again; clients with newer cookies fail closed and restart cleanly from `/` with zero unhandled exceptions.
- **Data Protection key storage:** `Program.cs` calls `builder.Services.AddDataProtection().SetApplicationName("IncomeTax")`. In `compose.yaml`, `/home/app/.aspnet/DataProtection-Keys` mounts as a RAM-backed `tmpfs` (`size=4m,noexec,nosuid,nodev,uid=1654,gid=1654`) so keys never touch host disk, `read_only: true` succeeds, and `global-teardown.ts` leaves zero orphaned Docker volumes. If an operator configures `DataProtection:KeysPath`, `Program.cs` calls `PersistKeysToFileSystem(new DirectoryInfo(keysPath))` for optional single-host restart survival without external Redis or KMS (`AD-10`).

## Component and state flows

### 1. HTTP middleware and error re-execution pipeline

```mermaid
sequenceDiagram
    actor Client
    participant Caddy as Caddy (non-root :8443)
    participant FH as ForwardedHeaders
    participant SH as SecurityHeadersMiddleware
    participant EH as ExceptionHandler / HSTS / HTTPS
    participant SC as StatusCodePages (ReExecute)
    participant JF as JourneyFilter (Order=MinValue)
    participant App as Razor Page / /start

    Client->>Caddy: HTTPS request (<= 16 KB)
    alt Body > 16 KB
        Caddy-->>Client: 413 Payload Too Large (Server stripped)
    else Within 16 KB
        Caddy->>FH: HTTP :8080 + X-Forwarded-For/Proto
        FH->>SH: Trusted /28 subnet applied
        SH->>EH: Generate 128-bit nonce + register OnStarting headers
        EH->>SC: Production: ExceptionHandler + 365d HSTS + HTTPS redirect
        SC->>JF: Route matched
        alt Disallowed HTTP method (e.g. DELETE /salary, POST /check-answers)
            JF-->>SC: 405 + Allow header (before antiforgery)
            SC->>App: Re-execute GET /error/405 (preserve 405 + Allow)
            App-->>Client: 405 GOV.UK error HTML + CSP + no-store
        else Invalid form > 256 B value (InvalidDataException)
            App-->>EH: InvalidDataException caught
            EH->>App: Re-execute GET /error/400 (status 400)
            App-->>Client: 400 GOV.UK error HTML + CSP + no-store
        else Allowed request
            JF->>App: OnGetJourneyValidator / Handler / OnPostJourneyValidator
            App-->>Client: 200 HTML or 302 Redirect + CSP + security headers + no-store
        end
    end
```

### 2. Journey state transitions, Change mode, and Back-link flow

```mermaid
stateDiagram-v2
    [*] --> Index: GET /
    Index --> StartReset: Click Start now (GET /start)
    StartReset --> Salary: Clear() + 302 /salary

    Salary --> Salary: Invalid POST (200 + Error summary, keeps ?from)
    Salary --> Days: Valid POST (Period=Day, evicts HoursWorked)
    Salary --> Hours: Valid POST (Period=Hour, evicts DaysWorked)
    Salary --> StatePension: Valid POST (Core period, evicts Days+Hours)
    Salary --> CheckAnswers: Valid POST + complete state (fast-forward)

    Days --> Days: Invalid POST (200 + Error summary)
    Days --> StatePension: Valid POST (StatePension unset)
    Days --> CheckAnswers: Valid POST (StatePension already set)

    Hours --> Hours: Invalid POST (200 + Error summary)
    Hours --> StatePension: Valid POST (StatePension unset)
    Hours --> CheckAnswers: Valid POST (StatePension already set)

    StatePension --> StatePension: Invalid POST (200 + Error summary)
    StatePension --> CheckAnswers: Valid POST

    CheckAnswers --> Salary: Change (/check-answers/change/salary -> 302 /salary, Back=/check-answers)
    CheckAnswers --> Days: Change (/check-answers/change/days -> 302 /days, Back=/check-answers)
    CheckAnswers --> Hours: Change (/check-answers/change/hours -> 302 /hours, Back=/check-answers)
    CheckAnswers --> StatePension: Change (/check-answers/change/state-pension -> 302 /state-pension, Back=/check-answers)
    CheckAnswers --> StatePension: Back link (linear Back chain)
```

### 3. `CookieService` fail-closed read, write, and clear lifecycle

```mermaid
flowchart TD
    Req["Scoped request calls GetState / SaveState / Clear"] --> ClearCheck{"Clear() called?"}
    ClearCheck -->|Yes| ClearMem["Reset _state = empty, _absoluteExpiresAtUtc = null"]
    ClearMem --> GuardDel{"!Response.HasStarted?"}
    GuardDel -->|Yes| DedupDel["Strip own Set-Cookie headers (keep siblings) + Delete cookie"]
    GuardDel -->|No| SkipDel["Skip header mutation (no throw)"]

    ClearCheck -->|No| Cached{"_state already loaded?"}
    Cached -->|No| ReadRaw["Read request cookie"]
    ReadRaw -->|Missing| Empty["Initialise empty JourneyState"]
    ReadRaw -->|Present| Unprotect["Unprotect + JSON deserialise + enum/timestamp check"]
    Unprotect -->|"Crypto/JSON error or Idle/Absolute expired"| FailClosed["DeleteCookie (deduped) + empty JourneyState (INV-3)"]
    Unprotect -->|Valid| Cache["Cache _state + _absoluteExpiresAtUtc"]

    Cached -->|Yes| Op{"GetState or SaveState?"}
    Empty --> Op
    FailClosed --> Op
    Cache --> Op

    Op -->|GetState| Slide{"!_cookieWritten && !_state.IsEmpty?"}
    Slide -->|Yes| Write["WriteCookie (guard !HasStarted, dedup own Set-Cookie, Min(now+10m, abs))"]
    Slide -->|No| Ret["Return _state"]
    Write --> Ret

    Op -->|SaveState| NullCheck["ArgumentNullException.ThrowIfNull(state)"]
    NullCheck --> EmptySave{"state.IsEmpty?"}
    EmptySave -->|Yes| ClearMem
    EmptySave -->|No| Write
```

## Invariants and decisions

### AD-1 — Typed JourneyState and Domain primitives

- **Binds:** `IncomeTax.Domain`, `IncomeTax.Application`, and all `IncomeTax.Presentation.Web` PageModels.
- **Prevents:** Stringly-typed cookie dictionaries, repeated `SalarySplit` re-parsing, case-sensitivity mismatches on period names, and hardcoded tax constants in Razor Pages.
- **Rule:** `IncomeTax.Domain` shall define `SalaryPeriod` as an enum, `SalaryAnswer(decimal Amount, SalaryPeriod Period)`, `JourneyState`, and `TaxDefaults.DefaultTaxCode = "1257L"`. `IncomeTax.Application` shall delete `SalarySplit` and persist `JourneyState` directly without formatting strings into cookies.
- **Why:** Eliminates string-parsing bugs and satisfies `INV-1`, `REQ-20`, `REQ-22`, and `OKR-2` Excellent.

### AD-2 — Application-owned input parsing, validation, and canonical display formatting

- **Binds:** Question PageModels (`Salary`, `HowManyDaysWorked`, `HowManyHoursWorked`, `StatePension`), `CheckAnswers`, and `IncomeTax.Application.Journey`.
- **Prevents:** `FloatingPointTypeModelBinder` accepting `1e2`/`+100`/`1,2.5`, duplicate `ModelState` errors, rejected `£` prefixes, rejected fractional hours/days, and formatting logic inside Razor Pages.
- **Rule:** Question PageModels bind raw form inputs as `string?` and delegate parsing to `JourneyInputParser`. `JourneyInputParser` emits at most one error per field in strict order: Missing, Malformed, more than 2 decimal places, Out of range. `JourneyDisplayFormatter` owns all `en-GB` currency, decimal trimming (`0.##`), and `CheckAnswersSummary` formatting.
- **Why:** Guarantees deterministic GOV.UK messages (`EXPERIENCE.md`), preserves raw user input on error, and moves parsing under xUnit and Stryker (`INV-1`, `REQ-04`, `REQ-06`–`REQ-10`, `REQ-12`, `REQ-20`).

### AD-3 — Stage-typed journey validators and Application-owned state transitions

- **Binds:** `OnGetJourneyValidator`, `OnPostJourneyValidator`, `JourneyStateRules`, `JourneyWorkflow`, and `JourneyFilter`.
- **Prevents:** Presentation `ViewEnginePath` strings leaking into `IncomeTax.Application` and stale optional-stage eviction logic living in `Salary.cshtml.cs`.
- **Rule:** `OnGetJourneyValidator.IsValid` and `OnPostJourneyValidator.ShouldNavigateToCheckAnswers` accept and return `JourneyStage` or `JourneyStage?` values. `JourneyWorkflow` owns salary period switching, stale `DaysWorked` or `HoursWorked` eviction, and next-stage selection.
- **Why:** Enforces Clean Architecture direction (`INV-1`) and places every transition branch under mutation testing (`REQ-20`, `REQ-21`, `OKR-2`).

### AD-4 — Non-journey filter bypass and dedicated Presentation Web unit-test project

- **Binds:** `JourneyFilter`, `IncomeTax.slnx`, `test/IncomeTax.Presentation.Web.Unit`, and `.github/stryker-mutator-config.json`.
- **Prevents:** `JourneyFilter` throwing `ArgumentOutOfRangeException` on `/Error`, antiforgery running before `405` rejection, and untested filter or middleware branches.
- **Rule:** `JourneyFilter` implements `IOrderedFilter` with `Order = int.MinValue` and enforces per-page allowed HTTP methods before antiforgery. `JourneyFilter` allows `GET, HEAD` on `Index`, `CheckAnswers`, and direct non-journey pages, and `GET, HEAD, POST` on question pages. `JourneyFilter` bypasses method checks during status-code or exception re-execution, and bypasses journey validators when `TryResolveStage` returns `false`. `JourneyFilter` drops `[ExcludeFromCodeCoverage]`. `test/IncomeTax.Presentation.Web.Unit` unit-tests `JourneyFilter` and `SecurityHeadersMiddleware`, while `.github/stryker-mutator-config.json` excludes `!**/src/IncomeTax.Presentation.Web/Pages/**`.
- **Why:** Closes Audit #3 and #16, matches SonarQube's `Pages/**` exclusion, and satisfies `INV-5`, `REQ-18`, `REQ-19`, `REQ-38`, and `OKR-2`.

### AD-5 — Dedicated GET /start reset endpoint, CheckAnswers cleanup, and server-side Change-mode Back links `[ADOPTED]`

- **Binds:** `Program.cs`, `Index.cshtml`, `CheckAnswers.cshtml`, all question PageModels, and `JourneyBackLinkResolver` (settles `UX-OQ-1` and `UX-OQ-2`).
- **Prevents:** Stale cookies skipping steps on `Start now`, broken `POST /check-answers`, dead `href="#"` links, JavaScript back buttons, Back-link loops, and open redirects.
- **Rule:** `Program.cs` maps `GET` and `HEAD /start` to call `CookieService.Clear()`, emit `Cache-Control: no-store`, and redirect `302` to `/salary`. `Index.cshtml` links `Start now` to `/start`. `CheckAnswers.cshtml` omits `<form method="post">` and renders the five optional rows with `govuk-summary-list__row--no-actions` and zero links. `CheckAnswers` Change links target `GET /check-answers/change/{stage}` (`salary`, `days`, `hours`, `state-pension`), which validates journey completeness and stage eligibility, records `ReturnToCheckAnswersStage` in the encrypted journey cookie, emits `Cache-Control: no-store`, and `302` redirects to the clean target route with no query parameters. `JourneyBackLinkResolver.Resolve` returns `JourneyStage.CheckAnswers` only when `ReturnToCheckAnswersStage` matches the current stage and `JourneyStateRules.TryValidateComplete` holds; invalid `POST` re-renders preserve the cookie flag, while successful updates or navigating away clear it.
- **Why:** Satisfies owner decisions (`REQ-13`–`REQ-16`), eliminates JS dependency (`INV-2`), prevents `/check-answers` Back loops, and blocks open redirects (`REQ-29`).

### AD-6 — Fail-closed CookieService with absolute lifetime cap and per-deployment invalidation `[ADOPTED]`

- **Binds:** `CookieService`, `CookieServiceOptions`, and `Program.cs`.
- **Prevents:** Indefinite sliding renewal, cookie reuse across builds, started-response exceptions, duplicate `Set-Cookie` headers, sibling cookie clobbering, and null-update crashes.
- **Rule:** `CookieService` retains `ModuleVersionId` in `ProtectorPurpose` and enforces `IdleTimeout` (10 minutes) and `AbsoluteTimeout` (60 minutes) inside `JourneyCookiePayload`. `CookieService` deletes the cookie and returns empty `JourneyState` on any crypto, JSON, enum, or expiry failure. `CookieService` strips only its own `{_cookieName}=` `Set-Cookie` headers in both `WriteCookie` and `DeleteCookie`. `CookieService` guards response header mutations with `!context.Response.HasStarted` and throws `ArgumentNullException` on null `SaveState`. `Program.cs` applies `__Host-` cookie prefixes outside Development.
- **Why:** Enforces binding owner decision `INV-4`, fail-closed integrity `INV-3`, and `REQ-23`–`REQ-26`, `REQ-33`, `REQ-35`.

### AD-7 — Nonce-based CSP, HTTP security headers, and dynamic no-store caching

- **Binds:** `SecurityHeadersMiddleware`, `Program.cs`, and `Pages/Shared/_Layout.cshtml`.
- **Prevents:** Inline script injection, clickjacking, MIME sniffing, financial URL referrer leakage, duplicate `X-Frame-Options`, and caching of plaintext financial answers.
- **Rule:** `SecurityHeadersMiddleware` runs before exception and status-code handlers and stamps headers inside `Response.OnStarting` so `Response.Clear()` preserves them. `SecurityHeadersMiddleware` generates a 128-bit cryptographic nonce per request for `_Layout.cshtml`'s two inline `<script>` blocks (removing the duplicate `govuk-frontend.min.js` tag). `SecurityHeadersMiddleware` emits strict `Content-Security-Policy` (`default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; script-src 'self' 'nonce-<nonce>'; style-src 'self'; img-src 'self'; font-src 'self'; manifest-src 'self'`, plus `; upgrade-insecure-requests` outside Development). `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and restrictive `Permissions-Policy`. `Program.cs` sets `AntiforgeryOptions.SuppressXFrameOptionsHeader = true`. Global `ResponseCacheAttribute` (`NoStore = true, Location = ResponseCacheLocation.None`), `/start`, and `OnStarting` enforce `Cache-Control: no-store` on all dynamic HTML and `>= 400` responses while preserving `MapStaticAssets()` caching.
- **Why:** Satisfies `INV-5`, `REQ-30`, `REQ-31`, and `OKR-3` with zero `unsafe-inline` directives.

### AD-8 — Defence-in-depth 16 KB payload and 256-byte form value limits

- **Binds:** `Program.cs` (Kestrel and `FormOptions`) and `Caddyfile`.
- **Prevents:** 6x reflected-response amplification DoS via oversized form inputs echoed into `ModelState.AttemptedValue`, and server version banner disclosure.
- **Rule:** Kestrel sets `AddServerHeader = false`, `MaxRequestBodySize = 16_384`, `MaxRequestHeadersTotalSize = 16_384`, `MaxRequestLineSize = 4_096`, `KeepAliveTimeout = 60s`, and `RequestHeadersTimeout = 15s`. `FormOptions` sets `ValueCountLimit = 16`, `KeyLengthLimit = 64`, `ValueLengthLimit = 256`, and `MultipartBodyLengthLimit = 16_384`. `Program.cs` translates form-parsing `InvalidDataException` into HTTP `400`. `Caddyfile` enforces `request_body { max_size 16KB }` and `max_header_size 16KB`.
- **Why:** Enforces matching 16 KB caps at both reverse proxy and application layers (`REQ-32`, `REQ-36`, `ASM-6`, `OKR-3`).

### AD-9 — Deterministic middleware pipeline, GOV.UK error pages, HSTS, and HTTPS redirection

- **Binds:** `Program.cs`, `Pages/Error.cshtml`, and `Pages/Error.cshtml.cs`.
- **Prevents:** Empty 0-byte `400`/`404`/`405`/`500` responses, broken non-`GET` re-execution, silent `UseHttpsRedirection()` no-ops inside Docker, and poisoned `localhost` HSTS caches.
- **Rule:** `Program.cs` registers middleware in order: `UseForwardedHeaders`, `SecurityHeadersMiddleware`, non-Development (`UseExceptionHandler`, `UseHsts`, `UseHttpsRedirection`), `UseStatusCodePages`, `UseRequestLocalization`, `UseRouting`, `MapStaticAssets`, `MapMethods("/start", ...)`, `MapRazorPages`. Error re-execution to `/error/{statusCode}` normalises non-`GET`/`HEAD` verbs to `GET` inside `try/finally` while preserving status codes and `Allow` headers. `Pages/Error.cshtml.cs` applies `[IgnoreAntiforgeryToken]`. `AddHttpsRedirection` sets `HttpsPort = 443` and `Status308PermanentRedirect`. `AddHsts` sets `MaxAge = 365 days`, `IncludeSubDomains = true`, and `Preload = false`. `AddHsts` clears `ExcludedHosts` only when `Hsts:IncludeLoopback` is `true` (enabled in `playwright.config.ts`, `false` by default).
- **Why:** Delivers accessible GOV.UK error pages for every status and verb (`INV-2`, `REQ-17`–`REQ-19`) and verifiable 365-day HSTS + HTTPS redirection (`REQ-34`, `REQ-40`, `ASM-7`).

### AD-10 — Scoped Docker ingress subnet and single-container Data Protection posture `[ADOPTED]`

- **Binds:** `compose.yaml`, `Program.cs`, `appsettings.json`, and `test/IncomeTax.Presentation.Web.Functional/playwright.config.ts`.
- **Prevents:** Spoofed `X-Forwarded-*` headers from RFC 1918 networks, parallel Playwright subnet collisions, and plaintext key XML files persisting on host disks.
- **Rule:** `compose.yaml` attaches both services to a bridge network using `${INGRESS_SUBNET:-172.30.100.0/28}` and passes that CIDR to `ForwardedHeaders__KnownNetworks__0` with `ForwardLimit = 1`. `Program.cs` clears default `KnownProxies` and `KnownIPNetworks` before loading configuration. `playwright.config.ts` derives a unique `/28` CIDR in `172.30.0.0/16` from `CHECKOUT_HASH` and exports `INGRESS_SUBNET`. `Program.cs` calls `AddDataProtection().SetApplicationName("IncomeTax")` and calls `PersistKeysToFileSystem` only when `DataProtection:KeysPath` is set. `compose.yaml` mounts `/home/app/.aspnet/DataProtection-Keys` on RAM-backed `tmpfs` (`uid=1654,gid=1654`) with zero external Redis or KMS dependencies.
- **Why:** Hardens proxy trust to 14 container IPs without breaking parallel worktrees and honours the single-container owner decision (`REQ-33`, `REQ-35`, `INV-4`, `OKR-3`).

### AD-11 — Non-root hardened container and Caddy reverse proxy stack

- **Binds:** `compose.yaml`, `Caddyfile`, and `Dockerfile`.
- **Prevents:** Root container execution, host-wide `0.0.0.0` exposure, privilege escalation, unbounded container resources, `Server` banner disclosure, slowloris connections, and unpinned Alpine ICU drift.
- **Rule:** `compose.yaml` runs `ingress` as non-root `user: "65532:65532"` on container port `8443` with `auto_https disable_redirects` in `Caddyfile`. `compose.yaml` binds host traffic to `127.0.0.1:${INGRESS_PORT:-8443}:8443`. Both services apply `read_only: true`, `cap_drop: [ALL]`, `security_opt: ["no-new-privileges:true"]`, bounded `tmpfs` mounts, and explicit memory/PID caps (`estimate-income-tax`: `256m`/`128`; `ingress`: `128m`/`64`). `Caddyfile` strips `Server` (`header -Server`, `header_down -Server`) and sets proxy timeouts (`read_header 5s`, `read_body 10s`, `write 15s`, `idle 60s`, `dial_timeout 5s`, `response_header_timeout 10s`). `Dockerfile` keeps `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false` and pins `icu-libs` and `icu-data-full` against the digest-pinned `aspnet:10.0-alpine` image.
- **Why:** Eliminates `root` and `NET_BIND_SERVICE` completely while preserving `en-GB` globalisation (`REQ-36`, `REQ-40`, `OKR-3`).

### OKR and invariant verification matrix

| Decision | `OKR-1` (WCAG / validation) | `OKR-2` (Reliability / >=80% Stryker) | `OKR-3` (Security posture) | Invariants cleared |
| --- | --- | --- | --- | --- |
| `AD-1`, `AD-2`, `AD-3` | Enables 4/4 error rendering + fractional inputs | Moves 100% logic to `Application` (zero string re-parsing) | Rejects malformed numeric inputs | `INV-1`, `INV-2` |
| `AD-4` | Error pages pass Axe cleanly | Unit-tests `JourneyFilter`; aligns Stryker/SonarQube | `405` before antiforgery | `INV-2`, `INV-5` |
| `AD-5` | Compliant Start anchor + JS-free Back links | Fixes `POST /check-answers` + stale Start reset | No open-redirect URLs; `no-store` on `/start` | `INV-1`, `INV-2`, `INV-5` |
| `AD-6` | Predictable expiry recovery | Covers all `CookieService` edge cases | `__Host-`, 60-min cap, fail-closed, `ModuleVersionId` | `INV-3`, `INV-4` |
| `AD-7`, `AD-8` | Single script init + valid nonce JS | Unit-tested `SecurityHeadersMiddleware` | Nonce CSP, headers, `no-store`, 16 KB/256 B caps | `INV-2`, `INV-5` |
| `AD-9`, `AD-10`, `AD-11` | Branded `400`/`404`/`405`/`500` pass Axe | Parallel worktree Playwright stays isolated | 365-day HSTS, HTTPS redirect, `/28` trust, non-root stack | `INV-2`, `INV-4`, `INV-5` |

Zero decisions contradict any `OKR-1`–`OKR-3` bound or `INV-1`–`INV-5` invariant.

## Stack

All versions below are verified directly from live repository manifests (`Directory.Build.props`, `Directory.Packages.props`, `package.json`, `.config/dotnet-tools.json`, `Dockerfile`, and `compose.yaml`); this epic adds zero new NuGet or npm packages.

| Name | Version | Source |
| --- | --- | --- |
| .NET SDK / ASP.NET Core | `net10.0` (`10.0-alpine` digest-pinned) | `Directory.Build.props`, `Dockerfile` |
| Node.js (asset build & Playwright) | `>= 24.0.0` (Docker `node:26-alpine` digest-pinned) | `src/IncomeTax.Presentation.Web.Node/package.json`, `Dockerfile` |
| `govuk-frontend` | `6.6.0` | `src/IncomeTax.Presentation.Web.Node/package.json` |
| `esbuild` / `esbuild-sass-plugin` / `sass` | `0.28.2` / `3.7.0` / `1.109.0` | `src/IncomeTax.Presentation.Web.Node/package.json` |
| `xunit` / `xunit.runner.visualstudio` | `2.9.3` / `4.0.2` | `Directory.Packages.props` |
| `Microsoft.NET.Test.Sdk` / `coverlet.collector` | `18.13.0` / `10.1.1` | `Directory.Packages.props` |
| `dotnet-stryker` / `dotnet-coverage` / `dotnet-sonarscanner` | `5.2.0` / `18.12.0` / `12.2.0` | `.config/dotnet-tools.json` |
| `@playwright/test` / `@axe-core/playwright` | `1.66.0` / `4.14.1` | `test/IncomeTax.Presentation.Web.Functional/package.json` |
| Caddy reverse proxy | `caddy:2-alpine` (digest-pinned) | `compose.yaml` |

## Spine impact and deferred

### Parent spine impact

**None.** This is a standalone epic with no parent `arch-spine` document. If future epics introduce shared multi-epic contracts (such as a tax calculation API or external persistence), promote `AD-1`–`AD-11` into a repository `arch-spine`.

### Explicitly deferred to `bmad-build`

None of the items below allow two stories to diverge incompatibly:

- Exact Razor TagHelper or partial view structure for rendering `govuk-error-summary` and inline errors (`EXPERIENCE.md` locks the output HTML contract).
- Internal helper class splitting inside `IncomeTax.Application.Journey` (public method contracts in `## Story seam contracts` remain fixed).
- Exact Alpine `icu-libs` and `icu-data-full` version numbers inspected inside the digest-pinned `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` image during Slice `S3` build (`AD-11`).
- Exact xUnit test class file naming and Playwright helper decomposition across slices `S1`–`S3`.
- Updating `src/IncomeTax.Presentation.Web.Node/README.md` to document `npm ci --ignore-scripts` (Audit #21).

### Deferred past this epic (out of scope)

- Implementing the Income Tax calculation engine, results page, and re-enabling `POST /check-answers`.
- Implementing the five optional question journeys (`Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`).
- External multi-replica Data Protection key stores (Redis, cloud KMS) and public rate-limiting middleware (`AddRateLimiter`).
- Replacing *Lorem ipsum* placeholder paragraphs on `Index.cshtml`.

## Open questions

All architectural questions for this epic (`OQ-2`, `UX-OQ-1`, and `UX-OQ-2`) are settled in `AD-1`–`AD-11`. Zero technical questions block `S1`, `S2`, or `S3`.

| ID | Question | Owner | Revisit condition |
| --- | --- | --- | --- |
| `OQ-3` | Re-enable `POST /check-answers` to a tax calculation results page and extend `JourneyState` for the five optional tax questions | Product Owner / Future Epic | Next epic inception (`Tax Calculation & Optional Questions`) |

## Assumptions

Standing engineering defaults settled during headless authoring (override before implementation if desired):

- **ARCH-ASM-1 (`Referrer-Policy` value — `AD-7`):** Emit `Referrer-Policy: no-referrer` rather than `strict-origin-when-cross-origin` so outbound links to `gov.uk` never leak financial journey paths (`Back` links are server-computed and do not use `Referer`).
- **ARCH-ASM-2 (`Hsts:IncludeLoopback` toggle — `AD-9`):** Keep ASP.NET Core's default `ExcludedHosts` (`localhost`, `127.0.0.1`, `[::1]`) by default so manual `docker compose up` browsing on `https://localhost:8443` never poisons a developer's host browser for native HTTP `dotnet run`; enable `Hsts__IncludeLoopback=true` in `playwright.config.ts` so isolated ephemeral Playwright browser profiles verify the 365-day HSTS header across all 8 projects (`REQ-34`, `REQ-40`).
- **ARCH-ASM-3 (`CheckAnswers` and `Index` allowed HTTP methods — `AD-4`):** Restrict `Index` and `CheckAnswers` to `GET, HEAD` (returning `405` with `Allow: GET, HEAD` on raw `POST`) while allowing `GET, HEAD, POST` on the four question pages, preventing raw `POST /check-answers` from rendering blank `200` HTML now that `<form method="post">` is removed (`REQ-13`, `REQ-19`).
- **ARCH-ASM-4 (Alpine `icu` version pinning granularity — `AD-11`):** Pin `icu-libs` and `icu-data-full` using Alpine's `~<major>.<minor>` series (verified inside the digest-pinned `aspnet:10.0-alpine` image during Slice `S3`) or exact version pin refreshed alongside base image digest updates so Alpine security patch rebuilds remain deterministic (`REQ-36`).
- **ARCH-ASM-5 (`CookieService` Data Protection key storage — `AD-10`):** Mount `/home/app/.aspnet/DataProtection-Keys` on RAM-backed `tmpfs` in `compose.yaml` (with an optional `DataProtection:KeysPath` hook for single-host local volume opt-in) rather than a default named Docker volume, avoiding plaintext XML key writes on host disks and preventing orphaned volumes during Playwright `global-teardown.ts`.
