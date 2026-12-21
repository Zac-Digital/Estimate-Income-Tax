---
type: epic
title: "Harden journey UX, reliability, and security"
okrs: [OKR-1, OKR-2, OKR-3]
invariants: [INV-1, INV-2, INV-3, INV-4, INV-5]
sources:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/audit-findings.md
companions: []
after: []
refined: false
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
| OKR-1 | Validation & WCAG 2.2 AA compliance on valid and invalid form states | 0/4 forms render errors; 0 error-state Axe checks | 4/4 forms render GOV.UK errors & `Error:` titles with 0 Axe violations | All 4 forms support fractional hours/days & pass Axe across 8 browser projects | Full GOV.UK navigation, back links, `<title>`, and error pages pass 8-project Axe suite | Playwright + `@axe-core/playwright` (`wcag22aa`) in CI | TBD (pending refinement) |
| OKR-2 | Journey reliability, clean boundaries & mutation coverage | `POST /check-answers` blanks data; `JourneyFilter` excluded from coverage; 0 Change/error-page tests | 0 broken form/status responses; business formatting/eviction in `IncomeTax.Application`; `JourneyFilter` unit-tested | Stryker score >= 80% on `IncomeTax.Application`; Playwright covers Change fast-forward, period switching, pre-population, and all 6 route guards | Typed journey state with zero stringly-typed re-parsing and zero CSS-class E2E selectors | `dotnet test`, `dotnet-stryker`, and Playwright full matrix | TBD (pending refinement) |
| OKR-3 | HTTP, cookie, and container security posture | No CSP/security headers, 28.6 MiB body cap, full RFC 1918 proxy trust, root Caddy on `0.0.0.0` | Nonce-based CSP, core security headers, `Cache-Control: no-store`, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies | Strong HSTS, HTTPS redirection, absolute cookie lifetime cap, `SetApplicationName`, and container `cap_drop`/`no-new-privileges`/`127.0.0.1` bind | All hardening checks verified by automated Playwright header/limit assertions across 8 projects | Automated functional header/security tests & container stack run | TBD (pending refinement) |

## Invariants

- **INV-1 — Layer isolation:** `IncomeTax.Application` shall own all business formatting, parsing, and journey rules without upward dependencies from `IncomeTax.Domain`.
- **INV-2 — Accessible GOV.UK output:** Every rendered HTML page, including validation errors and error status pages, shall pass `@axe-core/playwright` `wcag22aa` checks across all eight projects.
- **INV-3 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN `CookieService` shall delete the browser cookie and return empty state.
- **INV-4 — Per-deployment cookie invalidation:** `CookieService` shall retain `ModuleVersionId` in its Data Protection purpose string so journey cookies invalidate on every new build.
- **INV-5 — No plaintext financial caching:** Every dynamic Razor Page response shall send `Cache-Control: no-store` and reject disallowed HTTP methods before antiforgery validation.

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
- Assumption: Epic risk set to `medium` (touches every Razor Page, `JourneyFilter`, `CookieService`, `Program.cs`, and container config, though no real end users are exposed) — confirm or adjust.
- Open question: [John / `prd-epic`] Exact decimal precision, valid ranges, rounding/display rules for fractional `/hours` (e.g. `0.01..168` vs `0.25` increments) and `/days` (e.g. `0.5..7` vs `0.01..7`), and whether the five optional summary rows on `CheckAnswers` (`Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`) should stay visible without dead `href="#"` links or be hidden until implemented.
- Open question: [Sally / `ux-epic`] Exact GOV.UK Design System validation copy, error summary/inline error patterns, `govuk-service-navigation` header, context-aware `govuk-back-link` flows, page `<title>` format, `Index` Start link styling, `CheckAnswers` optional-row treatment, and GOV.UK `400`/`404`/`500` error page layouts.
- Open question: [Winston / `arch-epic`] Application vs Presentation contracts for typed `JourneyState` vs formatted strings, `JourneyStage`-typed validators and `JourneyFilter` unit-test seam, Start vs Change-mode navigation mechanics, CSP nonce/security-header middleware, scoped Docker `ForwardedHeaders` subnet, Data Protection `SetApplicationName` / optional local volume, and absolute cookie lifetime cap.
