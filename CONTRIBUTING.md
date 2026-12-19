# Contribute

Follow these rules when you make changes to this repository. Also read any `AGENTS.md` file in the directory where you work.

## Pull Requests and Scope

- Keep every change and pull request small, simple, limited to one task, and easy for a human to check.
- Limit each pull request to one change.
- Split large changes into smaller, separate pull requests.
- Do not include separate structure changes, format changes, and feature changes in one pull request.

## Architecture

- Follow the layered clean architecture of the repository.
- Do not let the domain layer depend on other layers.
- Put business logic, journey rules, and session services in the application layer.
- Keep web pages simple. Put flow logic in central filters and validators.
- Do not change built static assets manually. Change the source files in the frontend build project and run the build.
- Keep .NET package versions in one central file. Do not set package versions in separate project files.

## Code Style and Comments

- Use British English in all code, comments, user interface text, and documentation.
- Follow the current code style and standards in the codebase.
- Write clear, simple code that is easy to read without comments.
- Do not add code comments unless they are necessary.
- If a comment is necessary, describe why the rule applies. Do not repeat what the code does.

## Tests and Quality Checks

- Add or update unit tests when you change business logic.
- Write unit tests for what the code must do, not for how the code does it.
- Write exact assertions so unit tests detect faults and pass mutation tests.
- Add or update functional and accessibility tests when you change web pages or user journeys.
- Follow the GOV.UK Design System and WCAG accessibility standards for user interface changes.
- Make sure all unit tests, functional tests, and static analysis checks pass before you open a pull request.

## Commits

- Write commit messages in the Conventional Commits format.
- Keep each commit message short, clear, and accurate.

## Documentation

- Add or update documentation when you change architecture, behaviour, standards, or workflows.
- Keep all documentation short, general, and in plain British English.
- Follow ASD-STE100 rules in documentation.
- Do not include details that change often and become incorrect when code changes.
