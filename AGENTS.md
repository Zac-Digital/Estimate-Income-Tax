<!-- bmad:context -->
<!-- Verified 2026-12-20 against 8232558. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Estimate-Income-Tax

Web application simulating the GOV.UK Estimate Income Tax service, built with .NET 10 Razor Pages, GOV.UK Frontend, xUnit, and Playwright. Planning and test artefacts live in `_bmad/output/`; general repo guides live in `README.md` and `CONTRIBUTING.md`.

## Policy

- Use British English in all code, comments, UI text, documentation, and replies.
- Keep every change and pull request small, limited to one task, and free of unrelated refactors, formatting changes, or extra layers; split large tasks into separate pull requests.
- Write commit messages in Conventional Commits format; keep the human user as primary commit author and append `Co-authored-by: zac-digital-agent[bot] <371227129+zac-digital-agent[bot]@users.noreply.github.com>` to agent-created commits unless asked otherwise.
- Use the repository's GitHub App bot identity rather than a personal account when opening or updating a pull request autonomously, where configured.
- Never edit generated static assets in `src/IncomeTax.Presentation.Web/wwwroot/` directly — edit `src/IncomeTax.Presentation.Web.Node/` and run `npm run build` (`wwwroot/` is gitignored and wiped on every build).
- Justify every frontend change against GOV.UK Design System and GOV.UK Frontend guidance and include documentation links in the pull request.
- Omit code comments unless necessary; when required, explain why a rule or temporary fix applies rather than what the code does.
- Update documentation when behaviour, architecture, workflows, or standards change; keep repository docs (such as `README.md` and `CONTRIBUTING.md`, excluding BMad artefacts in `_bmad/output/` and operational pointers in `AGENTS.md`) short, general, in plain British English following ASD-STE100, and free of volatile details (file lists, ports, version numbers, class names).
- Follow current security and WCAG accessibility standards; review changes independently, find root causes on test failures, and verify all relevant unit, functional, and static checks pass before pushing.

## Where things are

- Editing `src/`? Read `src/AGENTS.md` first — layer boundaries, .NET rules, and GOV.UK presentation standards.
- Editing `test/`? Read `test/AGENTS.md` first — unit, mutation, Playwright, and WCAG test rules.
- Editing `.github/`? Read `.github/AGENTS.md` first — workflow permissions, pinning, and zizmor rules.
- Solution and central build/package config: `IncomeTax.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.config/dotnet-tools.json`.
- App startup and middleware: `src/IncomeTax.Presentation.Web/Program.cs`; frontend build: `src/IncomeTax.Presentation.Web.Node/esbuild.config.js`; functional test harness: `test/IncomeTax.Presentation.Web.Functional/playwright.config.ts`.
- Planning and BMad outputs: `_bmad/output/`.

## Running and verifying

- Required runtimes: `.NET 10.0` (`Directory.Build.props`), `Node.js >= 24` (`src/IncomeTax.Presentation.Web.Node/package.json`; CI uses Node 26), and Docker for functional tests.
- Frontend assets (required before native `dotnet run`): run `npm ci --ignore-scripts && npm run build` inside `src/IncomeTax.Presentation.Web.Node/`.
- Unit tests and C# style/build checks: run `dotnet test --configuration Release` from the repository root (build outputs go to `artifacts/`, not per-project `bin/`/`obj/`).
- Mutation tests: run `dotnet tool restore` then `dotnet tool run dotnet-stryker -- --configuration Release -f .github/stryker-mutator-config.json -O StrykerOutput --skip-version-check` (break threshold 40%, low 60%, high 80%).
- Functional and accessibility tests: run `npm ci --ignore-scripts && npx playwright install` once, then `npm test` inside `test/IncomeTax.Presentation.Web.Functional/` with Docker running. Playwright builds an isolated Docker Compose stack per checkout across 8 browser/device projects; filter with `npm test -- --project "Google Chrome"` while iterating, then run the full matrix before pushing.
- Workflow static analysis: CI runs `zizmor` with `--persona auditor` and online audits against `.github/` (configured by `.github/zizmor.yml`). SonarCloud analysis runs in CI only (`SONAR_TOKEN`).

## Conventions that differ from defaults

- Enforce layered clean architecture: outer layers depend only on inner layers towards `IncomeTax.Domain`; keep business rules and journey validation in `IncomeTax.Application`, never in Razor Pages.
- Install npm packages with `npm ci --ignore-scripts` to match container and CI supply-chain settings.
- Keep `en-GB` localisation and ICU data intact (`Program.cs` and `Dockerfile` `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`).

<!-- /bmad:context -->
