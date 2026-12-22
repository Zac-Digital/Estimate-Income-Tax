---
id: 3
type: story
title: "HTTP, cookie, Data Protection, and container security hardening"
parent: epic-journey-hardening-and-govuk-compliance
covers: [REQ-31, REQ-32, REQ-33, REQ-34, REQ-35, REQ-36, REQ-40]
okrs: [OKR-3]
invariants: [INV-2, INV-3, INV-4, INV-5]
context:
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md
  - _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md
after: [2]
refined: true
hitl: false
risk: medium
---

# HTTP, cookie, Data Protection, and container security hardening

## Description

The Web Service and Container Stack enforce nonce-based CSP, security headers, no-store dynamic caching, 16 KB payload caps, scoped ingress proxy trust, `__Host-` cookies, HTTPS redirection with 365-day HSTS, a 60-minute absolute cookie lifetime, and hardened non-root container defaults. Automated unit and 8-project Playwright functional tests verify every security header, cookie attribute, and payload limit.

## Requirements

- **REQ-31 — Nonce-based CSP and security headers:** The Web Service shall send nonce-based `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, `X-Frame-Options`, and `Cache-Control: no-store` headers.
- **REQ-32 — Request body and form limits:** IF a request exceeds 16 KB or 16 form fields of 256 bytes, THEN the Web Service shall reject the payload.
- **REQ-33 — Scoped proxy trust and host cookies:** WHILE running outside Development, the Web Service shall trust only the scoped ingress proxy subnet and enforce `__Host-` journey cookies.
- **REQ-34 — HTTPS redirection and HSTS:** WHILE running outside Development, the Web Service shall redirect HTTP requests to HTTPS and send 365-day HSTS headers with `includeSubDomains`.
- **REQ-35 — Cookie lifetime and Data Protection:** The Cookie Service shall enforce a 10-minute idle timeout, a 60-minute absolute lifetime, a stable application name, and per-deployment `ModuleVersionId` invalidation.
- **REQ-36 — Hardened container and proxy stack:** The Container Stack shall run Caddy non-root on `127.0.0.1` with dropped Linux capabilities, `no-new-privileges`, stripped server headers, and pinned Alpine packages.
- **REQ-40 (OKR-3) — Security posture verification:** The Functional Test Suite shall assert security headers, `no-store` caching, and payload limit rejection across all eight browser projects.

## Invariants & Boundaries

- Binding invariants: `INV-2` (Accessible GOV.UK output), `INV-3` (Fail-closed cookie integrity), `INV-4` (Per-deployment cookie invalidation), `INV-5` (No plaintext financial caching)
- Must not change: Retain `ModuleVersionId` in the Data Protection purpose string, do not introduce external Redis or cloud KMS key stores or public `AddRateLimiter` middleware, and preserve `MapStaticAssets()` caching for static CSS, JS, fonts, and images.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-31 | Request any dynamic page or error status page | Response includes fresh per-request nonce in `Content-Security-Policy` matching inline scripts, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` (single header), `Referrer-Policy: no-referrer`, restrictive `Permissions-Policy`, and `Cache-Control: no-store`; static assets retain cache headers | Presentation unit tests (`SecurityHeadersMiddleware`) + Playwright 8-project suite |
| REQ-32 | POST >16 KB body or form value >256 bytes or >16 fields | Rejected with `413` at Caddy/Kestrel or `400` GOV.UK error page without echoing oversized input | Playwright functional tests |
| REQ-33, REQ-34 | Run non-Development Docker Compose stack with HTTPS ingress and `Hsts__IncludeLoopback=true` | Only scoped `/28` proxy subnet trusted; cookies use `__Host-` prefix with `HttpOnly`, `Secure`, `Path=/`, and no `Domain`; HTTP redirects `308` to HTTPS; `Strict-Transport-Security` sends `max-age=31536000; includeSubDomains` | Unit tests + Docker Compose Playwright suite |
| REQ-35 | Advance fake clock past 10-min idle or 60-min absolute cap despite sliding reads; inspect Data Protection setup | Cookie expires fail-closed at 10 min idle or 60 min absolute; `SetApplicationName("IncomeTax")` configured; `ModuleVersionId` retained in protector purpose | xUnit (`CookieService` tests) |
| REQ-36 | Build and start `compose.yaml` + `Dockerfile` + `Caddyfile` | Caddy runs as non-root `65532:65532` on `127.0.0.1:${INGRESS_PORT}:8443`; both containers run `read_only`, `cap_drop: [ALL]`, `no-new-privileges`, and memory/PID caps; `Server` header absent; Alpine `icu` packages pinned | Docker Compose stack startup + Playwright |
| REQ-40 (OKR-3) | Execute full 8-project Playwright functional suite against hardened Docker stack | All security header, `no-store`, payload limit, cookie attribute, and `wcag22aa` assertions pass across all 8 browser projects | Playwright 8-project suite |

Verify: Start the hardened Docker Compose stack and run `dotnet test` plus the 8-project Playwright functional suite verifying nonce CSP, security headers, `Cache-Control: no-store`, 16 KB and 256-byte rejections, `__Host-` cookies, and 365-day HSTS.

## References

- parent — _bmad/output/epic-journey-hardening-and-govuk-compliance/epic-journey-hardening-and-govuk-compliance.md, Requirements
- prd — _bmad/output/epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance/prd-epic-journey-hardening-and-govuk-compliance.md#requirements, Security and container hardening
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/DESIGN.md, GOV.UK Frontend v6.6.0 Design Contract
- design — _bmad/output/epic-journey-hardening-and-govuk-compliance/ux-epic-journey-hardening-and-govuk-compliance/EXPERIENCE.md#component-patterns, Component Patterns (CSP nonce hook)
- architecture — _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md#invariants-and-decisions, AD-6, AD-7, AD-8, AD-9, AD-10, and AD-11
- architecture — _bmad/output/epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance/arch-epic-journey-hardening-and-govuk-compliance.md#data-schema-and-migrations, Encrypted cookie payload and attributes

## Notes

- Decision (2026-12-22): Removed `405` method rejection assertions from `REQ-40` following the owner decision to drop `REQ-19` in Story 2 (PR `#215`).
