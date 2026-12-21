---
name: Estimate your Income Tax — Journey Hardening Experience Spine
status: final
updated: "2026-12-21"
sources:
  - ../epic-journey-hardening-and-govuk-compliance.md
  - ../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - ../audit-findings.md
  - ./DESIGN.md
---

# Estimate your Income Tax — Experience Spine

## Foundation

Estimate your Income Tax is a server-rendered .NET 10 Razor Pages web service using **GOV.UK Frontend v6.6.0**. Every screen works identically with JavaScript enabled and with JavaScript disabled across desktop, tablet, and mobile viewports, meeting WCAG 2.2 AA (`wcag22aa`, `INV-2`). Visual tokens and component styles live in [`DESIGN.md`](./DESIGN.md); this spine defines the authoritative interaction, state, navigation, accessibility, and British-English microcopy contract for the epic. **Spines win on conflict** if any code snippet or diagram diverges from a stated rule.

### Shared nouns and invariants

Shared nouns (`Web Service`, `Application Layer`, `Domain Layer`, `Journey Filter`, `Cookie Service`, `Container Stack`, `Journey State`) follow [the Epic PRD](../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#shared-nouns) verbatim.

Binding invariants preserved verbatim from [the epic brief](../epic-journey-hardening-and-govuk-compliance.md#invariants):

- **INV-1 — Layer isolation:** `IncomeTax.Application` shall own all business formatting, parsing, and journey rules without upward dependencies from `IncomeTax.Domain`.
- **INV-2 — Accessible GOV.UK output:** Every rendered HTML page, including validation errors and error status pages, shall pass `@axe-core/playwright` `wcag22aa` checks across all eight projects.
- **INV-3 — Fail-closed cookie integrity:** IF a journey cookie is tampered, malformed, or expired, THEN `CookieService` shall delete the browser cookie and return empty state.
- **INV-4 — Per-deployment cookie invalidation:** `CookieService` shall retain `ModuleVersionId` in its Data Protection purpose string so journey cookies invalidate on every new build.
- **INV-5 — No plaintext financial caching:** Every dynamic Razor Page response shall send `Cache-Control: no-store` and reject disallowed HTTP methods before antiforgery validation.

### Non-UI epic requirements

The following PRD requirements have no direct visual surface and are owned by backend architecture (`arch-epic`) and security/test slices:

| Requirements | Scope | Owning companion / slice |
| --- | --- | --- |
| `REQ-20` – `REQ-26` | Application-owned rules, `JourneyStage` validators, typed `JourneyState`, and `CookieService` edge cases | Winston (`arch-epic`), Slice `S2` |
| `REQ-31` – `REQ-36` | Nonce CSP, HTTP security headers, 16 KB body/form caps, scoped proxy trust, `__Host-` cookies, HTTPS/HSTS, Data Protection, and container hardening | Winston (`arch-epic`), Slice `S3` |
| `REQ-38`, `REQ-40` | Unit/Stryker >= 80% coverage gate and automated HTTP header/limit/405 Playwright verification | `arch-epic` & Functional Test Suite, Slices `S2`–`S3` |

*(Note: `_Layout.cshtml` exposes a CSP nonce attribute hook on its inline `<script>` block to support `REQ-31`.)*

## Information Architecture

Single-question-per-page linear GOV.UK service under service name **`Estimate your Income Tax for the current year`**, with conditional branching for daily and hourly pay periods and direct edit return from `/check-answers`.

| Surface | Route | Reached from | Purpose | Covers REQ |
| --- | --- | --- | --- | --- |
| **Start page (`Index`)** | `/` | Direct URL, Service Navigation link, error page links, `/salary` Back link | Introduce service (retaining *Lorem ipsum* copy per owner decision) and start a fresh journey by clearing prior cookies | `REQ-15`, `REQ-16`, `REQ-27`, `REQ-28`, `REQ-30`, `REQ-37` |
| **Gross salary (`Salary`)** | `/salary` | Start page `Start now`, `/days` or `/hours` or `/state-pension` Back link, `/check-answers` Change link | Capture gross pay amount (`£0.01`–`£9,999,999.99`, up to 2 d.p.) and pay period (6 radio options) | `REQ-01`–`REQ-08`, `REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| **Days worked (`HowManyDaysWorked`)** | `/days` | `/salary` (`Daily`), `/state-pension` Back link, `/check-answers` Change link | Capture fractional weekly days worked (`0.01`–`7`, up to 2 d.p.) | `REQ-01`–`REQ-04`, `REQ-07`, `REQ-08`, `REQ-10`–`REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| **Hours worked (`HowManyHoursWorked`)** | `/hours` | `/salary` (`Hourly`), `/state-pension` Back link, `/check-answers` Change link | Capture fractional weekly hours worked (`0.01`–`168`, up to 2 d.p.) | `REQ-01`–`REQ-04`, `REQ-07`–`REQ-09`, `REQ-11`, `REQ-12`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| **State Pension (`StatePension`)** | `/state-pension` | `/salary` (non-daily/hourly), `/days`, `/hours`, `/check-answers` Back or Change link | Capture whether user is over State Pension age (`Yes` / `No`) | `REQ-01`–`REQ-05`, `REQ-07`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| **Check your answers (`CheckAnswers`)** | `/check-answers` | `/state-pension` submit, Change fast-forward | Review entered answers, jump to Change any core answer, and view 5 read-only optional defaults without a `<form>` or dead links | `REQ-12`–`REQ-14`, `REQ-27`–`REQ-30`, `REQ-37`, `REQ-39` |
| **Error pages (`400`, `404`, `405`, `500`)** | Re-executed error handler | Unknown URL (`404`), bad request/antiforgery (`400`), disallowed method (`405`), unhandled exception (`500`) | Present branded GOV.UK error guidance and recovery link to `/` without triggering journey redirection | `REQ-17`, `REQ-18`, `REQ-19`, `REQ-27`, `REQ-28`, `REQ-30`, `REQ-37` |

### Context-aware Back link routing

The Web Service renders `<a href="..." class="govuk-back-link" data-testid="back-link">Back</a>` inside the `_Layout.cshtml` `BeforeContent` section (above `<main>`) using deterministic server-computed URLs — never `javascript:history.back()`.

| Current surface | Linear journey `Back` href | Change-from-`CheckAnswers` `Back` href |
| --- | --- | --- |
| `/` (`Index`) | Omitted | Not applicable |
| `/salary` | `/` | `/check-answers` |
| `/days` | `/salary` | `/check-answers` (direct Change on `Days worked a week`); `/salary` (after switching period to `Daily` via Change on `Gross income`) |
| `/hours` | `/salary` | `/check-answers` (direct Change on `Hours worked a week`); `/salary` (after switching period to `Hourly` via Change on `Gross income`) |
| `/state-pension` | `/days` (when `Period == Day`), `/hours` (when `Period == Hour`), otherwise `/salary` | `/check-answers` |
| `/check-answers` | `/state-pension` | `/state-pension` |
| `400`, `404`, `405`, `500` error pages | Omitted | Not applicable |

## Key Flows

```mermaid
flowchart TD
    Start["/ (Start page)"] -->|"Start now (clears cookies)"| Salary["/salary"]
    Salary -->|"Invalid POST"| SalaryErr["/salary (Error summary + inline errors)"]
    SalaryErr -->|"Valid POST"| Salary
    Salary -->|"Daily"| Days["/days (0.01-7, 2dp)"]
    Salary -->|"Hourly"| Hours["/hours (0.01-168, 2dp)"]
    Salary -->|"Yearly / Monthly / 4 weeks / Weekly"| Pension["/state-pension"]
    Days -->|"Invalid POST"| DaysErr["/days (Error summary + inline error)"]
    DaysErr -->|"Valid POST"| Pension
    Days -->|"Valid POST"| Pension
    Hours -->|"Invalid POST"| HoursErr["/hours (Error summary + inline error)"]
    HoursErr -->|"Valid POST"| Pension
    Hours -->|"Valid POST"| Pension
    Pension -->|"Invalid POST"| PensionErr["/state-pension (Error summary + inline error)"]
    PensionErr -->|"Valid POST"| Check
    Pension -->|"Valid POST"| Check["/check-answers (No form POST)"]
    Check -->|"Change link"| Edit["Target page (pre-populated, Back -> /check-answers)"]
    Edit -->|"Submit unchanged branch"| Check
    Edit -->|"Period switched to Daily/Hourly"| SubQ["/days or /hours"] --> Check
    Any["Invalid URL / method / fault"] --> Err["GOV.UK 400 / 404 / 405 / 500"]
    Err -->|"Return to start"| Start
```

### Flow 1 — Hourly fractional-hours estimate with validation recovery (Priya, part-time nurse)

Covers: GOV.UK error summary (`REQ-01`), inline field errors (`REQ-02`), error title prefix (`REQ-03`), British-English copy (`REQ-04`), radio anchor targets (`REQ-05`), salary parsing (`REQ-06`), single error per field (`REQ-07`), fractional hours (`REQ-09`), decimal controls (`REQ-11`), canonical formatting (`REQ-12`), Check Answers cleanup (`REQ-13`, `REQ-14`), Start now link (`REQ-15`), GOV.UK navigation and titles (`REQ-27`–`REQ-30`), accessibility gate (`REQ-37`).

1. Priya opens `/` and reads the service name in the `govuk-service-navigation` bar and the `xl` heading.
2. Priya activates the `Start now` anchor link (`data-testid="button-start-now"`). The Web Service clears prior journey cookies and navigates to `/salary`.
3. Priya clicks `Save and continue` without entering data. The Web Service returns HTTP 200 with `<title>Error: How much are you paid? - Estimate your Income Tax for the current year - GOV.UK</title>`, focuses the `govuk-error-summary` containing links to `#amount` and `#period`, and displays inline error messages above both controls.
4. Priya selects `#amount` in the error summary; focus moves to the amount input. She pastes `£18.50`, selects `Hourly`, and submits.
5. The Application Layer strips `£`, stores `18.50` and `Hour`, evicts any stale days value, and redirects to `/hours`.
6. On `/hours`, Priya sees a `Back` link to `/salary` and a `govuk-input--width-4` decimal-keypad input. She enters `37.50` and submits.
7. On `/state-pension`, Priya sees a `Back` link to `/hours`, selects `No`, and submits.
8. **Climax:** `/check-answers` renders `£18.50 an hour`, `37.5` (trailing zero trimmed), and `No`, followed by the five read-only optional rows (`Tax code: 1257L`, four `Not provided`) with zero dead links and no broken submit form.

**Failure branch:** If Priya enters `180` on `/hours`, the Web Service re-renders `/hours` with `Error: ` in `<title>`, preserves `"180"` in the input, focuses the error summary linking to `#hours-worked`, and displays `"Hours worked a week must be between 0.01 and 168"`.

### Flow 2 — Change pay period from Check your answers and restart cleanly (Gareth, contractor)

Covers: Salary parsing (`REQ-06`), canonical formatting (`REQ-12`), Start now cookie reset (`REQ-15`, `REQ-16`), Application business rules (`REQ-20`), stage-typed navigation (`REQ-21`, `REQ-22`), context-aware back links (`REQ-29`), journey regression matrix (`REQ-39`).

1. Gareth completes the journey with `£450` `Daily`, `3.5` days, and `No` for State Pension, landing on `/check-answers`.
2. Gareth clicks `Change gross income` (`data-testid="change-gross-income"`).
3. `/salary` loads pre-populated with `450` and `Daily` selected, displaying a `Back` link to `/check-answers`.
4. Gareth changes the amount to `55,000`, selects `Yearly`, and clicks `Save and continue`.
5. **Climax:** The Application Layer evicts the stale `3.5` days value, detects complete `StatePension` state, and fast-forwards directly to `/check-answers`. The summary displays `£55,000 a year` (`.00` stripped) and omits the `Days worked a week` row.
6. Gareth clicks the service name in `govuk-service-navigation` to return to `/`, then clicks `Start now`.
7. The Web Service clears existing journey cookies so `/salary` loads empty; submitting proceeds linearly to `/state-pension` without skipping ahead.

**Failure branch (branch switch requiring sub-question):** If Gareth clicks `Change gross income` from a `Yearly` summary and switches to `Hourly`, the Web Service redirects to `/hours` (with `Back` pointing to `/salary`) before fast-forwarding to `/check-answers` once hours are submitted.

### Flow 3 — Direct invalid URL, disallowed HTTP method, tampered cookie, or server fault

Covers: GOV.UK error status pages (`REQ-17`), error filter bypass (`REQ-18`), disallowed method rejection (`REQ-19`), fail-closed cookie integrity (`REQ-23`, `INV-3`), navigation & titles (`REQ-27`, `REQ-28`), accessibility gate (`REQ-37`).

1. A user requests `/unknown-page`. The Web Service re-executes the error handler, bypasses `JourneyFilter` redirection, and returns HTTP `404` with the GOV.UK `"Page not found"` page, full service navigation, and compliant `<title>`.
2. A user with a tampered or expired journey cookie requests `/check-answers`. `CookieService` deletes the cookie and returns empty state; `JourneyFilter` redirects (`302`) to `/` or `/salary`.
3. A client sends `DELETE /salary`. `JourneyFilter` rejects the request before antiforgery with HTTP `405 Method Not Allowed`, header `Allow: GET, HEAD, POST`, and the GOV.UK `"There is a problem"` error page.
4. **Climax:** Every failure ends on a WCAG 2.2 AA compliant GOV.UK surface with a clear recovery link back to `/` and zero 0-byte responses or unhandled crashes.

## State Patterns

Behavioral state rules apply across every surface in the epic (pragmatic ASD-STE100).

| State | Affected surfaces | Behavioral rule |
| --- | --- | --- |
| **Cold load (no cookie)** | `/` | The Web Service renders the Start page with `Start now` anchor link and no `Back` link. |
| **Cold load (protected stage)** | `/days`, `/hours`, `/state-pension`, `/check-answers` | `JourneyFilter` detects missing prerequisite state and redirects (`302`) to the earliest incomplete required stage. |
| **Empty form load** | `/salary`, `/days`, `/hours`, `/state-pension` | The Web Service renders blank inputs, unchecked radios, no error summary, and `aria-describedby` pointing only to existing hints. |
| **Pre-populated load** | `/salary`, `/days`, `/hours`, `/state-pension` | The Web Service populates inputs and checked radios from typed `JourneyState` without trailing `.00` on whole numbers. |
| **Validation error (single or multiple fields)** | `/salary`, `/days`, `/hours`, `/state-pension` | The Web Service returns HTTP `200`, prefixes `<title>` with `"Error: "`, renders one `govuk-error-summary` above `<h1>`, highlights each invalid form group, preserves submitted raw input values, and shows at most one error per field (`REQ-01`–`REQ-05`, `REQ-07`). |
| **Loading / submitting** | All forms | Standard browser HTTP `POST` navigation handles submission; no client-side spinner or JS-only submission blocker runs. |
| **Stale / switched branch data** | `/salary` → `/check-answers` | Switching `Period` evicts incompatible `HowManyDaysWorked` or `HowManyHoursWorked` values before redirect (`REQ-20`). |
| **Tampered or expired cookie (>10 min idle or >60 min absolute)** | All journey pages | `CookieService` deletes the cookie fail-closed and returns empty state; `JourneyFilter` redirects protected stages to `/salary` or `/` (`INV-3`, `REQ-23`, `REQ-35`). |
| **Permission / disallowed method (`405`)** | All Razor Pages | `JourneyFilter` returns HTTP `405` with `Allow: GET, HEAD, POST` before antiforgery and renders the GOV.UK `405` page (`INV-5`, `REQ-19`). |
| **Bad request / antiforgery failure (`400`)** | All `POST` pages | The Web Service returns HTTP `400` and renders the GOV.UK `400` `"There is a problem"` page with a link to `/` (`REQ-17`, `REQ-18`). |
| **Not found (`404`) & server fault (`500`)** | Any unknown route or fault | The Web Service bypasses `JourneyFilter` and renders the branded GOV.UK `404` or `500` page with `Cache-Control: no-store` (`REQ-17`, `REQ-18`, `INV-5`). |
| **Offline / network drop** | All surfaces | Standard browser offline error applies; no offline queue or local storage cache stores plaintext financial input (`INV-5`). |
| **JavaScript disabled** | All surfaces | Every link, radio, form post, back link, error summary anchor, and `Start now` link operates without JavaScript (`INV-2`, `REQ-37`). |

### Keyframe storyboard — Question form validation cycle (`/salary`)

`K0 Initial load` → `K1 Invalid POST (HTTP 200)` → `K2 Focus & jump` → `K3 Corrected POST (HTTP 302)`

- **K0 Initial load:** `<title>` has no `Error:` prefix; no error summary renders; `#amount` has `aria-describedby="amount-hint"`; `#period` fieldset has no `aria-describedby`.
- **K1 Invalid POST (HTTP 200):** `<title>` becomes `Error: How much are you paid? - Estimate your Income Tax for the current year - GOV.UK`; `govuk-error-summary` renders above `<h1>`; GOV.UK Frontend JS moves keyboard focus to `.govuk-error-summary` while `<div role="alert">` announces the problem; `#amount` gains `govuk-input--error` and `aria-describedby="amount-hint amount-error"`; `#period` fieldset gains `aria-describedby="period-error"`; attempted raw string stays in `#amount`.
- **K2 Focus & jump:** Clicking an error summary link focuses `#amount` or `#period` and scrolls its label or legend into view (works natively via `#id` hash even with JS disabled).
- **K3 Corrected POST (HTTP 302):** Valid submission clears error state, updates encrypted `JourneyState`, evicts stale conditional stage, and redirects (`302`) to `/days`, `/hours`, `/state-pension`, or `/check-answers`.

## Component Patterns

Behavioral and structural markup contracts over GOV.UK Frontend v6.6.0 (`DESIGN.md` owns visual tokens).

### Shared shell (`_Layout.cshtml`, `_Head.cshtml`, `_Header.cshtml`)

| Element | Behavioral and markup contract | Covers REQ |
| --- | --- | --- |
| **HTML `<title>`** | `_Head.cshtml` renders `Estimate your Income Tax for the current year - GOV.UK` on `/`, `<Heading> - Estimate your Income Tax for the current year - GOV.UK` on all other valid pages, and prepends `Error: ` when `ModelState` contains any error. | `REQ-03`, `REQ-28` |
| **Open Graph image** | `_Head.cshtml` emits an absolute URL for `meta[property="og:image"]` (`https://<host>/assets/images/govuk-opengraph-image.png`) or omits the tag when no absolute host exists. | `REQ-30` |
| **Header + Service Navigation** | `_Header.cshtml` renders `<header class="govuk-template__header">` containing `<div class="govuk-header">` (without removed v5 `data-module="govuk-header"`) followed by `<section aria-label="Service information" class="govuk-service-navigation" data-module="govuk-service-navigation">` with service name link `Estimate your Income Tax for the current year` pointing to `/`. | `REQ-27`, `REQ-30` |
| **BeforeContent slot** | `_Layout.cshtml` renders `@await RenderSectionAsync("BeforeContent", required: false)` inside `.govuk-width-container` immediately before `<main class="govuk-main-wrapper" id="main-content">`. | `REQ-29` |
| **Grid column decoupling** | `_Layout.cshtml` omits `.govuk-grid-row` and `.govuk-grid-column-two-thirds`; each page wraps its body inside `<div class="govuk-grid-row"><div class="govuk-grid-column-two-thirds">`. | `REQ-30` |
| **Single script initialisation** | `_Layout.cshtml` removes the duplicate `<script type="module" src="/js/govuk-frontend.min.js">` tag, keeping one ES module initialisation (`initAll()`) plus a CSP `nonce` attribute hook on inline scripts. | `REQ-30`, `REQ-31` |

### Error summary & field-level validation markup

- **Error summary placement:** Render immediately above `<h1>` inside `.govuk-grid-column-two-thirds` whenever `!ModelState.IsValid`.
- **Error summary structure:** Outer `<div class="govuk-error-summary" data-module="govuk-error-summary" data-testid="error-summary">` wraps inner `<div role="alert">` containing `<h2 class="govuk-error-summary__title">There is a problem</h2>` and `<ul class="govuk-list govuk-error-summary__list">` ordered to match field DOM order (`#amount` before `#period`).
- **Error summary targets:** `#amount` (`/salary` amount), `#period` (`/salary` period), `#days-worked` (`/days`), `#hours-worked` (`/hours`), `#pensioner` (`/state-pension`).
- **Radio ID alignment (`REQ-05`):** First radio in every group omits the `-1` suffix (`id="period"`, then `period-2`..`period-6`; `id="pensioner"`, then `pensioner-2`), matching GOV.UK Frontend v6 `radios/template.njk`. Each `<label for="...">` matches its input `id`.
- **Inline error message:** Render `<p id="<field-id>-error" class="govuk-error-message"><span class="govuk-visually-hidden">Error:</span> <message></p>` directly after `.govuk-hint` (or after `<legend>` when no hint exists) and immediately before `.govuk-input__wrapper`, `<input>`, or `.govuk-radios`.
- **Error modifier classes:** Add `govuk-form-group--error` to `.govuk-form-group` and `govuk-input--error` to invalid text `<input>` elements.
- **Conditional `aria-describedby` ordering:** Output hint ID before error ID (`aria-describedby="amount-hint amount-error"`). Omit `<field-id>-error` when the field is valid. On radio groups with no hint, output `aria-describedby="<field-id>-error"` on `<fieldset class="govuk-fieldset">` only when invalid.

#### Reference GOV.UK Frontend v6.6.0 HTML contracts

Header and Service Navigation (`_Header.cshtml`):

```html
<header class="govuk-template__header">
  <div class="govuk-header">
    <div class="govuk-header__container govuk-width-container">
      <div class="govuk-header__logo">
        <a href="https://www.gov.uk/" class="govuk-header__homepage-link"><!-- GOV.UK crown SVG --></a>
      </div>
    </div>
  </div>
  <section aria-label="Service information" class="govuk-service-navigation" data-module="govuk-service-navigation" data-testid="service-navigation">
    <div class="govuk-width-container">
      <div class="govuk-service-navigation__container">
        <span class="govuk-service-navigation__service-name">
          <a href="/" class="govuk-service-navigation__link">Estimate your Income Tax for the current year</a>
        </span>
      </div>
    </div>
  </section>
</header>
```

Error summary and field error (`Salary.cshtml` example):

```html
<div class="govuk-error-summary" data-module="govuk-error-summary" data-testid="error-summary">
  <div role="alert">
    <h2 class="govuk-error-summary__title">There is a problem</h2>
    <div class="govuk-error-summary__body">
      <ul class="govuk-list govuk-error-summary__list">
        <li><a href="#amount">Enter your gross income</a></li>
        <li><a href="#period">Select how often you are paid this amount</a></li>
      </ul>
    </div>
  </div>
</div>

<div class="govuk-form-group govuk-form-group--error">
  <label class="govuk-label govuk-label--m" for="amount">Gross amount, in pounds</label>
  <div id="amount-hint" class="govuk-hint">This is the amount you are paid before any deductions are made.</div>
  <p id="amount-error" class="govuk-error-message">
    <span class="govuk-visually-hidden">Error:</span> Enter your gross income
  </p>
  <div class="govuk-input__wrapper">
    <div class="govuk-input__prefix" aria-hidden="true">£</div>
    <input class="govuk-input govuk-input--width-10 govuk-input--error" id="amount" data-testid="amount"
           aria-describedby="amount-hint amount-error" type="text" inputmode="decimal" spellcheck="false" />
  </div>
</div>
```

Start button anchor (`Index.cshtml`) and read-only optional summary row (`CheckAnswers.cshtml`):

```html
<a href="/start" role="button" draggable="false" class="govuk-button govuk-button--start"
   data-module="govuk-button" data-testid="button-start-now">
  Start now
  <svg class="govuk-button__start-icon" xmlns="http://www.w3.org/2000/svg" width="17.5" height="19"
       viewBox="0 0 33 40" aria-hidden="true" focusable="false">
    <path fill="currentColor" d="M0 0h13l20 20-20 20H0l20-20z"/>
  </svg>
</a>

<div class="govuk-summary-list__row govuk-summary-list__row--no-actions" data-testid="summary-row-tax-code">
  <dt class="govuk-summary-list__key">Tax code</dt>
  <dd class="govuk-summary-list__value">1257L</dd>
</div>
```

### Form controls and page-specific components

| Surface | Component contract | Covers REQ |
| --- | --- | --- |
| **Start page (`/`)** | Retain all four *Lorem ipsum* paragraphs untouched. Replace `<form method="post">` with `<a href="..." role="button" draggable="false" class="govuk-button govuk-button--start" data-module="govuk-button" data-testid="button-start-now">Start now ...</a>` whose GET target clears prior journey cookies and redirects to `/salary`. | `REQ-15`, `REQ-16` |
| **Salary (`/salary`)** | Upgrade `<h1>` to `govuk-heading-xl` (`How much are you paid?`). Keep `Amount` input at `govuk-input--width-10` with `£` `.govuk-input__prefix`, `type="text"`, `inputmode="decimal"`, `spellcheck="false"`, `id="amount"`, `data-testid="amount"`. Keep 6 stacked radios with first radio `id="period"`. | `REQ-05`, `REQ-06`, `REQ-30` |
| **Days worked (`/days`)** | Keep `<h1>` at `govuk-label--xl`. Set `<input>` to `govuk-input--width-3`, `type="text"`, `inputmode="decimal"`, `spellcheck="false"`, `id="days-worked"`, `data-testid="days-worked"`. | `REQ-10`, `REQ-11` |
| **Hours worked (`/hours`)** | Keep `<h1>` at `govuk-label--xl`. Set `<input>` to `govuk-input--width-4`, `type="text"`, `inputmode="decimal"`, `spellcheck="false"`, `id="hours-worked"`, `data-testid="hours-worked"`. | `REQ-09`, `REQ-11` |
| **State Pension (`/state-pension`)** | Keep `<h1>` inside `<legend class="govuk-fieldset__legend govuk-fieldset__legend--xl">`. Set first radio `id="pensioner"` (`Yes`) and second `id="pensioner-2"` (`No`). | `REQ-05` |
| **Check your answers (`/check-answers`)** | Remove `<form method="post">` and `"Calculate take-home pay"` button (`REQ-13`). Render section `<h2>` headings at `govuk-heading-m` (`Your income`, `Additional questions (optional)`). Retain all 5 optional summary rows with `govuk-summary-list__row--no-actions` and zero `<dd class="govuk-summary-list__actions">` or `href="#"` links (`REQ-14`). Add stable `data-testid` attributes to every summary row and Change link (`REQ-39`). | `REQ-13`, `REQ-14`, `REQ-30`, `REQ-39` |

### Stable `data-testid` inventory (zero CSS-class Playwright selectors)

| Surface | Element | `data-testid` |
| --- | --- | --- |
| Global layout | Service navigation bar | `service-navigation` |
| Question & Check pages | Back link | `back-link` |
| Question pages (error state) | Error summary container | `error-summary` |
| `/` | Start now anchor link | `button-start-now` |
| `/salary` | Gross amount input; Continue button | `amount`; `button` |
| `/days` | Days worked input; Continue button | `days-worked`; `button` |
| `/hours` | Hours worked input; Continue button | `hours-worked`; `button` |
| `/state-pension` | Continue button (radios located by accessible label `Yes` / `No`) | `button` |
| `/check-answers` (core rows) | Gross income, Days, Hours, State Pension rows | `summary-row-gross-income`, `summary-row-days-worked`, `summary-row-hours-worked`, `summary-row-state-pension` |
| `/check-answers` (core links) | Change links (also accessible by `Change <key>` link name) | `change-gross-income`, `change-days-worked`, `change-hours-worked`, `change-state-pension` |
| `/check-answers` (optional rows) | Tax code, Scottish Income Tax, Pension, Student loan, Postgraduate loan rows | `summary-row-tax-code`, `summary-row-scottish-income-tax`, `summary-row-pension-contributions`, `summary-row-student-loan`, `summary-row-postgraduate-loan` |

## Microcopy and Validation Copy

All UI copy uses plain British English following the [GOV.UK Style Guide](https://www.gov.uk/guidance/style-guide/a-to-z): sentence case, active instructions, no negative contractions (`do not` instead of `don’t`), and exact parity between error summary links and inline error messages.

### Page titles and headings

| Surface | Valid `<title>` | Error `<title>` | `<h1>` text |
| --- | --- | --- | --- |
| `/` | `Estimate your Income Tax for the current year - GOV.UK` | N/A | `Estimate your Income Tax for the current year` |
| `/salary` | `How much are you paid? - Estimate your Income Tax for the current year - GOV.UK` | `Error: How much are you paid? - Estimate your Income Tax for the current year - GOV.UK` | `How much are you paid?` |
| `/days` | `How many days a week do you usually work? - Estimate your Income Tax for the current year - GOV.UK` | `Error: How many days a week do you usually work? - Estimate your Income Tax for the current year - GOV.UK` | `How many days a week do you usually work?` |
| `/hours` | `How many hours a week do you usually work? - Estimate your Income Tax for the current year - GOV.UK` | `Error: How many hours a week do you usually work? - Estimate your Income Tax for the current year - GOV.UK` | `How many hours a week do you usually work?` |
| `/state-pension` | `Are you over the State Pension age? - Estimate your Income Tax for the current year - GOV.UK` | `Error: Are you over the State Pension age? - Estimate your Income Tax for the current year - GOV.UK` | `Are you over the State Pension age?` |
| `/check-answers` | `Check your answers - Estimate your Income Tax for the current year - GOV.UK` | N/A | `Check your answers` |
| `400` Bad Request | `There is a problem - Estimate your Income Tax for the current year - GOV.UK` | N/A | `There is a problem` |
| `404` Not Found | `Page not found - Estimate your Income Tax for the current year - GOV.UK` | N/A | `Page not found` |
| `405` Method Not Allowed | `There is a problem - Estimate your Income Tax for the current year - GOV.UK` | N/A | `There is a problem` |
| `500` Internal Server Error | `Sorry, there is a problem with the service - Estimate your Income Tax for the current year - GOV.UK` | N/A | `Sorry, there is a problem with the service` |

### Exact validation error messages (`REQ-04`, `REQ-07`)

Validation evaluates rules in precedence order **(1) Missing → (2) Non-numeric / malformed → (3) More than 2 decimal places → (4) Out of range**, emitting exactly one message per field. An optional leading minus sign (for example `-50`, `-2`) parses as a negative numeric value and routes to rule (4), whereas leading `+`, scientific notation (`1e2`), and misplaced commas (`1,2.5`) fail rule (2). The identical string renders in both `govuk-error-summary` and `govuk-error-message`.

| Page & field | Anchor | Failure condition | Exact British-English error message |
| --- | --- | --- | --- |
| `/salary` — `Amount` | `#amount` | Missing / blank / whitespace-only | `Enter your gross income` |
| `/salary` — `Amount` | `#amount` | Non-numeric or malformed (letters, symbols other than optional leading `£` and valid thousand commas, `1e2`, `+100`, `1,2.5`) | `Gross amount must be a number, like 35000 or 18.50` |
| `/salary` — `Amount` | `#amount` | More than 2 decimal places (e.g. `100.000`, `18.555`) | `Gross amount must have 2 decimal places or fewer, like 18.50` |
| `/salary` — `Amount` | `#amount` | Zero or negative (`<= 0`) | `Gross amount must be £0.01 or more` |
| `/salary` — `Amount` | `#amount` | Above maximum (`> 9,999,999.99`) | `Gross amount must be £9,999,999.99 or less` |
| `/salary` — `Period` | `#period` | Missing / unselected / disallowed value | `Select how often you are paid this amount` |
| `/days` — `DaysWorked` | `#days-worked` | Missing / blank / whitespace-only | `Enter how many days a week you usually work` |
| `/days` — `DaysWorked` | `#days-worked` | Non-numeric or malformed (`abc`, `1e1`, `+3`, `3,5`) | `Days worked a week must be a number, like 5 or 3.5` |
| `/days` — `DaysWorked` | `#days-worked` | More than 2 decimal places (e.g. `3.555`, `5.000`) | `Days worked a week must have 2 decimal places or fewer, like 3.5` |
| `/days` — `DaysWorked` | `#days-worked` | Out of range (`< 0.01` or `> 7`, including `0` and negatives) | `Days worked a week must be between 0.01 and 7` |
| `/hours` — `HoursWorked` | `#hours-worked` | Missing / blank / whitespace-only | `Enter how many hours a week you usually work` |
| `/hours` — `HoursWorked` | `#hours-worked` | Non-numeric or malformed (`abc`, `4e1`, `+40`, `37,5`) | `Hours worked a week must be a number, like 40 or 37.5` |
| `/hours` — `HoursWorked` | `#hours-worked` | More than 2 decimal places (e.g. `37.555`, `40.000`) | `Hours worked a week must have 2 decimal places or fewer, like 37.5` |
| `/hours` — `HoursWorked` | `#hours-worked` | Out of range (`< 0.01` or `> 168`, including `0` and negatives) | `Hours worked a week must be between 0.01 and 168` |
| `/state-pension` — `Pensioner` | `#pensioner` | Missing / unselected / invalid value | `Select yes if you are over the State Pension age` |

### Updated hints and Check your answers copy

- **`/salary` amount hint:** `This is the amount you are paid before any deductions are made.` (unchanged)
- **`/days` hint:** `If you do not know, an approximate number is fine. You can enter decimals, for example 3.5.`
- **`/hours` hint:** `If you do not know, an approximate number is fine. You can enter decimals, for example 37.5.`
- **`/check-answers` section headings:** `Your income` (`govuk-heading-m`) and `Additional questions (optional)` (`govuk-heading-m`).
- **`/check-answers` optional section lead-in:** `These optional details currently use default values.` (replaces the misleading prompt to answer optional questions while no actions exist).
- **`/check-answers` summary keys and visually hidden link suffixes:**
  - `Gross income` → `Change<span class="govuk-visually-hidden"> gross income</span>`
  - `Days worked a week` → `Change<span class="govuk-visually-hidden"> days worked a week</span>`
  - `Hours worked a week` → `Change<span class="govuk-visually-hidden"> hours worked a week</span>`
  - `Over State Pension age` → `Change<span class="govuk-visually-hidden"> whether you are over State Pension age</span>`
  - Optional rows (no actions): `Tax code` (`1257L`), `Scottish Income Tax` (`Not provided`), `Pension contributions` (`Not provided`), `Student loan` (`Not provided`), `Postgraduate loan` (`Not provided`).

### Error status page copy (`REQ-17`)

- **`404` — Page not found:**
  - `If you typed the web address, check it is correct.`
  - `If you pasted the web address, check you copied the entire address.`
  - `You can <a href="/" class="govuk-link">start again to estimate your Income Tax</a>.`
- **`500` — Sorry, there is a problem with the service:**
  - `Try again later.`
  - `We have not saved your answers. When the service is available, you will have to start again.`
  - `You can <a href="/" class="govuk-link">return to the start page</a>.`
- **`400` — There is a problem (bad request / antiforgery failure):**
  - `We could not process your request. This can happen if your page timed out, cookies are turned off, or a form was submitted incorrectly.`
  - `You can <a href="/" class="govuk-link">start again to estimate your Income Tax</a>.`
- **`405` — There is a problem (method not allowed):**
  - `This page does not support the request method that was used.`
  - `You can <a href="/" class="govuk-link">return to the start page</a>.`

### Copy Do / Don't

| Do | Don't |
| --- | --- |
| `"Enter your gross income"` | `"The Amount field is required."` |
| `"Gross amount must be a number, like 35000 or 18.50"` | `"The value 'abc' is not valid for Amount."` |
| `"Select yes if you are over the State Pension age"` | `"Please choose an option!"` |
| `"If you do not know, an approximate number is fine."` | `"If you don't know..."` |
| `"Your income"` and `"Tax code"` | `"Your Income"` and `"Tax Code"` |
| `"Change<span class=\"govuk-visually-hidden\"> gross income</span>"` | `"Change<span class=\"govuk-visually-hidden\"> Gross income</span>"` |

## Accessibility Floor

Opted-in binding standard: **WCAG 2.2 Level AA** (`INV-2`, `REQ-37`), verified automatically by `@axe-core/playwright` (`['wcag22aa', 'wcag21a', 'wcag21aa', 'wcag2a', 'wcag2aa', 'best-practice']`) across all eight Playwright projects (desktop + mobile, JavaScript enabled + disabled) on every valid page, every validation error state, and every error status page.

- **Landmarks:** Every page contains one `<header class="govuk-template__header">` (housing `.govuk-header` and `<section aria-label="Service information" class="govuk-service-navigation">`), one `<main id="main-content">` reached via `.govuk-skip-link`, and one `<footer class="govuk-template__footer">`.
- **Heading hierarchy:** Exactly one `<h1>` per page. No skipped heading levels (`<h1>` → `<h2>` only; error summary uses `<h2>` before `<h1>` per GOV.UK Design System convention, which Axe allows).
- **Focus management on error:** GOV.UK Frontend `govuk-error-summary` moves focus to `.govuk-error-summary` on load when JS runs; `<div role="alert">` announces the summary without racing focus. Every summary link targets the exact field or first radio `id` (`#amount`, `#period`, `#days-worked`, `#hours-worked`, `#pensioner`).
- **Screen-reader error announcements:** Every `.govuk-error-message` begins with `<span class="govuk-visually-hidden">Error:</span>` and connects to its `<input>` or `<fieldset>` via `aria-describedby` (hint ID first, error ID second).
- **Keyboard operation:** All controls operate via `Tab`, `Shift+Tab`, arrow keys (radios), `Enter`, and `Space` (including `Start now` `<a role="button" data-module="govuk-button">` when JS runs, and `Enter` when JS is off).
- **Contrast & targets:** All colours inherit verified GOV.UK Frontend v6.6.0 AA contrast pairs (`DESIGN.md`); radio and button hit targets exceed WCAG 2.2 AA `24x24px` minimum (`40x40px` radios and `>=40px` height buttons/inputs).

## Responsive and Platform

| Breakpoint | Layout behaviour |
| --- | --- |
| **Mobile (`320px` – `640px`)** | Single-column full-width layout; `.govuk-input__prefix` stacks above `<input>` below `320px`; `.govuk-button` expands to `100%` width; `.govuk-summary-list` stacks key, value, and action vertically; `inputmode="decimal"` opens the decimal keypad on iOS and Android. |
| **Tablet (`641px` – `768px`)** | `.govuk-grid-column-two-thirds` caps reading width; `.govuk-button` sizes to content; `.govuk-summary-list` displays as a 3-column table (`30%` / `50%` / `20%`) with `::after` spacer cell on `govuk-summary-list__row--no-actions`. |
| **Desktop (`>= 769px`)** | Content centres within `960px` `.govuk-width-container`; two-thirds column maintains optimal 65–75 character line length across forms, summaries, and error pages. |

**Browser & JS matrix:** Verified across all eight Playwright projects (Chromium, Firefox, WebKit, Mobile Chrome, Mobile Safari, with JavaScript enabled and disabled).

## GOV.UK Design System References

Every frontend decision in this epic aligns with the official GOV.UK Design System and GOV.UK Frontend v6.6.0:

| Component / pattern | Official documentation URL |
| --- | --- |
| Page template (`<title>`, `og:image`, `beforeContent`, script init) | https://design-system.service.gov.uk/styles/page-template/ |
| Layout & two-thirds grid | https://design-system.service.gov.uk/styles/layout/ |
| Headings & type scale | https://design-system.service.gov.uk/styles/headings/ and https://design-system.service.gov.uk/styles/type-scale/ |
| Colour & spacing | https://design-system.service.gov.uk/styles/colour/ and https://design-system.service.gov.uk/styles/spacing/ |
| GOV.UK Header (v6 without `data-module="govuk-header"`) | https://design-system.service.gov.uk/components/header/ |
| Service navigation | https://design-system.service.gov.uk/components/service-navigation/ |
| Skip link & Footer | https://design-system.service.gov.uk/components/skip-link/ and https://design-system.service.gov.uk/components/footer/ |
| Back link | https://design-system.service.gov.uk/components/back-link/ |
| Button & Start button | https://design-system.service.gov.uk/components/button/ |
| Text input (fixed widths, prefix, `inputmode="decimal"`) | https://design-system.service.gov.uk/components/text-input/ |
| Radios & Fieldset | https://design-system.service.gov.uk/components/radios/ and https://design-system.service.gov.uk/components/fieldset/ |
| Error summary | https://design-system.service.gov.uk/components/error-summary/ |
| Error message | https://design-system.service.gov.uk/components/error-message/ |
| Summary list (`--no-actions`, hidden text) | https://design-system.service.gov.uk/components/summary-list/ |
| Start using a service pattern | https://design-system.service.gov.uk/patterns/start-using-a-service/ |
| Question pages & Validation patterns | https://design-system.service.gov.uk/patterns/question-pages/ and https://design-system.service.gov.uk/patterns/validation/ |
| Check answers pattern | https://design-system.service.gov.uk/patterns/check-answers/ |
| Page not found (`404`) pattern | https://design-system.service.gov.uk/patterns/page-not-found-pages/ |
| Problem with the service (`500`) pattern | https://design-system.service.gov.uk/patterns/problem-with-the-service-pages/ |
| GOV.UK Frontend v6 documentation | https://frontend.design-system.service.gov.uk/ |
| GOV.UK Style Guide (British English, sentence case, contractions) | https://www.gov.uk/guidance/style-guide/a-to-z |
