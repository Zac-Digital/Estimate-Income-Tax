# Test Instructions

Follow these rules when you add or change tests.

## Unit Tests

- Write unit tests for what the code must do, not for how the code does it.
- Test application and domain logic separately.
- Use test doubles for HTTP and session types.
- Name test methods clearly to show the tested method, the condition, and the correct result.
- Use parameterised tests for input sets and single-case tests for separate cases.
- Check exact results and limit cases so tests detect faults during mutation tests.

## Functional and Accessibility Tests

- Test full user journeys on desktop, mobile, and tablet devices.
- Include automatic WCAG checks for every page that users see.
- Find page elements with accessible labels or specific test attributes. Do not depend on CSS or layout selectors that break easily.
- Run functional tests on the container application stack.
- Group multi-step journeys into clear test steps.

## Scope and Maintenance

- Keep test changes small, simple, limited to one task, and easy for a human to check.
- Do not add comments unless they are necessary.
- Update tests when behaviour, validation rules, or user journeys change.
- Add or update documentation when test structure or test workflows change.
