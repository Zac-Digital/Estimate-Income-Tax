---
id: 1
type: story
title: "Accessible validation, fractional inputs, and GOV.UK navigation shell"
parent: epic-journey-hardening-and-govuk-compliance
covers: [REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09, REQ-10, REQ-11, REQ-12, REQ-27, REQ-28, REQ-29, REQ-30, REQ-37]
okrs: [OKR-1]
invariants: [INV-1, INV-2]
context:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
after: []
refined: true
hitl: false
risk: medium
---

# Accessible validation, fractional inputs, and GOV.UK navigation shell

## Description

Users receive accessible GOV.UK error summaries, inline errors, plain British-English copy, fractional hours and days support, service navigation, back links, and compliant page titles across all question pages. All valid and invalid form states pass WCAG 2.2 AA Axe checks across eight Playwright browser projects.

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
- **REQ-27 — GOV.UK service navigation:** The Web Service shall render the GOV.UK service navigation header displaying the service name on every page.
- **REQ-28 — Compliant HTML page titles:** The Web Service shall format every HTML page title as `"<Heading> - Estimate your Income Tax for the current year - GOV.UK"`.
- **REQ-29 — Linear server-computed back links:** The Web Service shall render a GOV.UK back link on every question and Check your answers page returning to the prior linear step.
- **REQ-30 — GOV.UK v6 markup consistency:** The Web Service shall enforce GOV.UK v6 heading scales, sentence-case labels, single script initialisation, and absolute Open Graph image URLs.
- **REQ-37 (OKR-1) — Accessibility verification gate:** The Functional Test Suite shall verify zero `wcag22aa` Axe violations on valid, invalid, and error-status pages across all eight browser projects.

## Invariants & Boundaries

- Binding invariants: `INV-1` (Layer isolation), `INV-2` (Accessible GOV.UK output)
- Must not change: Retain the existing *Lorem ipsum* placeholder paragraphs on the start page and do not implement tax calculation results or the five optional tax question journeys.
- Scope hand-off: Story 2 extends `REQ-37` to newly added GOV.UK error status pages (`400`, `404`, `405`, `500`) and completes `Start now` cookie reset, `CheckAnswers` cleanup, and full Change-mode routing.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-01, REQ-02, REQ-03, REQ-04, REQ-05 | Empty POST on `/salary`, `/days`, `/hours`, `/state-pension` | HTTP 200; `"Error: "` `<title>` prefix; `govuk-error-summary` linking `#amount`, `#period`, `#days-worked`, `#hours-worked`, `#pensioner`; inline `govuk-error-message` bound via `aria-describedby` with exact British-English copy | Playwright 8-project suite |
| REQ-06, REQ-07, REQ-08 | Submit `£18.50`, `£50,000.00`, `1e2`, `+100`, `1,2.5`, `100.000`, `0`, `10000000` on `/salary` | Valid inputs accepted; each invalid input renders exactly one British-English message and preserves raw attempted text | xUnit (`JourneyInputParser`) + Playwright |
| REQ-09, REQ-10, REQ-11, REQ-12 | Submit `37.50` / `168` / `168.01` / `37.555` on `/hours` and `3.50` / `7` / `7.01` / `3.555` on `/days` | Inputs use `inputmode="decimal"` and `govuk-input--width-4` / `width-3`; valid decimals accepted and formatted as `37.5` / `3.5` / `£50,000`; invalid values rejected with single message | xUnit (`JourneyInputParser`, `JourneyDisplayFormatter`) + Playwright |
| REQ-27, REQ-28, REQ-29, REQ-30 | Navigate `/`, `/salary`, `/days`, `/hours`, `/state-pension`, `/check-answers` (JS on and JS off) | `govuk-service-navigation` visible on all pages; exact `<title>` format; server-computed `govuk-back-link` targets prior step; `xl` page headings, sentence-case labels, single script init, absolute `og:image` | Playwright 8-project suite |
| REQ-37 (OKR-1) | Run `@axe-core/playwright` (`wcag22aa`) on every valid and invalid form state | Zero Axe violations across all 8 browser projects (desktop, mobile, JS on and JS off) | Playwright Axe gate |

Verify: Submit blank, malformed, and out-of-range values on `/salary`, `/days`, `/hours`, and `/state-pension`, then complete an hourly fractional-hours journey (`£18.50`, `37.50` hours) and confirm the 8-project Playwright Axe suite passes with zero violations.

## References

- parent — _bmad/output/epic-journey-hardening-and-govuk-compliance/epic-journey-hardening-and-govuk-compliance.md, Requirements
- prd — _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#requirements, Validation and GOV.UK compliance
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md, GOV.UK Frontend v6.6.0 Design Contract
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#component-patterns, Component Patterns
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#microcopy-and-validation-copy, Microcopy and Validation Copy
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#accessibility-floor, Accessibility Floor
- architecture — _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md#invariants-and-decisions, AD-1, AD-2, AD-5, and AD-7
