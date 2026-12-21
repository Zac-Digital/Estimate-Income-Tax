---
title: "Epic UX Design — Harden journey UX, reliability, and security"
template: ux-epic
label: "Epic UX Design"
version: 1.1.0
status: final
created: "2026-12-21"
updated: "2026-12-21"
sources:
  - ../epic-journey-hardening-and-govuk-compliance.md
  - ../audit-findings.md
  - ../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
companions:
  - EXPERIENCE.md
  - DESIGN.md
---

# Epic UX Design — Harden journey UX, reliability, and security

## Table of Contents

- [Context and inherited system](#context-and-inherited-system) — Upstream links, owner decisions, and GOV.UK v6.6.0 visual inheritance
- [Screens and IA](#screens-and-ia) — Surface inventory, route map, and non-UI requirement routing
- [Flows and journeys](#flows-and-journeys) — End-to-end user journeys mapped to PRD requirements
- [States and edge cases](#states-and-edge-cases) — Validation, session expiry, error pages, and no-JS coverage
- [Component and visual deltas](#component-and-visual-deltas) — GOV.UK Frontend v6.6.0 markup corrections and `data-testid` contract
- [Microcopy and accessibility](#microcopy-and-accessibility) — British-English error copy, titles, and WCAG 2.2 AA floor
- [Mockups and visual references](#mockups-and-visual-references) — Headless visual strategy and authoritative spine links
- [System impact and deferred](#system-impact-and-deferred) — Downstream adoption and out-of-scope items
- [Open questions](#open-questions) — Remaining architecture and future-epic coordination items
- [Assumptions](#assumptions) — Settled UX defaults recorded during headless authoring

## Context and inherited system

This UX design specification settles `OQ-1` from the [Epic PRD](../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#open-questions) for [the epic brief](../epic-journey-hardening-and-govuk-compliance.md), addressing all frontend, validation, accessibility, and GOV.UK Frontend v6.6.0 findings from [the audit](../audit-findings.md).

Because no parent `ux-system` `DESIGN.md` exists in this repository, this run includes a compact standalone [`DESIGN.md`](./DESIGN.md) locking GOV.UK Frontend v6.6.0 tokens with zero bespoke CSS overrides, paired with the full interaction contract in [`EXPERIENCE.md`](./EXPERIENCE.md).

### Preserved targets and binding owner decisions

Preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#okrs) and [the Epic PRD](../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#target-okrs) (**target band: `Excellent`**):

| ID | Measure | Baseline | Passable | Good | Excellent | How Measured |
| --- | --- | --- | --- | --- | --- | --- |
| OKR-1 | Validation & WCAG 2.2 AA compliance on valid and invalid form states | 0/4 forms render errors; 0 error-state Axe checks | 4/4 forms render GOV.UK errors & `Error:` titles with 0 Axe violations | All 4 forms support fractional hours/days & pass Axe across 8 browser projects | Full GOV.UK navigation, back links, `<title>`, and error pages pass 8-project Axe suite | Playwright + `@axe-core/playwright` (`wcag22aa`) in CI |
| OKR-2 | Journey reliability, clean boundaries & mutation coverage | `POST /check-answers` blanks data; `JourneyFilter` excluded from coverage; 0 Change/error-page tests | 0 broken form/status responses; business formatting/eviction in `IncomeTax.Application`; `JourneyFilter` unit-tested | Stryker score >= 80% on `IncomeTax.Application`; Playwright covers Change fast-forward, period switching, pre-population, and all 6 route guards | Typed journey state with zero stringly-typed re-parsing and zero CSS-class E2E selectors | `dotnet test`, `dotnet-stryker`, and Playwright full matrix |
| OKR-3 | HTTP, cookie, and container security posture | No CSP/security headers, 28.6 MiB body cap, full RFC 1918 proxy trust, root Caddy on `0.0.0.0` | Nonce-based CSP, core security headers, `Cache-Control: no-store`, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies | Strong HSTS, HTTPS redirection, absolute cookie lifetime cap, `SetApplicationName`, and container `cap_drop`/`no-new-privileges`/`127.0.0.1` bind | All hardening checks verified by automated Playwright header/limit assertions across 8 projects | Automated functional header/security tests & container stack run |

- **Invariants (`INV-1`–`INV-5`):** Preserved verbatim in [`EXPERIENCE.md#shared-nouns-and-invariants`](./EXPERIENCE.md#shared-nouns-and-invariants).
- **Owner decisions (2026-12-21):** (1) Keep *Lorem ipsum* placeholder copy on `Index.cshtml`; (2) support fractional values on `/hours` (`0.01`–`168`, up to 2 d.p.) and `/days` (`0.01`–`7`, up to 2 d.p.) with `inputmode="decimal"`; (3) remove `<form method="post">` from `CheckAnswers.cshtml` and retain the 5 optional rows with `govuk-summary-list__row--no-actions` (zero `href="#"` links).

## Screens and IA

All seven user-facing surfaces map to [`EXPERIENCE.md#information-architecture`](./EXPERIENCE.md#information-architecture):

| Surface | Reached from | Purpose | Covers REQ |
| --- | --- | --- | --- |
| Start page (`/`) | Direct entry, Service Navigation, error pages, `/salary` Back link | Retain *Lorem ipsum* intro; start fresh journey clearing prior cookies | `REQ-15`, `REQ-16`, `REQ-27`, `REQ-28`, `REQ-30`, `REQ-37` |
| Gross salary (`/salary`) | `/` Start now, `/days` / `/hours` / `/state-pension` Back, `/check-answers` Change | Enter gross pay (`£0.01`–`£9,999,999.99`, 2 d.p.) and pay period | `REQ-01`–`REQ-08`, `REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| Days worked (`/days`) | `/salary` (`Daily`), `/state-pension` Back, `/check-answers` Change | Enter fractional weekly days (`0.01`–`7`, 2 d.p.) | `REQ-01`–`REQ-04`, `REQ-07`, `REQ-08`, `REQ-10`–`REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| Hours worked (`/hours`) | `/salary` (`Hourly`), `/state-pension` Back, `/check-answers` Change | Enter fractional weekly hours (`0.01`–`168`, 2 d.p.) | `REQ-01`–`REQ-04`, `REQ-07`–`REQ-09`, `REQ-11`, `REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| State Pension (`/state-pension`) | `/salary`, `/days`, `/hours`, `/check-answers` Back or Change | Answer `Yes` or `No` to State Pension age | `REQ-01`–`REQ-05`, `REQ-07`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| Check your answers (`/check-answers`) | `/state-pension`, Change fast-forward | Review answers, Change core fields, show 5 read-only optional rows (no `<form>`) | `REQ-12`–`REQ-14`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| Error pages (`400`, `404`, `405`, `500`) | Unknown URL, bad request, disallowed method, unhandled fault | Branded GOV.UK error guidance and link to `/` bypassing `JourneyFilter` | `REQ-17`–`REQ-19`, `REQ-27`, `REQ-28`, `REQ-30`, `REQ-37` |

**Non-UI requirements:** `REQ-20`–`REQ-26`, `REQ-31`–`REQ-36`, `REQ-38`, and `REQ-40` are backend architecture, security, and unit/header verification requirements owned by Winston (`arch-epic`) and slices `S2`–`S3` (see [`EXPERIENCE.md#non-ui-epic-requirements`](./EXPERIENCE.md#non-ui-epic-requirements)).

## Flows and journeys

Three named-protagonist journeys and the full journey Mermaid diagram live in [`EXPERIENCE.md#key-flows`](./EXPERIENCE.md#key-flows):

- **Flow 1 (Priya, part-time nurse):** Hourly fractional-hours journey (`£18.50` / `37.5` hours) with empty-submit error summary recovery, `#amount` / `#period` focus jumping, canonical trailing-zero trimming, and clean Check your answers (`REQ-01`–`REQ-07`, `REQ-09`, `REQ-11`–`REQ-15`, `REQ-27`–`REQ-30`, `REQ-37`).
- **Flow 2 (Gareth, contractor):** Change pay period from `Daily` (`3.5` days) to `Yearly` (`£55,000`), verifying context-aware `Back` links, stale days eviction, Change fast-forward, and full cookie reset on re-clicking `Start now` (`REQ-06`, `REQ-12`, `REQ-15`, `REQ-16`, `REQ-20`–`REQ-22`, `REQ-29`, `REQ-39`).
- **Flow 3 (Error & guard paths):** `404` unknown URL, tampered/expired cookie fail-closed reset, and `405` disallowed HTTP method with `Allow: GET, HEAD, POST` (`REQ-17`–`REQ-19`, `REQ-23`, `REQ-27`, `REQ-28`, `REQ-37`, `INV-3`, `INV-5`).

## States and edge cases

The complete 13-state matrix (cold load, protected redirect, empty, pre-populated, validation error, submit, stale branch switch, expired/tampered cookie, `405`, `400`, `404`/`500`, offline, and JS-disabled) plus the 4-frame `/salary` validation keyframe storyboard (`K0`–`K3`) live in [`EXPERIENCE.md#state-patterns`](./EXPERIENCE.md#state-patterns).

## Component and visual deltas

All markup corrections over live Razor views and shared layouts are specified in [`EXPERIENCE.md#component-patterns`](./EXPERIENCE.md#component-patterns) and tokenised in [`DESIGN.md#components`](./DESIGN.md#components):

- **Shell modernisation (`_Head`, `_Header`, `_Layout`):** Add `govuk-service-navigation` (`{components.service-navigation}`), remove deprecated v5 `data-module="govuk-header"`, add `BeforeContent` section for `govuk-back-link`, decouple `.govuk-grid-column-two-thirds` out of `_Layout.cshtml`, remove duplicate `govuk-frontend.min.js`, enforce absolute `og:image`, and expose CSP `nonce` hooks.
- **Validation & radio ID alignment:** Standard `govuk-error-summary` with inner `<div role="alert">`, `govuk-form-group--error`, `govuk-error-message` with visually hidden `Error:`, `govuk-input--error`, hint-before-error `aria-describedby`, and first radio IDs `#period` and `#pensioner` (dropping `-1`).
- **Typography, widths & selectors:** Upgrade `/salary` `<h1>` to `govuk-heading-xl` (`{typography.heading-xl}`), size `/days` to `govuk-input--width-3` and `/hours` to `govuk-input--width-4` (`inputmode="decimal"`), convert `Start now` to `<a role="button" draggable="false" class="govuk-button govuk-button--start">`, remove `CheckAnswers` `<form>` and dead `href="#"` links (`govuk-summary-list__row--no-actions`), and standardise `data-testid` attributes across all summary rows and Change links.

## Microcopy and accessibility

Complete British-English page titles, all 15 exact validation error messages (with deterministic precedence rules), updated decimal-friendly hints, sentence-case Check your answers labels and visually hidden action suffixes, `400`/`404`/`405`/`500` error page copy, and the WCAG 2.2 AA (`wcag22aa`, `INV-2`) accessibility floor live in [`EXPERIENCE.md#microcopy-and-validation-copy`](./EXPERIENCE.md#microcopy-and-validation-copy) and [`EXPERIENCE.md#accessibility-floor`](./EXPERIENCE.md#accessibility-floor). Every frontend recommendation cites its official GOV.UK Design System documentation URL in [`EXPERIENCE.md#govuk-design-system-references`](./EXPERIENCE.md#govuk-design-system-references).

## Mockups and visual references

No disposable `.working/` sketches or external visual mockups were generated in this headless run because every surface uses unmodified GOV.UK Frontend v6.6.0 components (`@use "govuk" as *;`). Flow architecture is documented inline via Mermaid in [`EXPERIENCE.md#key-flows`](./EXPERIENCE.md#key-flows), visual tokens live in [`DESIGN.md`](./DESIGN.md), and exact component markup contracts live in [`EXPERIENCE.md#component-patterns`](./EXPERIENCE.md#component-patterns). **Spines win on conflict.**

## System impact and deferred

- **Repository-level adoption:** Promote [`DESIGN.md`](./DESIGN.md) to a shared `ux-system` contract if future epics expand beyond the core estimation journey.
- **Deferred past this epic:** Tax breakdown results page and `POST /check-answers` submission; the five optional question journeys (`Tax code`, `Scottish Income Tax`, `Pension contributions`, `Student loan`, `Postgraduate loan`); replacing *Lorem ipsum* intro paragraphs on `Index.cshtml`.

## Open questions

All `OQ-1` UX questions from [the Epic PRD](../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#open-questions) are settled. Remaining coordination items belong to architecture (`arch-epic`):

| ID | Question | Owner | Needed by | Blocks |
| --- | --- | --- | --- | --- |
| `UX-OQ-1` | Mechanism for `Start now` cookie reset on `GET` (`GET /start` redirect vs query flag on `/salary`) while preserving anchor markup (`REQ-15`, `REQ-16`) | Winston (`arch-epic`) | Before `S2` implementation | `REQ-15`, `REQ-16` |
| `UX-OQ-2` | Mechanism for tracking Change-mode context so `govuk-back-link` returns to `/check-answers` reliably without JS (`REQ-29`) | Winston (`arch-epic`) | Before `S1` / `S2` implementation | `REQ-29` |

## Assumptions

Standing UX defaults settled during headless authoring (override before implementation if desired):

- **UX-ASM-1 (`CheckAnswers` optional section lead-in copy):** Replace `"Your results may be more accurate if you answer additional questions."` with `"These optional details currently use default values."` so the read-only optional summary rows do not imply interactive actions where links have been removed (`REQ-14`).
- **UX-ASM-2 (Decimal hint clarification on `/days` and `/hours`):** Expand the hint to `"If you do not know, an approximate number is fine. You can enter decimals, for example 3.5."` (and `37.5` on `/hours`) using GOV.UK-compliant `"do not"` rather than `"don’t"`, signalling fractional support clearly (`REQ-09`, `REQ-10`).
- **UX-ASM-3 (`CheckAnswers` section heading scale):** Set `Your income` and `Additional questions (optional)` to `govuk-heading-m` per the official GOV.UK Check answers pattern rather than `govuk-heading-l`, establishing clean `xl` → `m` visual hierarchy (`REQ-30`).
- **UX-ASM-4 (`405` error page copy):** Serve `"There is a problem"` with method-not-supported guidance and a link to `/` if a browser receives an HTML `405` page, while keeping `Allow: GET, HEAD, POST` (`REQ-17`, `REQ-19`, `INV-5`).
