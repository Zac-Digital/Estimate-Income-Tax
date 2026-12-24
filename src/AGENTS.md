<!-- bmad:context -->
<!-- Verified 2026-12-20 against 8232558. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Source Code Instructions

Applies when changing application source code or frontend build files under `src/`.

## Policy

- `IncomeTax.Domain`: keep shared models, enums, and constants here; never add project references to other layers (its `Microsoft.AspNetCore.App` framework reference is intentional for `CookieBuilder`).
- `IncomeTax.Application`: keep business logic, journey rules, and cookie services here; depend only on `IncomeTax.Domain` and minimum required platform types.
- `IncomeTax.Presentation.Web`: keep Razor Pages, UI templates, and page filters here; put business logic and journey checks in `IncomeTax.Application`.
- `IncomeTax.Presentation.Web.Node`: keep frontend asset build scripts and package configuration here; rebuild static assets after any frontend package change and never edit `wwwroot/` manually.
- Omit code from coverage with `[ExcludeFromCodeCoverage]` only for simple startup or framework wrappers, and always include a `Justification`.

## Conventions that differ from defaults

- Seal `public` classes by default (`sealed`) unless inheritance is required (`internal` classes, file-scoped namespaces, explicit types instead of `var`, and primary constructors are enforced at build time by `.editorconfig`).
- Format currency and numbers to UK (`en-GB`) locale standards.
- Follow GOV.UK Design System patterns, GOV.UK Frontend markup, and WCAG accessibility standards; justify every frontend change with documentation links in the pull request.
- Keep Razor Page handlers simple and validate inputs with framework validation attributes.
- Control journey step navigation through central filters (`JourneyFilter`) and application validators (`OnGetJourneyValidator`, `OnPostJourneyValidator`), and store journey state via `CookieService`.
- Add semantic labels and stable test attributes to interactive elements rather than relying on styling hooks.

<!-- /bmad:context -->
