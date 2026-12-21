---
name: Estimate your Income Tax — GOV.UK Frontend v6.6.0 Design Contract
description: Standalone UI-system-inheritance visual contract over GOV.UK Frontend v6.6.0 for the Estimate your Income Tax journey hardening epic.
status: final
updated: "2026-12-21"
sources:
  - ../epic-journey-hardening-and-govuk-compliance.md
  - ../prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - ../audit-findings.md
colors:
  brand: '#1d70b8'
  text: '#0b0c0c'
  secondary-text: '#484949'
  inverse-text: '#ffffff'
  body-background: '#ffffff'
  template-background: '#f4f8fb'
  surface-background: '#f4f8fb'
  surface-border: '#8eb8dc'
  border: '#cecece'
  input-border: '#0b0c0c'
  input-prefix-background: '#f3f3f3'
  focus: '#ffdd00'
  focus-text: '#0b0c0c'
  error: '#ca3535'
  button-primary: '#0f7a52'
  button-primary-hover: '#0b5c3e'
  button-primary-shadow: '#083d29'
  link: '#1a65a6'
  link-hover: '#0f385c'
  link-visited: '#54319f'
  link-active: '#0b0c0c'
typography:
  heading-xl:
    fontFamily: '"GDS Transport", arial, sans-serif'
    fontSize: 48px
    fontWeight: '700'
    lineHeight: '1.04'
    note: 'Mobile 32px / 35px; tablet and desktop 48px / 50px (govuk-heading-xl, govuk-label--xl, govuk-fieldset__legend--xl)'
  heading-l:
    fontFamily: '"GDS Transport", arial, sans-serif'
    fontSize: 36px
    fontWeight: '700'
    lineHeight: '1.11'
    note: 'Mobile 27px / 30px; tablet and desktop 36px / 40px (govuk-heading-l)'
  heading-m:
    fontFamily: '"GDS Transport", arial, sans-serif'
    fontSize: 24px
    fontWeight: '700'
    lineHeight: '1.25'
    note: 'Mobile 21px / 25px; tablet and desktop 24px / 30px (govuk-heading-m, govuk-label--m, govuk-fieldset__legend--m)'
  body:
    fontFamily: '"GDS Transport", arial, sans-serif'
    fontSize: 19px
    fontWeight: '400'
    lineHeight: '1.32'
    note: '19px / 25px across all viewports (govuk-body, govuk-hint, govuk-error-message, govuk-input)'
  caption-s:
    fontFamily: '"GDS Transport", arial, sans-serif'
    fontSize: 16px
    fontWeight: '400'
    lineHeight: '1.25'
    note: '16px / 20px across all viewports (govuk-back-link, govuk-footer)'
rounded:
  DEFAULT: 0px
  full: 9999px
spacing:
  '0': 0px
  '1': 5px
  '2': 10px
  '3': 15px
  '4': 20px
  '5': 25px
  '6': 30px
  '7': 40px
  '8': 50px
  '9': 60px
  container-max: 960px
  grid-gutter: 30px
components:
  header:
    background: '{colors.brand}'
    foreground: '{colors.inverse-text}'
    note: 'GOV.UK Frontend v6.6.0 govuk-header inside header.govuk-template__header without removed v5 data-module="govuk-header"'
  service-navigation:
    background: '{colors.surface-background}'
    border: '{colors.surface-border}'
    foreground: '{colors.text}'
    link: '{colors.link}'
    note: 'GOV.UK Frontend v6.6.0 govuk-service-navigation landmark section below govuk-header'
  button-primary:
    background: '{colors.button-primary}'
    hover: '{colors.button-primary-hover}'
    shadow: '{colors.button-primary-shadow}'
    foreground: '{colors.inverse-text}'
    radius: '{rounded.DEFAULT}'
    focus-background: '{colors.focus}'
    focus-foreground: '{colors.focus-text}'
  error-summary:
    border: '{colors.error}'
    background: '{colors.body-background}'
    heading: '{colors.text}'
    link: '{colors.error}'
    radius: '{rounded.DEFAULT}'
  text-input:
    border: '{colors.input-border}'
    error-border: '{colors.error}'
    prefix-background: '{colors.input-prefix-background}'
    foreground: '{colors.text}'
    radius: '{rounded.DEFAULT}'
    focus: '{colors.focus}'
  radios:
    border: '{colors.input-border}'
    radius: '{rounded.full}'
    focus: '{colors.focus}'
  summary-list:
    border: '{colors.border}'
    foreground: '{colors.text}'
    link: '{colors.link}'
    gutter: '{spacing.4}'
---

## Brand & Style

Estimate your Income Tax is a UK government web service built directly on **GOV.UK Frontend v6.6.0** (`@use "govuk" as *;` in `src/IncomeTax.Presentation.Web.Node/application.scss`) with zero bespoke visual styling overrides. Every colour, typeface, spacing step, focus ring, and component anatomy inherits verbatim from the official [GOV.UK Design System](https://design-system.service.gov.uk/).

This standalone `DESIGN.md` exists because no parent `ux-system` `DESIGN.md` is present in the repository. It locks the exact GOV.UK Frontend v6.6.0 tokens in force for this epic and defines zero custom CSS extensions; all visual corrections happen through compliant GOV.UK Frontend v6.6.0 HTML classes and attributes.

## Colors

All colours inherit directly from GOV.UK Frontend v6.6.0 functional colours ([GOV.UK Colour](https://design-system.service.gov.uk/styles/colour/)). Light mode only; forced-colours / high-contrast mode is preserved via GOV.UK Frontend CSS custom properties.

- **Brand blue (`{colors.brand}` `#1d70b8`)** — GOV.UK header bar, browser `theme-color`, and Safari mask icon.
- **Text black (`{colors.text}` `#0b0c0c`)** — Headings, body copy, labels, legends, summary keys, and form borders (`{colors.input-border}`).
- **Secondary grey (`{colors.secondary-text}` `#484949`)** — Hint text (`.govuk-hint`) at >= 7:1 contrast on `{colors.body-background}`.
- **Surface tint (`{colors.surface-background}` `#f4f8fb` with `{colors.surface-border}` `#8eb8dc`)** — Service navigation bar and template/footer background.
- **Error red (`{colors.error}` `#ca3535`)** — Error summary border and links, field left-border accent (`.govuk-form-group--error`), inline error text (`.govuk-error-message`), and invalid input border (`.govuk-input--error`). Meets WCAG 2.2 AA (>= 4.5:1) against `{colors.body-background}`.
- **Primary action green (`{colors.button-primary}` `#0f7a52`)** — `Start now` and `Save and continue` buttons, with `{colors.button-primary-hover}` hover and `{colors.button-primary-shadow}` bottom edge shadow.
- **Focus yellow (`{colors.focus}` `#ffdd00` with `{colors.focus-text}` `#0b0c0c`)** — Universal keyboard focus highlight across links, buttons, inputs, radios, skip link, and error summary container.
- **Links (`{colors.link}` `#1a65a6`, hover `{colors.link-hover}` `#0f385c`, visited `{colors.link-visited}` `#54319f`, active `{colors.link-active}` `#0b0c0c`)** — Inline links, `Change` links, and service navigation links.

## Typography

All type inherits GOV.UK Frontend v6.6.0 **GDS Transport** (`"GDS Transport", arial, sans-serif`) and responsive type scale ([GOV.UK Type scale](https://design-system.service.gov.uk/styles/type-scale/), [GOV.UK Headings](https://design-system.service.gov.uk/styles/headings/)).

- **Page `<h1>` (`{typography.heading-xl}`)** — Every page uses the `xl` heading scale (`govuk-heading-xl`, `govuk-label--xl`, or `govuk-fieldset__legend--xl`), including `/salary` (upgraded from `govuk-heading-l`) and all error pages (`REQ-30`).
- **Section `<h2>` and multi-question field labels (`{typography.heading-m}`)** — Section headings on `/check-answers` (`govuk-heading-m`) and field labels/legends on `/salary` (`govuk-label--m`, `govuk-fieldset__legend--m`).
- **Body, hints, errors, and inputs (`{typography.body}`)** — Fixed 19px / 25px across mobile, tablet, and desktop.
- **Navigation chrome (`{typography.caption-s}`)** — 16px / 20px for `.govuk-back-link` and `.govuk-footer`.
- **Casing rule:** Sentence case for all headings, labels, legends, summary keys, and visually hidden action suffixes; capitalise only proper nouns (`Income Tax`, `State Pension`, `Scottish Income Tax`, `GOV.UK`).

## Layout & Spacing

Inherits the GOV.UK 5px spacing scale (`{spacing.0}` to `{spacing.9}`), maximum container width `{spacing.container-max}` (`960px`), and `{spacing.grid-gutter}` (`30px`) grid gutter ([GOV.UK Layout](https://design-system.service.gov.uk/styles/layout/), [GOV.UK Spacing](https://design-system.service.gov.uk/styles/spacing/)).

- **Breakpoints:** Mobile `< 641px` (min `320px`), Tablet `>= 641px`, Desktop `>= 769px`.
- **Page grid decoupling (`REQ-30`):** `_Layout.cshtml` renders `<div class="govuk-width-container">`, an optional `BeforeContent` section (for `.govuk-back-link`), and `<main class="govuk-main-wrapper" id="main-content">` without hardcoding `.govuk-grid-row` / `.govuk-grid-column-two-thirds`. Each Razor Page declares its own `.govuk-grid-row` and `.govuk-grid-column-two-thirds` column so error pages, start pages, and question pages control width cleanly.

## Elevation & Depth

Flat surface architecture with zero drop shadows on cards, panels, or form groups. The sole depth cue is the 2px solid bottom shadow (`{colors.button-primary-shadow}`) on `.govuk-button` indicating tactile press affordance.

## Shapes

Sharp square corners (`{rounded.DEFAULT}` `0px`) across all buttons, text inputs, prefixes, error summary boxes, and focus outlines. Circular geometry (`{rounded.full}` `9999px`) appears exclusively on radio control rings (`.govuk-radios__input`).

## Components

Every component inherits its CSS verbatim from GOV.UK Frontend v6.6.0. No custom SCSS rules are added to `application.scss`.

- **Header (`{components.header}`)** — Brand bar (`{colors.brand}`) with GOV.UK crown logotype linking to `https://www.gov.uk/`. Omits the deprecated v5 `data-module="govuk-header"` attribute ([GOV.UK Header](https://design-system.service.gov.uk/components/header/)).
- **Service navigation (`{components.service-navigation}`)** — Full-width `{colors.surface-background}` bar with `{colors.surface-border}` bottom rule directly below `.govuk-header` inside `<header class="govuk-template__header">`, displaying the service name link to `/` ([GOV.UK Service navigation](https://design-system.service.gov.uk/components/service-navigation/)).
- **Back link** — Placed in the layout `BeforeContent` slot above `<main>`, styled with `.govuk-back-link` ([GOV.UK Back link](https://design-system.service.gov.uk/components/back-link/)).
- **Primary & Start buttons (`{components.button-primary}`)** — `Start now` uses `<a role="button" draggable="false" class="govuk-button govuk-button--start" data-module="govuk-button">`; form submissions use `<button type="submit" class="govuk-button" data-module="govuk-button">` ([GOV.UK Button](https://design-system.service.gov.uk/components/button/)).
- **Error summary (`{components.error-summary}`)** — 5px `{colors.error}` border wrapping an inner `<div role="alert">`, placed above `<h1>` inside `.govuk-grid-column-two-thirds` ([GOV.UK Error summary](https://design-system.service.gov.uk/components/error-summary/)).
- **Text inputs (`{components.text-input}`)** — Fixed-width classes sized to expected values: `govuk-input--width-10` with `£` prefix on `/salary`, `govuk-input--width-3` (`3.75em`) on `/days`, and `govuk-input--width-4` (`4.5em`) on `/hours`. Error state adds `govuk-form-group--error` and `govuk-input--error` ([GOV.UK Text input](https://design-system.service.gov.uk/components/text-input/)).
- **Radios (`{components.radios}`)** — Standard stacked vertical radios (`.govuk-radios`) inside `.govuk-fieldset`. First input ID omits `-1` (`#period`, `#pensioner`) to match error summary anchors ([GOV.UK Radios](https://design-system.service.gov.uk/components/radios/)).
- **Summary list (`{components.summary-list}`)** — Standard 3-column table layout on tablet/desktop (`30%` key, `50%` value, `20%` actions) stacking on mobile; rows without actions use `govuk-summary-list__row--no-actions` ([GOV.UK Summary list](https://design-system.service.gov.uk/components/summary-list/)).

## Do's and Don'ts

| Do | Don't |
| --- | --- |
| Inherit all visual tokens from GOV.UK Frontend v6.6.0 (`application.scss`) | Add custom CSS overrides, colours, rounded corners, or shadow styles |
| Use `govuk-heading-xl` / `govuk-label--xl` / `govuk-fieldset__legend--xl` on every page `<h1>` | Mix `govuk-heading-l` on `/salary` with `xl` headings on other pages |
| Size numeric inputs proportionally (`width-10` salary, `width-3` days, `width-4` hours) | Reuse `govuk-input--width-10` on short 3–6 character day and hour inputs |
| Use `govuk-summary-list__row--no-actions` on the five optional Check your answers rows | Render dead `href="#"` links or wrap read-only summaries in `<form method="post">` |
| Use sentence case in headings, summary keys, and visually hidden action text | Use Title Case (`Your Income`, `Tax Code`, `Days Worked Per Week`) |
| Keep `{colors.focus}` yellow focus indicators unobstructed on every interactive control | Suppress focus rings or hide skip links |
