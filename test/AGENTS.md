<!-- bmad:context -->
<!-- Verified 2026-12-20 against 8232558. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Test Instructions

Applies when adding or changing unit, functional, or accessibility tests under `test/`.

## Policy

- Update tests whenever behaviour, validation rules, or user journeys change.
- Run functional tests against the container application stack (`test/IncomeTax.Presentation.Web.Functional/`), never against a bare mock server.
- Include automatic WCAG checks (`@axe-core/playwright`) for every visible page using the `wcag22aa` tag set defined in `accessibility.spec.ts`.

## Conventions that differ from defaults

- Unit tests (`test/IncomeTax.Application.Unit/`): test observable behaviour rather than implementation details, keeping Domain and Application tests separate.
- Use in-memory `DefaultHttpContext`, `EphemeralDataProtectionProvider`, and hand-written `TimeProvider` fakes rather than live runtime state or third-party mocking libraries.
- Name unit test methods clearly to show tested method, condition, and expected result.
- Use parameterised tests (`[Theory]`) for input sets and `[Fact]` for single cases, with exact and boundary assertions strong enough to kill Stryker mutations.
- Functional tests (`test/IncomeTax.Presentation.Web.Functional/`): cover full user journeys across desktop, mobile, and tablet device projects, grouping multi-step journeys into clear `test.step` blocks.
- Locate elements with accessible labels or dedicated test attributes; never depend on brittle CSS or layout selectors.

<!-- /bmad:context -->
