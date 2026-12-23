---
title: 'HTTP, cookie, Data Protection, and container security hardening'
type: feature
ticket: 3
created: '2026-12-22'
status: built
baseline_revision: 'c103d193cde3ad1a0dbf5406ca0b7ad7e82f0a7c'
route: full
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran:
  - quick
review_loop_iteration: 0
followup_review_recommended: true
context:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-31, REQ-32, REQ-33, REQ-34, REQ-35, REQ-36, REQ-40, INV-2, INV-3, INV-4, INV-5, OKR-3

**Problem:** The web app and container stack lack nonce CSP, core HTTP security headers, universal dynamic `no-store` caching, 16 KB/256-byte limits, a 60-minute absolute cookie cap, `__Host-` cookies, scoped proxy trust, HTTPS redirection with 365-day HSTS, and hardened non-root container defaults.

**Approach:** Add `SecurityHeadersMiddleware`, testable security configurators, 60-minute absolute cookie expiry, and hardened container/Caddy manifests, then verify everything with xUnit, Stryker, and the 8-project Docker Playwright suite.

## Boundaries & Constraints

**Always:**
- `INV-2`: All rendered HTML pages (valid, validation error, error status) pass `@axe-core/playwright` `wcag22aa` across all 8 browser projects.
- `INV-3`: Tampered, malformed, or idle/absolute-expired journey cookies are deleted fail-closed and return `JourneyState.Empty`.
- `INV-4`: `CookieService.ProtectorPurpose` retains `ModuleVersionId`.
- `INV-5`: Dynamic pages, redirects, and error responses send `Cache-Control: no-store`; `MapStaticAssets()` caching for static CSS, JS, fonts, images, and manifest stays intact.

**Never:**
- No external Redis/KMS key stores, `AddRateLimiter`, or new NuGet/npm packages.
- Never edit generated `src/IncomeTax.Presentation.Web/wwwroot/` directly.
- Never add custom `405 Method Not Allowed` guarding or assertions (dropped in PR `#215`).
- Do not touch tax calculation or optional question journeys (`OQ-3`).

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| REQ-31 | Dynamic & error HTML | `GET /`, `/salary`, `/does-not-exist`, `/error/500` | Fresh 128-bit CSP nonce on both inline `<script>` tags, `X-Content-Type-Options: nosniff`, single `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, restrictive `Permissions-Policy`, `Cache-Control: no-store`; `upgrade-insecure-requests` outside Dev | Stamped in `OnStarting` to survive `Response.Clear()` |
| REQ-31, INV-5 | Static assets | `GET /css/application.css`, `/js/govuk-frontend.min.js` | Security headers present; `MapStaticAssets()` cache headers preserved without `no-store` | `304 Not Modified` keeps static caching |
| REQ-32 | Oversized payload/form | `POST` >16 KB body, >256 B value, or >16 fields | `413` from Caddy/Kestrel (>16 KB); `400` GOV.UK error page for form limit without echoing oversized input | Catch `InvalidDataException` (`!HasStarted`) -> `400` re-execution |
| REQ-33 | Proxy trust & `__Host-` | Non-Dev request via `/28` ingress vs untrusted IP | Only `/28` subnet trusted (`KnownProxies`/`KnownIPNetworks` cleared first); `__Host-IncomeTax.Journey` & `__Host-IncomeTax.Antiforgery` (`HttpOnly`, `Secure`, `Path=/`, no `Domain`) | Untrusted `X-Forwarded-Proto: https` ignored -> `308` redirect |
| REQ-34 | HTTPS redirect & HSTS | Non-Dev HTTP vs HTTPS (`Hsts:IncludeLoopback=true` in Playwright) | HTTP -> `308` to `https://` port 443; HTTPS sends `Strict-Transport-Security: max-age=31536000; includeSubDomains` (no `preload`); loopback excluded by default | Dev skips HSTS and HTTPS redirect |
| REQ-35, INV-3 | Cookie timeouts & DP | Clock past 10m idle or 60m absolute despite sliding reads/saves | Fail-closed delete + `JourneyState.Empty`; `SetApplicationName("IncomeTax")`; optional `DataProtection:KeysPath` | `AbsoluteTimeout <= 0` or `< IdleTimeout` throws `ArgumentOutOfRangeException` |
| REQ-36 | Container stack | `docker compose up --build` | Caddy `65532:65532` on `127.0.0.1:${INGRESS_PORT}:8443`; both containers `read_only`, `cap_drop: [ALL]`, `no-new-privileges`, mem/PID caps, RAM `tmpfs`; no `Server` header; Alpine `icu~78.1` pinned | Fails fast on non-root/tmpfs misconfig |

</frozen-after-approval>

## Code Map

- `src/IncomeTax.Domain/Cookies/CookieServiceOptions.cs` -- Holds `IdleTimeout` and `Cookie`; add `AbsoluteTimeout`.
- `src/IncomeTax.Application/Cookies/CookieService.cs` -- Encrypted cookie store (`ModuleVersionId` purpose, sliding idle); lacks `AbsoluteTimeout` and `DeleteCookie` header stripping.
- `src/IncomeTax.Presentation.Web/Middleware/SecurityHeadersMiddleware.cs` -- New middleware for CSP nonce, security headers, and dynamic `no-store`.
- `src/IncomeTax.Presentation.Web/Configuration/SecurityOptionsConfigurator.cs` -- New internal static configurator for proxy, HSTS, HTTPS redirect, form, antiforgery, and cookie options.
- `src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml` -- Two inline `<script>` tags (lines 5, 20) needing CSP `nonce`.
- `src/IncomeTax.Presentation.Web/Program.cs` -- Startup/pipeline wiring; keep `[ExcludeFromCodeCoverage]`, add Kestrel caps, Data Protection name/KeysPath, security configurators, middleware, and `InvalidDataException` -> `400`.
- `Dockerfile`, `Caddyfile`, `compose.yaml` -- Base image uses Alpine `78.1-r0` ICU (`app` uid `1654`); Caddy `v2.11.9` uses `XDG_DATA_HOME=/data` and `XDG_CONFIG_HOME=/config`.
- `test/IncomeTax.Application.Unit/` & `test/IncomeTax.Presentation.Web.Unit/` -- Four existing helpers construct `CookieServiceOptions` (`CookieServiceTests`, `OnGetJourneyValidatorTests`, `OnPostJourneyValidatorTests`, `TestCookieServiceFactory`).
- `test/IncomeTax.Presentation.Web.Functional/` -- `playwright.config.ts`, `global-teardown.ts`, `tests/journey-guards.spec.ts` (currently hardcodes `.IncomeTax.Journey` on lines 52, 58, 69), plus new `tests/security.spec.ts`.

## Tasks & Acceptance

**Execution:**
- [x] `src/IncomeTax.Domain/Cookies/CookieServiceOptions.cs` -- Add `TimeSpan AbsoluteTimeout { get; set; }` -- Supports 60m hard cap (`REQ-35`).
- [x] `src/IncomeTax.Application/Cookies/CookieService.cs` -- Add `AbsoluteExpiresAtUtc` to payload, validate `AbsoluteTimeout`, clamp idle to absolute, preserve `_absoluteExpiresAtUtc` across `SaveState`/`UpdateState`, strip own `Set-Cookie` in `DeleteCookie` -- Enforces `REQ-35`, `INV-3`, `INV-4`.
- [x] `src/IncomeTax.Presentation.Web/Middleware/SecurityHeadersMiddleware.cs` -- Implement per-request 128-bit nonce (`GetCspNonce`), CSP, security headers, and dynamic `Cache-Control: no-store` in `OnStarting` -- Enforces `REQ-31`, `INV-5`.
- [x] `src/IncomeTax.Presentation.Web/Configuration/SecurityOptionsConfigurator.cs` -- Implement testable configurators for `ForwardedHeaders`, HSTS, HTTPS redirect, `FormOptions`, antiforgery (`SuppressXFrameOptionsHeader = true`, `__Host-`), and `CookieServiceOptions` (`__Host-`, 10m/60m) -- Covers `REQ-32`–`REQ-35`.
- [x] `src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml` -- Add `nonce` attribute to both inline `<script>` tags -- Enables strict nonce CSP (`REQ-31`, `INV-2`).
- [x] `src/IncomeTax.Presentation.Web/Program.cs` -- Configure Kestrel (`AddServerHeader = false`, 16 KB body/headers, 4 KB line, 60s/15s timeouts), Data Protection `SetApplicationName("IncomeTax")` + optional `KeysPath`, configurators, `SecurityHeadersMiddleware`, `UseHttpsRedirection`, and `InvalidDataException` -> `400` -- Wires `REQ-31`–`REQ-35`.
- [x] `Dockerfile`, `Caddyfile`, `compose.yaml` -- Pin `icu-libs~78.1 icu-data-full~78.1`; harden Caddy non-root `65532:65532` on `:8443` with 16 KB limits/timeouts/`-Server`; harden `compose.yaml` with `/28` bridge, `127.0.0.1` bind, `read_only`, `cap_drop: [ALL]`, `no-new-privileges`, mem/PID caps, and `tmpfs` -- Completes `REQ-32`, `REQ-33`, `REQ-36`.
- [x] `test/IncomeTax.Application.Unit/` & `test/IncomeTax.Presentation.Web.Unit/` -- Set `AbsoluteTimeout` in existing test helpers; add tests for absolute cookie expiry, `SecurityHeadersMiddleware`, and `SecurityOptionsConfigurator` (exercising real `ForwardedHeadersMiddleware`, `HttpsRedirectionMiddleware`, `HstsMiddleware`) -- Proves matrix cases and keeps Stryker >= 80%.
- [x] `test/IncomeTax.Presentation.Web.Functional/` -- Export hashed `INGRESS_SUBNET` and `HSTS_INCLUDE_LOOPBACK: 'true'` in `playwright.config.ts`/`global-teardown.ts`; update `journey-guards.spec.ts` to `__Host-IncomeTax.Journey`; add `tests/security.spec.ts` -- Proves `REQ-40`, `OKR-3`, `INV-2`.

**Acceptance Criteria:**
- REQ-40 (OKR-3, INV-2): WHEN the full 8-project Playwright suite runs against the hardened Docker Compose stack, all security header, fresh CSP nonce, `no-store` vs static caching, 16 KB/256 B/>16-field rejection, `__Host-` cookie, 365-day HSTS, absent `Server` header, and `wcag22aa` checks shall pass.
- REQ-35 (INV-4): WHEN `dotnet test --configuration Release` and Stryker run, `CookieService`, `SecurityHeadersMiddleware`, and `SecurityOptionsConfigurator` tests shall pass with `ModuleVersionId` retained and mutation score >= 80% on `IncomeTax.Application`.

## Implementation Notes

- Added `InternalsVisibleTo` for `IncomeTax.Presentation.Web.Unit` in `src/IncomeTax.Presentation.Web/IncomeTax.Presentation.Web.csproj` so `internal static SecurityOptionsConfigurator` is unit-tested directly without widening public API surface.
- Placed `app.UseHsts()` inside `app.UseStatusCodePagesWithReExecute("/error/{0}")` so `Strict-Transport-Security` is re-applied during error re-execution after `context.Response.Clear()`.
- In `Program.cs`, cleared `IFormFeature` to `FormCollection.Empty` during error re-execution, eagerly invoked `ReadFormAsync` on non-re-executed form requests inside the `try` block so `FormOptions` violations throw `InvalidDataException` even when antiforgery tokens arrive via the `RequestVerificationToken` header, and caught `BadHttpRequestException` alongside `InvalidDataException` so Kestrel's 16 KB cap returns `413` instead of `500`.

- Switched the runtime stage in `Dockerfile` to `mcr.microsoft.com/dotnet/aspnet:10.0-alpine-extra@sha256:84b15b63c7852525262cc51a5bdd03739fb255c55e42107d8cc314740a83b36a` (user-approved) so `icu-libs` and `icu-data-full` are baked into the digest-pinned base image and managed automatically by Dependabot without `RUN apk add`.

## Plan Change Log

## Review Triage Log

### 2026-12-23 — Review pass
- verdicts: 2 findings — high 0, medium 2, low 0, false 0, maybe-false 0
- findings:
  - `[medium]` `[patch]` `src/IncomeTax.Presentation.Web/Program.cs` (`UseHsts()` before `UseStatusCodePagesWithReExecute`) cleared `Strict-Transport-Security` when `catch (InvalidDataException)` called `context.Response.Clear()` (`REQ-34`) — Verified on a .NET 10 Kestrel pipeline (`HSTS=False` after `Response.Clear()`). Patched by moving `app.UseHsts()` directly after `app.UseStatusCodePagesWithReExecute("/error/{0}")`, eagerly calling `ReadFormAsync` on non-re-executed form requests inside the `try` block, and adding a Playwright test in `test/IncomeTax.Presentation.Web.Functional/tests/security.spec.ts` submitting an oversized form value with the `RequestVerificationToken` header.
  - `[medium]` `[patch]` `src/IncomeTax.Presentation.Web/Program.cs` did not catch Kestrel's `BadHttpRequestException` (`413`) from `MaxRequestBodySize`, causing direct Kestrel >16 KB requests to fall through to `UseExceptionHandler("/error/500")` and return `500` (`REQ-32`) — Verified on a .NET 10 Kestrel pipeline (`TEST1_17KB_STATUS=500`). Patched by catching `BadHttpRequestException` when `!context.Response.HasStarted`, clearing the response, and setting `context.Response.StatusCode = exception.StatusCode` so `/error/413` re-executes with `413` and HSTS.

## Design Notes

- **CSP policy:** `default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; script-src 'self' 'nonce-{nonce}'; style-src 'self'; img-src 'self'; font-src 'self'; manifest-src 'self'` (+ `; upgrade-insecure-requests` outside Development).
- **Permissions-Policy:** `accelerometer=(), autoplay=(), camera=(), display-capture=(), encrypted-media=(), fullscreen=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), midi=(), payment=(), picture-in-picture=(), publickey-credentials-get=(), screen-wake-lock=(), usb=(), web-share=()`.
- **Dynamic `no-store` rule:** Stamp `Cache-Control: no-store` in `OnStarting` when `StatusCode >= 400`, `(StatusCode is >= 300 and < 400 && StatusCode != 304)`, or `ContentType` starts with `text/html`; leave static asset `200`/`304` responses untouched.
- **Form limits -> `400`:** Register a thin middleware after `UseStatusCodePagesWithReExecute("/error/{0}")` catching `InvalidDataException` when `!HasStarted` to clear headers and set `StatusCode = 400` so `StatusCodePages` re-executes `/error/400`.
- **Cookie absolute lifetime:** `SaveState` loads any existing incoming cookie first so active sessions keep `_absoluteExpiresAtUtc`; expired or cleared sessions start fresh `now + AbsoluteTimeout`. Clamp `IdleExpiresAtUtc` to `AbsoluteExpiresAtUtc`.
- **Playwright subnet:** `subnetIndex = CHECKOUT_HASH.readUInt16BE(2) % 4096` -> `172.30.${Math.floor(subnetIndex / 16)}.${(subnetIndex % 16) * 16}/28`.

## Verification

**Commands:**
- `dotnet test --configuration Release` -- expected: all unit tests pass with zero warnings or style errors.
- `dotnet tool restore && dotnet tool run dotnet-stryker -- --configuration Release -f .github/stryker-mutator-config.json -O StrykerOutput --skip-version-check` -- expected: >= 80% on `IncomeTax.Application`, above break threshold overall.
- `npm test` (in `test/IncomeTax.Presentation.Web.Functional/` with Docker running) -- expected: all 8 browser projects pass including `security.spec.ts`, `journey-guards.spec.ts`, and `accessibility.spec.ts`.

## Auto Run Result

Status: built

- **Summary of implemented change:** Hardened HTTP security headers and per-request 128-bit nonce CSP with universal dynamic `Cache-Control: no-store`, enforced 16 KB request/header and 256-byte/16-field form limits, scoped reverse-proxy trust to the `/28` ingress subnet, enabled 308 HTTPS redirection and 365-day HSTS, added a 60-minute absolute cookie timeout and `__Host-` cookie prefixes with explicit Data Protection application naming and optional `KeysPath`, hardened `Dockerfile`, `Caddyfile`, and `compose.yaml` (non-root Caddy `65532:65532`, `read_only`, `cap_drop: [ALL]`, `no-new-privileges`, memory/PID limits, RAM `tmpfs`, pinned Alpine ICU `~78.1`), and added full unit and 8-project Playwright coverage.
- **Files changed:**
  - `src/IncomeTax.Domain/Cookies/CookieServiceOptions.cs` — Added `AbsoluteTimeout` property.
  - `src/IncomeTax.Application/Cookies/CookieService.cs` — Enforced 60-minute `AbsoluteTimeout` alongside sliding `IdleTimeout`, clamped idle expiry to absolute expiry, preserved absolute expiry across writes, and deduplicated `Set-Cookie` in `DeleteCookie` while retaining `ModuleVersionId`.
  - `src/IncomeTax.Presentation.Web/Middleware/SecurityHeadersMiddleware.cs` — Added per-request 128-bit Base64Url CSP nonce (`GetCspNonce`), strict CSP, core security headers, and dynamic `Cache-Control: no-store` in `OnStarting` while preserving static asset caching.
  - `src/IncomeTax.Presentation.Web/Configuration/SecurityOptionsConfigurator.cs` — Added internal testable configurators for `ForwardedHeaders`, HSTS, HTTPS redirection, `FormOptions`, antiforgery, and cookie options.
  - `src/IncomeTax.Presentation.Web/IncomeTax.Presentation.Web.csproj` — Added `InternalsVisibleTo` for `IncomeTax.Presentation.Web.Unit`.
  - `src/IncomeTax.Presentation.Web/Pages/Shared/_Layout.cshtml` — Added CSP `nonce` attribute to both inline `<script>` tags.
  - `src/IncomeTax.Presentation.Web/Program.cs` — Configured Kestrel caps/timeouts and `-Server`, Data Protection `SetApplicationName("IncomeTax")` + optional `KeysPath`, security configurators, `SecurityHeadersMiddleware`, `UseHttpsRedirection`, `UseHsts` inside `UseStatusCodePagesWithReExecute`, eager form-limit enforcement, and `InvalidDataException`/`BadHttpRequestException` error handling.
  - `Dockerfile` — Switched runtime image to digest-pinned `mcr.microsoft.com/dotnet/aspnet:10.0-alpine-extra` (bundling `icu-libs` and `icu-data-full`) and removed `RUN apk add`.
  - `Caddyfile` — Hardened non-root `:8443` listener with 16 KiB body/header caps, proxy timeouts, and `-Server` on normal and error responses.
  - `compose.yaml` — Hardened both services (`read_only`, `cap_drop: [ALL]`, `no-new-privileges`, mem/PID limits, RAM `tmpfs`), non-root Caddy `65532:65532` bound to `127.0.0.1`, and `/28` bridge network.
  - `test/IncomeTax.Application.Unit/Cookies/CookieServiceTests.cs`, `OnGetJourneyValidatorTests.cs`, `OnPostJourneyValidatorTests.cs`, `test/IncomeTax.Presentation.Web.Unit/TestCookieServiceFactory.cs` — Set `AbsoluteTimeout` in helpers and added absolute expiry, clamping, and `Clear` deduplication tests.
  - `test/IncomeTax.Presentation.Web.Unit/Middleware/SecurityHeadersMiddlewareTests.cs` & `Configuration/SecurityOptionsConfiguratorTests.cs` — Added unit tests for nonce CSP, `no-store` vs static caching, proxy subnet trust, `308` redirect, HSTS, form caps, and `__Host-` cookies.
  - `test/IncomeTax.Presentation.Web.Functional/playwright.config.ts`, `global-teardown.ts`, `tests/journey-guards.spec.ts`, `tests/security.spec.ts` — Exported deterministic `/28` `INGRESS_SUBNET` and `HSTS_INCLUDE_LOOPBACK: 'true'`, updated cookie assertions to `__Host-IncomeTax.Journey`, and added end-to-end security verification tests.
- **Review findings breakdown:**
  - Patches applied: 2 (`medium: 2`, `high: 0`, `low: 0`) — moved `app.UseHsts()` inside `UseStatusCodePagesWithReExecute` with eager `ReadFormAsync` and a header-token functional test (`REQ-34`), and added `BadHttpRequestException` handling so direct Kestrel >16 KB payloads return `413` instead of `500` (`REQ-32`).
  - Items deferred: 0.
  - Rejected findings: 0.
- **Follow-up review recommendation:** `true` (patched counts by verdict: high 0, medium 2, low 0). Specific unverified risk: eager `ReadFormAsync` in `Program.cs` runs before `UseRouting()` on any non-re-executed request carrying a form `Content-Type` header, and Kestrel's direct `BadHttpRequestException` -> `413` path in `Program.cs` (`[ExcludeFromCodeCoverage]`, shielded by Caddy's 16 KiB cap in Compose) was verified via a standalone .NET 10 Kestrel probe rather than an automated direct-to-Kestrel integration test.
- **Verification performed:**
  - `dotnet test --configuration Release`: passed — 256/256 tests (`IncomeTax.Application.Unit`: 127, `IncomeTax.Presentation.Web.Unit`: 129), 0 warnings, 0 errors.
  - `dotnet tool restore && dotnet tool run dotnet-stryker -- --configuration Release -f .github/stryker-mutator-config.json -O StrykerOutput --skip-version-check`: passed — 98.63% overall (287 killed, 4 survived, 0 timeout, 0 errors; `CookieService`: 96.49%, `SecurityOptionsConfigurator`: 100%, `SecurityHeadersMiddleware`: 94.29%).
  - `npm test` in `test/IncomeTax.Presentation.Web.Functional/`: passed — 504/504 across all 8 browser/device projects against the hardened Docker Compose stack (including `security.spec.ts`, `journey-guards.spec.ts`, and `wcag22aa` `accessibility.spec.ts`).
- **Residual risks:** None blocking; see the specific unverified risk noted under follow-up review recommendation above.
