---
title: "Epic PRD — Harden journey UX, reliability, and security"
template: prd-epic
label: "Epic PRD"
version: 1.2.0
status: final
created: "2026-12-21"
updated: "2026-12-21"
sources:
  - ../epic-journey-hardening-and-govuk-compliance.md
  - ../audit-findings.md
---

# Epic PRD — Harden journey UX, reliability, and security

## Table of Contents

- [Context](#context) — Problem statement, target OKRs, scope boundaries, and shared nouns
- [Invariants](#invariants) — Five binding architectural, accessibility, cookie, and caching rules
- [Journeys and flows](#journeys-and-flows) — End-to-end happy, validation-error, Change, reset, and error-page journeys
- [Rules, edge cases and failure modes](#rules-edge-cases-and-failure-modes) — Input bounds, formatting, eviction, cookie integrity, and security limits
- [Requirements](#requirements) — Atomic EARS requirements (`REQ-01` to `REQ-40`) and OKR verification gates
- [Instrumentation](#instrumentation) — Automated Playwright, Axe, xUnit, and Stryker evidence per OKR
- [Seams](#seams) — Boundaries with reverse proxy, GOV.UK Frontend v6.6, and future calculation epics
- [Product specifics](#product-specifics) — GOV.UK service conventions, British English, and browser matrix
- [Chunky story slice map](#chunky-story-slice-map) — Three ordered vertical slices and 100% REQ coverage matrix
- [Open questions](#open-questions) — Downstream UX and architecture questions deferred to Sally and Winston
- [Assumptions](#assumptions) — Settled product defaults recorded during headless authoring

## Context

`Estimate-Income-Tax` is a personal upskilling and high-bar reference implementation of a UK government income tax estimation service built on .NET 10 Razor Pages and GOV.UK Frontend 6.6. A three-lens codebase audit (`../audit-findings.md`, 2026-12-21) identified 21 critical, important, and minor defects across `IncomeTax.Domain`, `IncomeTax.Application`, and `IncomeTax.Presentation.Web` — including silent form validation failures, rejected fractional hours and days, a broken `POST /check-answers` form, empty error status responses, leaking presentation logic, and unhardened HTTP and container defaults.

This standalone epic (`../epic-journey-hardening-and-govuk-compliance.md`) resolves all 21 audit findings so the core estimation journey (`Start` → `Salary` → optional `Days` or `Hours` → `State Pension` → `Check your answers`) meets GOV.UK Design System, WCAG 2.2 AA, Clean Architecture, mutation-testing, and production security standards.

### Target OKRs

Preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#okrs):

| ID | Measure | Baseline | Passable | Good | Excellent | How Measured |
| --- | --- | --- | --- | --- | --- | --- |
| OKR-1 | Validation & WCAG 2.2 AA compliance on valid and invalid form states | 0/4 forms render errors; 0 error-state Axe checks | 4/4 forms render GOV.UK errors & `Error:` titles with 0 Axe violations | All 4 forms support fractional hours/days & pass Axe across 8 browser projects | Full GOV.UK navigation, back links, `<title>`, and error pages pass 8-project Axe suite | Playwright + `@axe-core/playwright` (`wcag22aa`) in CI |
| OKR-2 | Journey reliability, clean boundaries & mutation coverage | `POST /check-answers` blanks data; `JourneyFilter` excluded from coverage; 0 Change/error-page tests | 0 broken form/status responses; business formatting/eviction in `IncomeTax.Application`; `JourneyFilter` unit-tested | Stryker score >= 80% on `IncomeTax.Application`; Playwright covers Change fast-forward, period switching, pre-population, and all 6 route guards | Typed journey state with zero stringly-typed re-parsing and zero CSS-class E2E selectors | `dotnet test`, `dotnet-stryker`, and Playwright full matrix |
| OKR-3 | HTTP, cookie, and container security posture | No CSP/security headers, 28.6 MiB body cap, full RFC 1918 proxy trust, root Caddy on `0.0.0.0` | Nonce-based CSP, core security headers, `Cache-Control: no-store`, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies | Strong HSTS, HTTPS redirection, absolute cookie lifetime cap, `SetApplicationName`, and container `cap_drop`/`no-new-privileges`/`127.0.0.1` bind | All hardening checks verified by automated Playwright header/limit assertions across 8 projects | Automated functional header/security tests & container stack run |

**Target band for this epic:** `Excellent` across `OKR-1`, `OKR-2`, and `OKR-3`.

### Scope boundaries (non-goals)

- Implementing the Income Tax calculation engine or tax breakdown results page (separate feature epic).
- Implementing the five optional question journeys (`Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`).
- Replacing the *Lorem ipsum* placeholder copy on `Index.cshtml` (settled owner decision, 2026-12-21).
- Adding external multi-replica Data Protection key stores (Redis, cloud KMS/Key Vault) or public rate-limiting middleware (`AddRateLimiter`).
- Removing `ModuleVersionId` from `CookieService.ProtectorPurpose` (per-deployment invalidation is intentional).

### Shared nouns

| Noun | Meaning |
| --- | --- |
| **Web Service** | `IncomeTax.Presentation.Web` Razor Pages host serving GOV.UK HTML and HTTP headers. |
| **Application Layer** | `IncomeTax.Application` project owning journey rules, parsing, formatting, eviction, and cookie protection. |
| **Domain Layer** | `IncomeTax.Domain` project defining `JourneyStage` and `SalaryPeriod` primitives with zero upward dependencies. |
| **Journey Filter** | Global Razor Pages filter enforcing allowed HTTP methods, route guards, and Change fast-forward. |
| **Cookie Service** | Data-Protection-backed service persisting encrypted `JourneyState` in browser cookies. |
| **Container Stack** | `Dockerfile`, `compose.yaml`, and `Caddyfile` running the web service behind a local reverse proxy. |
| **Journey State** | Typed representation of a user's answers across `Salary`, optional `HowManyDaysWorked` or `HowManyHoursWorked`, and `StatePension`. |

## Invariants

Preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#invariants):

- **INV-1 — Layer isolation:** `IncomeTax.Application` shall own all business formatting, parsing, and journey rules without upward dependencies from `IncomeTax.Domain`.
- **INV-2 — Accessible GOV.UK output:** Every rendered HTML page, including validation errors and error status pages, shall pass `@axe-core/playwright` `wcag22aa` checks across all eight projects.
- **INV-3 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN `CookieService` shall delete the browser cookie and return empty state.
- **INV-4 — Per-deployment cookie invalidation:** `CookieService` shall retain `ModuleVersionId` in its Data Protection purpose string so journey cookies invalidate on every new build.
- **INV-5 — No plaintext financial caching:** Every dynamic Razor Page response shall send `Cache-Control: no-store` and reject disallowed HTTP methods before antiforgery validation.

## Journeys and flows

```mermaid
flowchart TD
    Start["/ (Start page)"] -->|Start now clears cookies| Salary["/salary"]
    Salary -->|Invalid input| SalaryErr["/salary (Error summary + inline errors)"]
    SalaryErr -->|Valid submit| Salary
    Salary -->|Day| Days["/days (1–7, 2dp)"]
    Salary -->|Hour| Hours["/hours (1–168, 2dp)"]
    Salary -->|Year / Month / 4 weeks / Week| Pension["/state-pension"]
    Days -->|Valid submit| Pension
    Hours -->|Valid submit| Pension
    Pension -->|Valid submit| Check["/check-answers (No form POST)"]
    Check -->|Change link| Edit["Target question (pre-populated)"]
    Edit -->|Unchanged branch| Check
    Edit -->|New Day/Hour branch| SubQ["/days or /hours"] --> Check
    Any["Any bad URL / method / fault"] --> Err["GOV.UK 400 / 404 / 405 / 500 page"]
```

### UJ-1 — Complete an hourly fractional-hours estimate with validation recovery

- **Protagonist:** Priya, a part-time nurse paid `£18.50` an hour for `37.5` hours a week.
- **Start:** Lands on `/` (`Estimate your Income Tax for the current year`), sees the GOV.UK service navigation bar, placeholder intro copy, and GOV.UK `Start now` anchor button (`REQ-15`, `REQ-27`).
- **Beat 1 (Validation error recovery):** On `/salary`, Priya submits empty fields. The page re-renders with `Error: ` prefixed to `<title>`, a focused GOV.UK error summary linking directly to `#amount` and `#period`, and British-English inline error messages bound via `aria-describedby` (`REQ-01`, `REQ-02`, `REQ-03`, `REQ-04`, `REQ-05`, `REQ-07`).
- **Beat 2 (Flexible salary entry):** Priya pastes `£18.50`, selects `An hour`, and continues. The service strips `£`, validates the range, stores typed state, evicts any stale days answer, and routes to `/hours` (`REQ-06`, `REQ-20`, `REQ-22`).
- **Beat 3 (Fractional hours):** On `/hours`, Priya sees a GOV.UK back link to `/salary` and a decimal-keypad input, enters `37.50`, and submits (`REQ-09`, `REQ-11`, `REQ-29`).
- **Beat 4 (State Pension & Check answers):** Priya answers `No` on `/state-pension` and reaches `/check-answers`. She sees `£18.50 an hour`, `37.5` hours worked a week (trailing zero trimmed), `No` for State Pension, and the five optional summary rows without dead `href="#"` links or a broken submit form (`REQ-12`, `REQ-13`, `REQ-14`, `REQ-30`).

### UJ-2 — Change pay period from Check your answers and restart cleanly

- **Protagonist:** Gareth, a contractor who entered `£450` a day for `3.5` days a week and wants to check a `£55,000` annual figure, then start a fresh estimate for his partner.
- **Start:** On `/check-answers`, Gareth activates `Change` beside `Gross income` (`REQ-21`).
- **Beat 1 (Pre-population & Back link):** `/salary` opens pre-populated with `450` and `A day` on a clean URL, with a linear GOV.UK back link returning to `/` (`REQ-22`, `REQ-29`).
- **Beat 2 (Period switch & fast-forward):** Gareth enters `55,000` and selects `A year`. The Application Layer evicts stale `3.5` days, sees `StatePension` is already answered, and fast-forwards directly back to `/check-answers` displaying `£55,000 a year` with no days row (`REQ-06`, `REQ-12`, `REQ-20`, `REQ-21`, `REQ-39`).
- **Beat 3 (Fresh restart):** Gareth navigates to `/` and clicks `Start now`. Existing journey cookies clear immediately so `/salary` loads blank and submitting advances normally through `/state-pension` rather than skipping to `/check-answers` (`REQ-15`, `REQ-16`).

### UJ-3 — Encounter missing routes, disallowed methods, tampered cookies, or oversized payloads

- **Protagonist:** Automated browser test or user hitting an unexpected URL, tampered cookie, or invalid HTTP request.
- **Start:** Requests `/non-existent`, sends `DELETE /salary`, submits a 20 KB payload, or sends a corrupted journey cookie.
- **Beat 1 (Non-journey error pages):** `/non-existent` renders a branded GOV.UK 404 page with service navigation and compliant `<title>`, bypassing `JourneyFilter` redirection (`REQ-17`, `REQ-18`, `REQ-27`, `REQ-28`).
- **Beat 2 (Method and payload rejection):** `DELETE /salary` returns `405 Method Not Allowed` with `Allow: GET, HEAD, POST` before antiforgery; a 20 KB POST is rejected by the 16 KB body cap (`REQ-19`, `REQ-32`, `INV-5`).
- **Beat 3 (Fail-closed cookie recovery):** A tampered or expired (>10 min idle or >60 min absolute) cookie is deleted fail-closed, returning empty state and redirecting protected stages to `/` (`REQ-23`, `REQ-35`, `INV-3`).
- **Beat 4 (Security headers):** Every response carries nonce-based CSP, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`, `X-Frame-Options: DENY`, and `Cache-Control: no-store` (`REQ-31`, `REQ-33`, `REQ-34`, `REQ-40`, `INV-5`).

## Rules, edge cases and failure modes

| Case | Product behaviour | Realised by |
| --- | --- | --- |
| Empty or invalid form submit on any question page | Re-render HTTP 200 with GOV.UK error summary, inline errors, `aria-describedby`, `Error: ` title prefix, and plain British-English copy; never emit duplicate messages for one field | `REQ-01`–`REQ-05`, `REQ-07` |
| Salary input with `£` or thousand commas (`£32,768.64`, `50,000`) | Strip leading `£` and valid thousand-separator commas before numeric parsing; accept `0.01` to `9999999.99` with up to 2dp | `REQ-06` |
| Salary input with `1e2`, `+100`, `1,2.5`, or `100.000` | Reject as invalid with one plain British-English validation error; never bind scientific or signed notation | `REQ-07`, `REQ-08` |
| Fractional hours (`/hours`) | Accept `1` to `168` with up to 2dp; reject `< 1`, `> 168`, or `> 2dp` (see `ASM-1`) | `REQ-09`, `REQ-11` |
| Fractional days (`/days`) | Accept `1` to `7` with up to 2dp; reject `< 1`, `> 7`, or `> 2dp` (see `ASM-2`) | `REQ-10`, `REQ-11` |
| Canonical display formatting | Strip `.00` on whole-pound salaries (`£50,000 a year`) and trim insignificant trailing fractional zeros on hours/days (`37.5`, `40`, `3.5`; see `ASM-3`) | `REQ-12`, `REQ-20` |
| Period switch on `/salary` | Switching to `Day` evicts `HowManyHoursWorked`; switching to `Hour` evicts `HowManyDaysWorked`; switching to any other period evicts both | `REQ-20` |
| `POST /check-answers` | Form removed; `CheckAnswers` has no active `<form method="post">` or submit button until calculation results exist (owner decision) | `REQ-13` |
| Optional rows on `CheckAnswers` | Retain the 5 optional rows (`Tax code: 1257L`, others `Not provided`) using `govuk-summary-list__row--no-actions` with zero `href="#"` links (see `ASM-4`) | `REQ-14` |
| Re-clicking `Start now` within 10 minutes | Clears existing journey cookies before loading `/salary`, preventing stale answers from triggering Change fast-forward | `REQ-15`, `REQ-16` |
| Tampered, malformed, or expired cookie | Delete cookie and return empty state; skip header mutation if response has already started; remove earlier journey `Set-Cookie` headers when emptying state without disturbing sibling cookies (e.g. `.IncomeTax.Journey.Other=`) | `REQ-23`–`REQ-26` |
| Absolute session timeout | Expire journey cookies after 10 minutes idle OR 60 minutes absolute from creation, whichever occurs first (see `ASM-5`) | `REQ-35` |
| Oversized POST payload (>16 KB or >256-byte value) | Reject at Kestrel/Caddy/FormOptions before model binding reflects `AttemptedValue` (see `ASM-6`) | `REQ-32` |
| Unhandled exception or `400`/`404`/`405` status | Render branded GOV.UK error page without `JourneyFilter` throwing `ArgumentOutOfRangeException` | `REQ-17`, `REQ-18`, `REQ-19` |
| Non-Development proxy, TLS, and cookies | Trust only scoped ingress proxy subnet, enforce `__Host-` cookie prefix, redirect HTTP to HTTPS, and send 365-day HSTS with `includeSubDomains` (see `ASM-7`) | `REQ-33`, `REQ-34` |
| Container & reverse proxy hardening | Non-root Caddy on `127.0.0.1`, `cap_drop: [ALL]`, `no-new-privileges`, `read_only`, memory/PID limits, proxy timeouts, stripped `Server` header, pinned Alpine `icu` packages | `REQ-36` |

## Requirements

### Validation, input parsing, and fractional support

- **REQ-01 — GOV.UK error summary:** IF a user submits invalid form data, THEN the Web Service shall render a GOV.UK error summary linking each error to its field.
- **REQ-02 — Inline field errors:** IF a form field fails validation, THEN the Web Service shall render an inline GOV.UK error message bound via `aria-describedby`.
- **REQ-03 — Error page title prefix:** IF a page renders validation errors, THEN the Web Service shall prefix the HTML document title with `"Error: "`.
- **REQ-04 — British-English validation copy:** The Web Service shall display plain British-English validation messages for every empty, malformed, or out-of-range form input.
- **REQ-05 — Radio error anchor targets:** The Web Service shall assign the first radio input in each group the field identifier matching its error summary link.
- **REQ-06 — Salary parsing and bounds:** The Application Layer shall accept gross salary values from £0.01 to £9,999,999.99 with optional pound signs, thousand commas, and two decimal places.
- **REQ-07 — Single error per invalid field:** IF a user submits non-numeric or malformed input, THEN the Web Service shall display one validation message per invalid field.
- **REQ-08 — Reject scientific and signed notation:** IF a numeric input contains exponent notation, leading plus signs, or misplaced commas, THEN the Application Layer shall reject the value.
- **REQ-09 — Fractional weekly hours:** The Application Layer shall accept weekly working hours from 1 to 168 with at most two decimal places.
- **REQ-10 — Fractional weekly days:** The Application Layer shall accept weekly working days from 1 to 7 with at most two decimal places.
- **REQ-11 — Decimal input controls:** The Web Service shall render hours and days fields with decimal input mode and fixed-width GOV.UK input classes.
- **REQ-12 — Canonical decimal formatting:** The Application Layer shall format stored hours, days, and whole-pound salaries without insignificant trailing decimal zeros.

### Journey controls, Check Answers, and error pages

- **REQ-13 — Remove Check Answers form:** The Web Service shall render Check your answers without an HTML form element or active submit button.
- **REQ-14 — Optional rows without dead links:** The Web Service shall render the five optional summary rows without action links or placeholder hash href attributes.
- **REQ-15 — GOV.UK Start now link:** The Web Service shall render the Start now control on the start page as a GOV.UK anchor link while retaining existing placeholder copy.
- **REQ-16 — Session reset on Start now:** WHEN a user activates Start now from the start page, the Web Service shall clear existing journey cookies before loading the salary page.
- **REQ-17 — GOV.UK error status pages:** IF an unhandled exception or 400, 404, or 405 status occurs, THEN the Web Service shall render a GOV.UK error page.
- **REQ-18 — Error page filter bypass:** WHILE serving an error status page, the Journey Filter shall bypass journey sequence redirection.
- **REQ-19 — Disallowed HTTP method rejection:** IF a request uses an HTTP method other than GET, HEAD, or POST, THEN the Web Service shall return 405 Method Not Allowed.

### Clean Architecture and cookie integrity

- **REQ-20 — Application-owned business rules:** The Application Layer shall own salary formatting, stale hours or days eviction, default tax code resolution, and forward stage routing.
- **REQ-21 — Stage-typed journey validators:** The Application Layer shall validate journey navigation using typed `JourneyStage` identifiers rather than Presentation view paths.
- **REQ-22 — Typed journey state model:** The Application Layer shall persist and expose typed `JourneyState` values without re-parsing formatted display strings.
- **REQ-23 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN the Cookie Service shall delete the browser cookie and return empty state.
- **REQ-24 — Safe response cookie mutation:** IF the HTTP response has already started, THEN the Cookie Service shall skip response header mutations.
- **REQ-25 — Same-request cookie cleanup:** WHEN the Cookie Service empties journey state, the Cookie Service shall remove earlier journey `Set-Cookie` headers without altering sibling cookies.
- **REQ-26 — Reject null cookie updates:** IF a caller passes a null value to update journey state, THEN the Cookie Service shall throw an `ArgumentNullException`.

### GOV.UK Design System v6 compliance

- **REQ-27 — GOV.UK service navigation:** The Web Service shall render the GOV.UK service navigation header displaying the service name on every page.
- **REQ-28 — Compliant HTML page titles:** The Web Service shall format every HTML page title as `"<Heading> - Estimate your Income Tax for the current year - GOV.UK"`.
- **REQ-29 — Linear server-computed back links:** The Web Service shall render a GOV.UK back link on every question and Check your answers page returning to the prior linear step.
- **REQ-30 — GOV.UK v6 markup consistency:** The Web Service shall enforce GOV.UK v6 heading scales, sentence-case labels, single script initialisation, and absolute Open Graph image URLs.

### HTTP, cookie, Data Protection, and container security

- **REQ-31 — Nonce-based CSP and security headers:** The Web Service shall send nonce-based `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, `X-Frame-Options`, and `Cache-Control: no-store` headers.
- **REQ-32 — Request body and form limits:** IF a request exceeds 16 KB or 16 form fields of 256 bytes, THEN the Web Service shall reject the payload.
- **REQ-33 — Scoped proxy trust and host cookies:** WHILE running outside Development, the Web Service shall trust only the scoped ingress proxy subnet and enforce `__Host-` journey cookies.
- **REQ-34 — HTTPS redirection and HSTS:** WHILE running outside Development, the Web Service shall redirect HTTP requests to HTTPS and send 365-day HSTS headers with `includeSubDomains`.
- **REQ-35 — Cookie lifetime and Data Protection:** The Cookie Service shall enforce a 10-minute idle timeout, a 60-minute absolute lifetime, a stable application name, and per-deployment `ModuleVersionId` invalidation.
- **REQ-36 — Hardened container and proxy stack:** The Container Stack shall run Caddy non-root on `127.0.0.1` with dropped Linux capabilities, `no-new-privileges`, stripped server headers, and pinned Alpine packages.

### Verification and instrumentation requirements

- **REQ-37 (OKR-1) — Accessibility verification gate:** The Functional Test Suite shall verify zero `wcag22aa` Axe violations on valid, invalid, and error-status pages across all eight browser projects.
- **REQ-38 (OKR-2) — Unit and mutation coverage gate:** The Automated Test Suite shall achieve at least 80 percent Stryker mutation score on `IncomeTax.Application` and unit-test `JourneyFilter`.
- **REQ-39 (OKR-2) — Journey regression suite:** The Functional Test Suite shall verify Change fast-forward, period switching, pre-population, route guards, and accessible locators across all journeys.
- **REQ-40 (OKR-3) — Security posture verification:** The Functional Test Suite shall assert security headers, `no-store` caching, payload limit rejection, and 405 method rejection across all eight browser projects.

## Instrumentation

Because this service is a personal reference project without production telemetry backends, every OKR band is proven deterministically in CI and local Docker test runs:

| OKR | Evidence artefact | Verification command / source | Audience | Linked REQ |
| --- | --- | --- | --- | --- |
| `OKR-1` | Playwright HTML report + `@axe-core/playwright` (`wcag22aa`) assertions across 8 projects (Desktop + Mobile, JS on + JS off) for valid, invalid, and error-status pages | `test/IncomeTax.Presentation.Web.Functional` in Docker Compose stack | Owner & CI | `REQ-37` |
| `OKR-2` | xUnit pass/coverage report (including `JourneyFilter` & `CookieService` edge cases), Stryker mutation report (>=80% on `IncomeTax.Application`), and Playwright journey matrix with zero CSS-class locators | `dotnet test`, `dotnet stryker`, Playwright functional suite | Owner & CI | `REQ-38`, `REQ-39` |
| `OKR-3` | Playwright HTTP header, cookie attribute (`__Host-`, `HttpOnly`, `Secure`, `SameSite`), 16 KB limit, and 405 assertions plus hardened `compose.yaml` stack startup | Playwright functional suite + `docker compose up` smoke check | Owner & CI | `REQ-40` |

## Seams

| External side | What this epic needs or offers | Owner | Unavailable / mismatch behaviour |
| --- | --- | --- | --- |
| **Caddy Reverse Proxy & Docker Compose** | Terminates TLS on `127.0.0.1`, enforces 16 KB `request_body` cap, strips `Server` header, sets proxy timeouts, and forwards `X-Forwarded-*` from scoped Docker subnet | Repository (`compose.yaml`, `Caddyfile`) | App enforces its own 16 KB Kestrel cap and security headers independently; untrusted proxy headers are ignored (`REQ-31`–`REQ-34`, `REQ-36`) |
| **GOV.UK Frontend v6.6 Asset Pipeline** | Provides compiled GOV.UK v6.6 CSS/JS (`govuk-service-navigation`, error summary, back link); Node README specifies `npm ci --ignore-scripts` (Audit #21) | Repository (`IncomeTax.Presentation.Web.Node`) | Pages remain fully functional and WCAG 2.2 AA compliant with JavaScript disabled (verified by 4 no-JS Playwright projects, `REQ-37`) |
| **Future Tax Calculation & Optional Questions Epics** | Consumes typed `JourneyState` from `IncomeTax.Application` and re-enables `CheckAnswers` submit plus optional row action links | Future epics (out of scope here) | `CheckAnswers` renders cleanly without `<form>` or dead `href="#"` links (`REQ-13`, `REQ-14`, `REQ-22`) |

## Product specifics

### Consumer web service (GOV.UK Design System v6.6)

- **Tone and language:** Plain British English throughout UI copy, validation messages, headings, and documentation (sentence case for headings, summary keys, and visually hidden action text).
- **Information architecture:** Single-question-per-page linear journey under service name `Estimate your Income Tax for the current year`, with `govuk-service-navigation`, context-aware `govuk-back-link`, and consistent `govuk-heading-xl` page headings.
- **Platforms and browser matrix:** Verified across all eight Playwright projects (Chromium, Firefox, WebKit, Mobile Chrome/Safari, with JavaScript enabled and disabled) targeting WCAG 2.2 AA (`wcag22aa`).
- **Developer hygiene:** `src/IncomeTax.Presentation.Web.Node/README.md` documents `npm ci --ignore-scripts` alongside reproducible asset builds.

## Chunky story slice map

One ordered shared-code lane of three cohesive, end-to-end verifiable vertical slices. Every slice folds its own validation, accessibility, and automated tests rather than splitting horizontal setup or QA tickets.

| Slice | Title | One-line outcome | Journeys delivered | OKRs moved |
| --- | --- | --- | --- | --- |
| **S1** | Accessible validation, fractional inputs, and GOV.UK navigation shell | Users get accessible GOV.UK error summaries, inline errors, British-English copy, fractional hours/days (`1–168`, `1–7`), service navigation, back links, and compliant titles verified by 8-project Axe tests. | `UJ-1` (full), `UJ-2` (Beat 1) | `OKR-1` → Excellent |
| **S2** | Clean journey boundaries, session reset, Check Answers cleanup, and error pages | Application layer owns typed `JourneyState`, formatting, eviction, and `JourneyStage` validators; `Start now` resets cookies; `CheckAnswers` drops broken POST/dead links; GOV.UK `400`/`404`/`405`/`500` pages work with unit-tested `JourneyFilter`, >=80% Stryker, and full Playwright journey coverage. | `UJ-2` (Beats 2–3), `UJ-3` (Beats 1–3) | `OKR-2` → Excellent |
| **S3** | HTTP, cookie, Data Protection, and container security hardening | Service enforces nonce-based CSP, security headers, `no-store` caching, 16 KB payload caps, scoped proxy trust, `__Host-` cookies, HTTPS redirect + 365-day HSTS, 60-min absolute lifetime, `SetApplicationName` + `ModuleVersionId`, and hardened non-root Caddy/Docker defaults verified across all 8 Playwright projects. | `UJ-3` (Beats 2–4) | `OKR-3` → Excellent |

### 100% REQ coverage matrix

| Item | Type | Owning slice |
| --- | --- | --- |
| `REQ-01` – `REQ-12` | Validation, parsing & fractional inputs | `S1` |
| `REQ-27` – `REQ-30` | GOV.UK v6 navigation, titles, back links & markup | `S1` |
| `REQ-37 (OKR-1)` | 8-project valid/invalid/error-status Axe gate | `S1` (extended in `S2` for error pages) |
| `REQ-13` – `REQ-19` | `CheckAnswers`, `Start now` reset, error pages & 405 | `S2` |
| `REQ-20` – `REQ-26` | Clean Architecture, typed state & `CookieService` edge cases | `S2` |
| `REQ-38 (OKR-2)` | >=80% Stryker & `JourneyFilter` unit tests | `S2` |
| `REQ-39 (OKR-2)` | Change, period switch, pre-population & route-guard Playwright suite | `S2` |
| `REQ-31` – `REQ-36` | CSP, headers, 16 KB limits, proxy/HTTPS/HSTS/cookies & container stack | `S3` |
| `REQ-40 (OKR-3)` | 8-project security header, limit & 405 Playwright gate | `S3` |
| `INV-1` | Layer isolation | `S1`, `S2` |
| `INV-2` | Accessible GOV.UK output | `S1`, `S2`, `S3` |
| `INV-3` | Fail-closed cookie integrity | `S2`, `S3` |
| `INV-4` | Per-deployment cookie invalidation (`ModuleVersionId`) | `S3` |
| `INV-5` | No plaintext financial caching & 405 before antiforgery | `S2`, `S3` |

Zero requirements, OKR measurements, or invariants are uncovered.

## Open questions

| ID | Question | Owner | Needed by | Blocks |
| --- | --- | --- | --- | --- |
| `OQ-1` | Exact GOV.UK validation error copy, `govuk-service-navigation` markup, context-aware `govuk-back-link` flows, `CheckAnswers` optional-row visual layout, and `400`/`404`/`500` page templates | Sally (`ux-epic`) | Before `S1` / `S2` implementation | `REQ-01`–`REQ-05`, `REQ-14`, `REQ-17`, `REQ-27`–`REQ-30` |
| `OQ-2` | Exact `JourneyState` C# contract, `JourneyStage`-typed validator signatures, `JourneyFilter` unit-test seam, CSP nonce middleware design, scoped Docker subnet CIDR, and Data Protection local volume choice | Winston (`arch-epic`) | Before `S2` / `S3` implementation | `REQ-20`–`REQ-26`, `REQ-31`–`REQ-36` |
| `OQ-3` | **Future epic (`Tax Calculation & Optional Questions`):** Re-enable `POST /check-answers` to a tax breakdown results page and wire `Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, and `Postgraduate loan` journeys | Product Owner / Future Epic | Next epic inception | None in this epic |

## Assumptions

Standing product defaults settled during headless authoring (override before implementation if desired):

- **ASM-1 (`/hours` bounds — `REQ-09`, Rules):** Weekly working hours accept `1` to `168` at up to 2 decimal places, supporting decimal-hour UK PAYE timesheets while rejecting values below `1`, above `168`, and `>2dp` values.
- **ASM-2 (`/days` bounds — `REQ-10`, Rules):** Weekly working days accept `1` to `7` at up to 2 decimal places, supporting fractional multi-day patterns (e.g. `3.5`) while rejecting values below `1`, above `7`, and `>2dp` values.
- **ASM-3 (Canonical display formatting — `REQ-12`, Rules):** Stored hours and days trim insignificant trailing fractional zeros (`37.50` → `37.5`, `40.00` → `40`), matching whole-pound `.00` stripping on salary display.
- **ASM-4 (`CheckAnswers` optional rows — `REQ-14`, Rules):** Retain the five optional summary rows (`Tax code: 1257L`, others `Not provided`) using `govuk-summary-list__row--no-actions` with zero action links rather than hiding the section, preserving visual continuity with planned optional journeys while removing dead `href="#"` links.
- **ASM-5 (Absolute cookie lifetime cap — `REQ-35`, Rules):** Enforce a 60-minute absolute cookie lifetime cap alongside the existing 10-minute sliding idle timeout.
- **ASM-6 (Request body & form caps — `REQ-32`, Rules):** Enforce a 16 KB (16,384-byte) request body cap and 16-field / 256-byte form value limits, comfortably exceeding legitimate `<512`-byte forms while blocking reflected-response amplification DoS.
- **ASM-7 (HSTS policy — `REQ-34`, Rules):** Send 365-day (`31536000`s) `Strict-Transport-Security` with `includeSubDomains` outside Development, omitting `preload` until a public domain is registered.
