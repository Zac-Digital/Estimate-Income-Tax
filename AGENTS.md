# Agent Instructions

Follow these rules for the repository. Read [README.md](README.md), [CONTRIBUTING.md](CONTRIBUTING.md), and any `AGENTS.md` file in the directory where you work. Use British English in all output.

## Scope and Pull Requests

- Keep every change and pull request small, simple, limited to one task, and easy for a human to check.
- Make one change for each task or pull request.
- Do not add separate structure changes, extra changes, or unnecessary layers.
- If a task becomes large, split it into smaller, separate changes.
- Keep the human user as the primary Git commit author, and append `Co-authored-by: zac-digital-agent[bot] <371227129+zac-digital-agent[bot]@users.noreply.github.com>` to agent-created commits unless asked otherwise.
- Use the repository's GitHub App bot identity rather than a personal account when an agent opens or updates a pull request autonomously, where that integration is configured.

## Architecture

- Follow the layered clean architecture: domain, application, presentation, and frontend build.
- Make outer layers depend only on inner layers towards the domain layer.
- Put business rules and journey validation in the application layer, not in web pages.
- Do not change built static assets manually. Change the frontend source files and build them again with the frontend build project.
- Keep .NET package versions in the central package file. Do not set them in separate project files.

## Code Quality and Comments

- Follow the current style and standards in each project.
- Write clear, simple code that is easy to read.
- Do not add code comments unless they are necessary.
- When a comment is necessary, describe why a rule or temporary fix applies.

## Documentation

- Add or update documentation when you change behaviour, architecture, workflows, or standards.
- Keep documentation short, general, and in plain British English.
- Follow ASD-STE100 standards.
- Do not include details that change often, for example exact file lists, ports, version numbers, or class names.

## Checks

- Review your changes independently before you push code.
- Run all unit tests, functional tests, and static checks before you push code. Make sure that all tests and checks pass.
- If a test fails, find the real cause and fix the problem.
- Write tests that check real behaviour so mutation tests and static analysis checks pass.
- Make sure your changes follow the current security and accessibility standards.
