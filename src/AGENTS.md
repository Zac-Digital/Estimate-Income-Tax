# Source Code Instructions

Follow these rules when you change application source code or frontend build files.

## Layer Boundaries

- **Domain**: Keep shared models, enums, and constants in this layer. Do not add references to other layers or external frameworks.
- **Application**: Keep business logic, journey rules, and session services in this layer. Depend only on the domain layer and the minimum platform types that are necessary.
- **Presentation**: Keep Razor Pages, user interface templates, and page filters in this layer. Put business logic and journey checks in the application layer.
- **Frontend build**: Keep stylesheet sources and asset build scripts in this project. Build the static assets again after a style or frontend package change. Do not change built static assets manually.

## .NET Standards

- Use file-scoped namespaces, nullable reference types, and implicit usings.
- Use primary constructors and `sealed` classes unless inheritance is necessary.
- Use explicit variable types instead of `var`.
- Use central files for package versions and build output settings.
- Use UK locale standards for currency and number formats.
- Omit code from test coverage only for simple startup or framework wrappers, and include a clear reason.

## Web Presentation Standards

- Follow the patterns and markup of the GOV.UK Design System, and follow WCAG accessibility standards.
- Check frontend changes against the GOV.UK Design System and GOV.UK Frontend documentation. Justify each frontend change against that guidance, and include links to the relevant documentation in the pull request.
- Keep page handlers simple. Use framework validation attributes to check input.
- Control navigation between journey steps with central filters and application validators.
- Read and write user journey state with the session service.
- Add semantic labels and stable test attributes to interactive elements for functional tests.

## Scope and Comments

- Keep changes small, simple, limited to one task, and easy for a human to check.
- Do not add code comments unless they are necessary.
- Add or update documentation when source architecture or behaviour changes.
