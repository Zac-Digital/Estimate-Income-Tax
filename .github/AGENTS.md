<!-- bmad:context -->
<!-- Verified 2026-12-20 against 8232558. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## CI and Automation Instructions

Applies when changing GitHub Actions workflows, local composite actions, Dependabot config, or CI tooling under `.github/`.

## Policy

- Declare empty top-level `permissions: { }` on every workflow and grant each job only the minimum permissions it requires.
- Pin every third-party action to a full 40-character commit SHA and every container image to an exact `@sha256:` digest.
- Set `persist-credentials: false` on `actions/checkout` unless a job explicitly pushes commits.
- Ensure all workflow and action files pass `zizmor --persona auditor` static analysis (`.github/zizmor.yml`).

## Conventions that differ from defaults

- Configure `concurrency` groups with `cancel-in-progress: true` so repeated runs supersede stale jobs.
- Limit workflow triggers with `paths` filters to the files that affect each check.
- Put shared setup steps in local composite actions under `.github/actions/` rather than duplicating steps across workflows.
- Group automatic dependency updates in `.github/dependabot.yml` across all package managers.

<!-- /bmad:context -->
