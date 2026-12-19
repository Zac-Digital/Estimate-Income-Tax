# CI and Automation Instructions

Follow these rules when you change workflows, actions, or automation files.

## Security

- Set empty top-level permissions and give each job only the minimum permissions that it needs.
- Lock third-party actions to full commit SHAs and lock container images to exact digests.
- Do not save git credentials on checkout unless a job must push commits.
- Make sure all workflow files pass static analysis checks.

## Reliable Workflows and Maintenance

- Set concurrency groups so repeated workflow runs cancel previous jobs.
- Limit workflow triggers to the paths that affect each check.
- Use local composite actions for shared setup steps.
- Group automatic dependency updates for all package managers.
- Build and commit the static web assets again when frontend build packages change.

## Scope and Documentation

- Keep workflow changes small, simple, limited to one task, and easy for a human to check.
- Do not add comments unless they are necessary.
- Add or update documentation when CI checks or developer workflows change.
