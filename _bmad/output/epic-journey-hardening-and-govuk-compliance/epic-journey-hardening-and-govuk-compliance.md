---
type: epic
title: "Harden journey UX, reliability, and security"
okrs: [OKR-1, OKR-2, OKR-3]
invariants: [INV-1, INV-2, INV-3, INV-4, INV-5]
sources:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/audit-findings.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
companions:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
after: []
status: in-progress
refined: true
risk: medium
---

# Harden journey UX, reliability, and security

## Description

Remediate the critical, important, and minor defects identified across `IncomeTax.Domain`, `IncomeTax.Application`, and `IncomeTax.Presentation.Web` in the 2026-12-21 three-lens codebase audit (`audit-findings.md`), bringing the service's validation, journey reliability, GOV.UK Frontend compliance, clean architecture, testability, and HTTP/container security up to a reference engineering standard.

## Outcome

Users and maintainers exercise an accessible, GOV.UK-compliant income tax estimation journey backed by Clean Architecture boundaries, hardened HTTP/container defaults, and automated unit, mutation, and WCAG 2.2 AA Playwright verification.

## OKRs

| ID | Measure | Baseline | Passable | Good | Excellent | How Measured | Owning Stories |
| --- | --- | --- | --- | --- | --- | --- | --- |
| OKR-1 | Validation & WCAG 2.2 AA compliance on valid and invalid form states | 0/4 forms render errors; 0 error-state Axe checks | 4/4 forms render GOV.UK errors & `Error:` titles with 0 Axe violations | All 4 forms support fractional hours/days & pass Axe across 8 browser projects | Full GOV.UK navigation, back links, `<title>`, and error pages pass 8-project Axe suite | Playwright + `@axe-core/playwright` (`wcag22aa`) in CI | S1, S2 |
| OKR-2 | Journey reliability, clean boundaries & mutation coverage | `POST /check-answers` blanks data; `JourneyFilter` excluded from coverage; 0 Change/error-page tests | 0 broken form/status responses; business formatting/eviction in `IncomeTax.Application`; `JourneyFilter` unit-tested | Stryker score >= 80% on `IncomeTax.Application`; Playwright covers Change fast-forward, period switching, pre-population, and all 6 route guards | Typed journey state with zero stringly-typed re-parsing and zero CSS-class E2E selectors | `dotnet test`, `dotnet-stryker`, and Playwright full matrix | S2 |
| OKR-3 | HTTP, cookie, and container security posture | No CSP/security headers, 28.6 MiB body cap, full RFC 1918 proxy trust, root Caddy on `0.0.0.0` | Nonce-based CSP, core security headers, `Cache-Control: no-store`, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies | Strong HSTS, HTTPS redirection, absolute cookie lifetime cap, `SetApplicationName`, and container `cap_drop`/`no-new-privileges`/`127.0.0.1` bind | All hardening checks verified by automated Playwright header/limit assertions across 8 projects | Automated functional header/security tests & container stack run | S3 |

## Invariants

- **INV-1 — Layer isolation:** `IncomeTax.Application` shall own all business formatting, parsing, and journey rules without upward dependencies from `IncomeTax.Domain`.
- **INV-2 — Accessible GOV.UK output:** Every rendered HTML page, including validation errors and error status pages, shall pass `@axe-core/playwright` `wcag22aa` checks across all eight projects.
- **INV-3 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN `CookieService` shall delete the browser cookie and return empty state.
- **INV-4 — Per-deployment cookie invalidation:** `CookieService` shall retain `ModuleVersionId` in its Data Protection purpose string so journey cookies invalidate on every new build.
- **INV-5 — No plaintext financial caching:** Every dynamic Razor Page response shall send `Cache-Control: no-store`.

## Requirements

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
- **REQ-13 — Remove Check Answers form:** The Web Service shall render Check your answers without an HTML form element or active submit button.
- **REQ-14 — Optional rows without dead links:** The Web Service shall render the five optional summary rows without action links or placeholder hash href attributes.
- **REQ-15 — GOV.UK Start now link:** The Web Service shall render the Start now control on the start page as a GOV.UK anchor link while retaining existing placeholder copy.
- **REQ-17 — GOV.UK error status pages:** IF an unhandled exception or 400 or 404 status occurs, THEN the Web Service shall render a GOV.UK error page.
- **REQ-18 — Error page filter bypass:** WHILE serving an error status page, the Journey Filter shall bypass journey sequence redirection.
- **REQ-20 — Application-owned business rules:** The Application Layer shall own salary formatting, stale hours or days eviction, default tax code resolution, and forward stage routing.
- **REQ-21 — Stage-typed journey validators:** The Application Layer shall validate journey navigation using typed `JourneyStage` identifiers rather than Presentation view paths.
- **REQ-22 — Typed journey state model:** The Application Layer shall persist and expose typed `JourneyState` values without re-parsing formatted display strings.
- **REQ-23 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN the Cookie Service shall delete the browser cookie and return empty state.
- **REQ-24 — Safe response cookie mutation:** IF the HTTP response has already started, THEN the Cookie Service shall skip response header mutations.
- **REQ-25 — Same-request cookie cleanup:** WHEN the Cookie Service empties journey state, the Cookie Service shall remove earlier journey `Set-Cookie` headers without altering sibling cookies.
- **REQ-26 — Reject null cookie updates:** IF a caller passes a null value to update journey state, THEN the Cookie Service shall throw an `ArgumentNullException`.
- **REQ-27 — GOV.UK service navigation:** The Web Service shall render the GOV.UK service navigation header displaying the service name on every page.
- **REQ-28 — Compliant HTML page titles:** The Web Service shall format every HTML page title as `"<Heading> - Estimate your Income Tax for the current year - GOV.UK"`.
- **REQ-29 — Linear server-computed back links:** The Web Service shall render a GOV.UK back link on every question and Check your answers page returning to the prior linear step.
- **REQ-30 — GOV.UK v6 markup consistency:** The Web Service shall enforce GOV.UK v6 heading scales, sentence-case labels, single script initialisation, and absolute Open Graph image URLs.
- **REQ-31 — Nonce-based CSP and security headers:** The Web Service shall send nonce-based `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, `X-Frame-Options`, and `Cache-Control: no-store` headers.
- **REQ-32 — Request body and form limits:** IF a request exceeds 16 KB or 16 form fields of 256 bytes, THEN the Web Service shall reject the payload.
- **REQ-33 — Scoped proxy trust and host cookies:** WHILE running outside Development, the Web Service shall trust only the scoped ingress proxy subnet and enforce `__Host-` journey cookies.
- **REQ-34 — HTTPS redirection and HSTS:** WHILE running outside Development, the Web Service shall redirect HTTP requests to HTTPS and send 365-day HSTS headers with `includeSubDomains`.
- **REQ-35 — Cookie lifetime and Data Protection:** The Cookie Service shall enforce a 10-minute idle timeout, a 60-minute absolute lifetime, a stable application name, and per-deployment `ModuleVersionId` invalidation.
- **REQ-36 — Hardened container and proxy stack:** The Container Stack shall run Caddy non-root on `127.0.0.1` with dropped Linux capabilities, `no-new-privileges`, stripped server headers, and pinned Alpine packages.
- **REQ-37 (OKR-1) — Accessibility verification gate:** The Functional Test Suite shall verify zero `wcag22aa` Axe violations on valid, invalid, and error-status pages across all eight browser projects.
- **REQ-38 (OKR-2) — Unit and mutation coverage gate:** The Automated Test Suite shall achieve at least 80 percent Stryker mutation score on `IncomeTax.Application` and unit-test `JourneyFilter`.
- **REQ-39 (OKR-2) — Journey regression suite:** The Functional Test Suite shall verify Change fast-forward, period switching, pre-population, route guards, and accessible locators across all journeys.
- **REQ-40 (OKR-3) — Security posture verification:** The Functional Test Suite shall assert security headers, `no-store` caching, and payload limit rejection across all eight browser projects.

## Story Coverage Matrix

| Story | Chunky Vertical Slice | Requirements Covered | Binding Invariants | OKRs Moved |
| --- | --- | --- | --- | --- |
| **S1** | Accessible validation, fractional inputs, and GOV.UK navigation shell | REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09, REQ-10, REQ-11, REQ-12, REQ-27, REQ-28, REQ-29, REQ-30, REQ-37 | INV-1, INV-2 | OKR-1 |
| **S2** | Clean journey boundaries, session reset, Check Answers cleanup, and error pages | REQ-13, REQ-14, REQ-15, REQ-17, REQ-18, REQ-20, REQ-21, REQ-22, REQ-23, REQ-24, REQ-25, REQ-26, REQ-37, REQ-38, REQ-39 | INV-1, INV-2, INV-3, INV-5 | OKR-1, OKR-2 |
| **S3** | HTTP, cookie, Data Protection, and container security hardening | REQ-31, REQ-32, REQ-33, REQ-34, REQ-35, REQ-36, REQ-40 | INV-2, INV-3, INV-4, INV-5 | OKR-3 |

## Done when

- All four question pages render GOV.UK error summaries, inline errors, British-English messages, and `Error:` `<title>` prefixes on invalid input, accept fractional hours and days, and pass `@axe-core/playwright` (`wcag22aa`) in both valid and error states (`OKR-1`, `INV-2`).
- `CheckAnswers` has no broken `<form method="post">`, non-journey GOV.UK `400`/`404`/`500` error pages work cleanly with `JourneyFilter`, business formatting/eviction logic lives in `IncomeTax.Application`, `JourneyFilter` is unit-tested, and Playwright covers Change fast-forward, period switching, pre-population, and all route guards (`OKR-2`, `INV-1`, `INV-3`, `INV-5`).
- Strict nonce-based CSP, HTTP security headers, `Cache-Control: no-store`, 16 KB Kestrel/Form/Caddy caps, scoped `ForwardedHeaders`, `__Host-` cookies, absolute cookie lifetime cap, `SetApplicationName`, and hardened `compose.yaml`/`Caddyfile`/`Dockerfile` defaults pass the full 8-project Playwright Docker suite (`OKR-3`, `INV-4`, `INV-5`).

## Boundaries

- Non-goal: Implementing the Income Tax calculation engine or tax breakdown results page (separate feature epic).
- Non-goal: Implementing the optional question journeys (`Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`).
- Non-goal: Replacing the *Lorem ipsum* placeholder paragraphs on `Index.cshtml`.
- Non-goal: Adding external multi-replica Data Protection key stores (Redis, cloud KMS/Key Vault) or public internet rate-limiting middleware (`AddRateLimiter`).
- Non-goal: Removing `ModuleVersionId` from `CookieService.ProtectorPurpose` (per-deployment invalidation is intentional).

## References

- source — _bmad/output/epic-journey-hardening-and-govuk-compliance/audit-findings.md, Codebase Audit Findings
- prd — _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md, Requirements and Chunky story slice map
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance.md, Epic UX Design
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md, GOV.UK Frontend v6.6.0 Design Contract
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md, Experience Spine
- architecture — _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md, Epic Technical Design
- policy — AGENTS.md, Policy and Running and verifying
- policy — src/AGENTS.md, Source Code Instructions
- policy — test/AGENTS.md, Test Instructions

## Notes

- Decision (2026-12-21): Keep *Lorem ipsum* placeholder copy on `Index.cshtml` (owner call).
- Decision (2026-12-21): Run full BMad discovery (`prd-epic` with John, `ux-epic` with Sally, `arch-epic` with Winston) before refining and slicing this epic, as a personal upskilling and high-bar engineering reference project (owner call).
- Decision (2026-12-21): Support fractional values (decimals) on both `/hours` (`HowManyHoursWorked`) and `/days` (`HowManyDaysWorked`) (owner call).
- Decision (2026-12-21): Remove `<form method="post">` from `CheckAnswers.cshtml` for now until the calculation results stage exists (owner call).
- Decision (2026-12-21): Keep `ModuleVersionId` in `CookieService.ProtectorPurpose` so journey cookies invalidate on every fresh deployment; scope out external KMS/Redis key stores and public rate-limiting middleware (owner call).
- Decision (2026-12-21): Author and commit epic planning artefacts on branch `docs/plan-journey-hardening-epic` off `development` (owner call).
- Decision (2026-12-21): Adopted final `prd-epic`, `ux-epic` (`DESIGN.md`, `EXPERIENCE.md`), and `arch-epic` (`AD-1`–`AD-11`), settling all three prior epic discovery questions with zero contradictions.
- Decision (2026-12-21): Adopted John's `Chunky story slice map` verbatim into one ordered shared-code lane (`S1` → `S2` → `S3`) so `S2` builds on `S1`'s parsing, formatting, and layout shell, and `S3` hardens `S2`'s typed `CookieService`, `Program.cs` pipeline, and Presentation Web unit/functional suites.
- Assumption: Epic risk set to `medium` (touches every Razor Page, `JourneyFilter`, `CookieService`, `Program.cs`, and container config, though no real end users are exposed) — confirm or adjust.
- Parked: `OQ-3` (future `Tax Calculation & Optional Questions` epic) — re-enable `POST /check-answers` to a tax breakdown results page and wire `Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, and `Postgraduate loan`.
- Decision (2026-12-22): Reconciled Stories 1 and 2 after PRs `#208`, `#210`, `#217`, `#212`, `#213`, `#214`, and `#215` merged into `development`; accepted direct Start now link preserving journey cookies and removal of custom `405` HTTP method guarding from `JourneyFilter` and `Program.cs` (owner call).
- Dropped: `REQ-16` (2026-12-22) — Start now links directly to `/salary` and preserves existing journey cookies (PR `#214`, owner call).
- Dropped: `REQ-19` (2026-12-22) — Custom `405 Method Not Allowed` guarding removed from `JourneyFilter` and `Program.cs`, and `405` assertions removed from `INV-5`, `REQ-17`, and `REQ-40` (PR `#215`, owner call).
