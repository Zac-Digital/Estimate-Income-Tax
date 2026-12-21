---
id: 2
type: story
title: "Clean journey boundaries, session reset, Check Answers cleanup, and error pages"
parent: epic-journey-hardening-and-govuk-compliance
covers: [REQ-13, REQ-14, REQ-15, REQ-16, REQ-17, REQ-18, REQ-19, REQ-20, REQ-21, REQ-22, REQ-23, REQ-24, REQ-25, REQ-26, REQ-37, REQ-38, REQ-39]
okrs: [OKR-1, OKR-2]
invariants: [INV-1, INV-2, INV-3, INV-5]
context:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
after: [1]
refined: true
hitl: false
risk: medium
---

# Clean journey boundaries, session reset, Check Answers cleanup, and error pages

## Description

The Application Layer owns typed journey state, stage-typed validators, eviction rules, and fail-closed cookie edge cases while Start now resets prior sessions, Check your answers removes its broken form and dead links, and branded GOV.UK error pages bypass journey redirection. Automated unit, Stryker mutation (>=80%), and Playwright journey and error-page Axe suites verify every route guard and transition.

## Requirements

- **REQ-13 — Remove Check Answers form:** The Web Service shall render Check your answers without an HTML form element or active submit button.
- **REQ-14 — Optional rows without dead links:** The Web Service shall render the five optional summary rows without action links or placeholder hash href attributes.
- **REQ-15 — GOV.UK Start now link:** The Web Service shall render the Start now control on the start page as a GOV.UK anchor link while retaining existing placeholder copy.
- **REQ-16 — Session reset on Start now:** WHEN a user activates Start now from the start page, the Web Service shall clear existing journey cookies before loading the salary page.
- **REQ-17 — GOV.UK error status pages:** IF an unhandled exception or 400, 404, or 405 status occurs, THEN the Web Service shall render a GOV.UK error page.
- **REQ-18 — Error page filter bypass:** WHILE serving an error status page, the Journey Filter shall bypass journey sequence redirection.
- **REQ-19 — Disallowed HTTP method rejection:** IF a request uses an HTTP method other than GET, HEAD, or POST, THEN the Web Service shall return 405 Method Not Allowed.
- **REQ-20 — Application-owned business rules:** The Application Layer shall own salary formatting, stale hours or days eviction, default tax code resolution, and forward stage routing.
- **REQ-21 — Stage-typed journey validators:** The Application Layer shall validate journey navigation using typed `JourneyStage` identifiers rather than Presentation view paths.
- **REQ-22 — Typed journey state model:** The Application Layer shall persist and expose typed `JourneyState` values without re-parsing formatted display strings.
- **REQ-23 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN the Cookie Service shall delete the browser cookie and return empty state.
- **REQ-24 — Safe response cookie mutation:** IF the HTTP response has already started, THEN the Cookie Service shall skip response header mutations.
- **REQ-25 — Same-request cookie cleanup:** WHEN the Cookie Service empties journey state, the Cookie Service shall remove earlier journey `Set-Cookie` headers without altering sibling cookies.
- **REQ-26 — Reject null cookie updates:** IF a caller passes a null value to update journey state, THEN the Cookie Service shall throw an `ArgumentNullException`.
- **REQ-37 (OKR-1) — Accessibility verification gate:** The Functional Test Suite shall verify zero `wcag22aa` Axe violations on valid, invalid, and error-status pages across all eight browser projects.
- **REQ-38 (OKR-2) — Unit and mutation coverage gate:** The Automated Test Suite shall achieve at least 80 percent Stryker mutation score on `IncomeTax.Application` and unit-test `JourneyFilter`.
- **REQ-39 (OKR-2) — Journey regression suite:** The Functional Test Suite shall verify Change fast-forward, period switching, pre-population, route guards, and accessible locators across all journeys.

## Invariants & Boundaries

- Binding invariants: `INV-1` (Layer isolation), `INV-2` (Accessible GOV.UK output), `INV-3` (Fail-closed cookie integrity), `INV-5` (No plaintext financial caching)
- Must not change: Retain `ModuleVersionId` in the Data Protection purpose string, retain *Lorem ipsum* copy on the start page, and do not add external mocking libraries to unit tests.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-13, REQ-14 | Load `/check-answers` with completed journey state | Zero `<form>` elements or submit buttons; five optional rows use `govuk-summary-list__row--no-actions` with zero `href="#"` links; `POST /check-answers` returns `405` | Playwright 8-project suite |
| REQ-15, REQ-16 | Complete a journey, return to `/`, and click `Start now` | Anchor link routes via `GET /start` with `Cache-Control: no-store`, clears journey cookies, loads blank `/salary`, and proceeds linearly without fast-forwarding | Playwright + xUnit |
| REQ-17, REQ-18, REQ-19, REQ-37 (OKR-1) | Request `/non-existent`, send `DELETE /salary`, trigger `400` bad request, or unhandled `500` | Returns `404`/`405` (with `Allow` header before antiforgery)/`400`/`500` GOV.UK error HTML with service navigation, compliant `<title>`, recovery link to `/`, zero `JourneyFilter` crash, and zero Axe violations | Presentation unit tests + Playwright 8-project Axe suite |
| REQ-20, REQ-21, REQ-22 | Switch pay period `Day` → `Year` or `Year` → `Hour`; inspect `IncomeTax.Application` contracts | Stale `DaysWorked`/`HoursWorked` evicted; typed `JourneyState` and `JourneyStage` validators pass with zero string re-parsing | xUnit (`IncomeTax.Application.Unit`) |
| REQ-23, REQ-24, REQ-25, REQ-26 | Tampered/malformed/expired cookie, `HasStarted == true`, same-request write-then-clear with sibling cookie, null `SaveState` | Fail-closed delete returning empty state; skipped mutation when started; own `Set-Cookie` stripped while sibling preserved; `ArgumentNullException` thrown on null | xUnit (`CookieService` tests) |
| REQ-38 (OKR-2), REQ-39 (OKR-2) | Run `dotnet test`, `dotnet-stryker`, and full Playwright matrix | `JourneyFilter` unit-tested without `[ExcludeFromCodeCoverage]`; Stryker >= 80% on `IncomeTax.Application`; Playwright verifies Change fast-forward, period switching, pre-population, all 6 route guards, and zero CSS-class selectors | `dotnet test`, `dotnet-stryker`, Playwright 8-project suite |

Verify: Run `dotnet test`, `dotnet-stryker` (>=80% on `IncomeTax.Application`), and the 8-project Playwright suite covering Change fast-forward, period switching, `Start now` reset, all route guards, `405` rejection, and `400`/`404`/`405`/`500` GOV.UK error pages with zero Axe violations.

## References

- parent — _bmad/output/epic-journey-hardening-and-govuk-compliance/epic-journey-hardening-and-govuk-compliance.md, Requirements
- prd — _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#requirements, Journey controls and Clean Architecture
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md, GOV.UK Frontend v6.6.0 Design Contract
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#information-architecture, Information Architecture
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#state-patterns, State Patterns
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#error-status-page-copy-req-17, Error status page copy
- architecture — _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md#invariants-and-decisions, AD-1, AD-3, AD-4, AD-5, AD-6, and AD-9
