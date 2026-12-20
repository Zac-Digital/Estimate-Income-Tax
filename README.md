# Estimate Income Tax

[![Functional Testing](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/functional-testing.yml/badge.svg?branch=main)](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/functional-testing.yml)
[![Mutation Testing](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/stryker-mutator.yml/badge.svg?branch=main)](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/stryker-mutator.yml)
[![Unit Testing](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/unit-testing.yml/badge.svg?branch=main)](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/unit-testing.yml)
[![SonarQube](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/sonarqube.yml/badge.svg?branch=main)](https://github.com/Zac-Digital/Estimate-Income-Tax/actions/workflows/sonarqube.yml)

---

[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=zac-digital_estimate-income-tax&metric=alert_status&token=5e1e0f2ab367009b48459ac021f3730c36fb713b)](https://sonarcloud.io/summary/new_code?id=zac-digital_estimate-income-tax)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=zac-digital_estimate-income-tax&metric=coverage&token=5e1e0f2ab367009b48459ac021f3730c36fb713b)](https://sonarcloud.io/summary/new_code?id=zac-digital_estimate-income-tax)

---

This repository contains a web application that simulates the [GOV.UK Estimate Income Tax service](https://www.gov.uk/estimate-income-tax).

The application uses .NET, [GOV.UK Frontend](https://github.com/alphagov/govuk-frontend), and the [GOV.UK Design System](https://design-system.service.gov.uk/).

## Architecture

The codebase uses a layered clean architecture with source and test directories.

### Source

- **Domain layer**: Contains shared models and constants. It does not depend on other layers.
- **Application layer**: Contains business logic, journey rules, and session services. It depends on the domain layer.
- **Presentation layer**: Contains the web interface, request filters, and static assets. It depends on the application and domain layers.
- **Frontend build project**: Builds stylesheets and copies the GOV.UK Frontend assets into the web project.

### Tests

- **Unit tests**: Test application and domain logic separately with xUnit.
- **Functional tests**: Test full user journeys and accessibility on different browsers and devices with Playwright.

## Build and Run

### Native

1. Install the .NET SDK and Node.js.
2. Build the frontend assets.
3. Run the web project from the repository root with the .NET CLI or a code editor.
4. Open the local address that the console output shows.

### Containers

1. Install Docker.
2. Run Docker Compose from the repository root to start the web application and the reverse proxy.
3. Open the local HTTPS address that Docker Compose sets.

### Frontend Assets

Git does not store the built static assets. Build them before you run the web project natively, and again when you change stylesheets or frontend packages.

1. Open the directory for the frontend build project.
2. Install the Node.js packages.
3. Run the frontend build script.

## Run Tests

### Unit Tests

Run the .NET test command from the repository root.

### Functional Tests

Functional tests need Node.js and Docker. Playwright starts and stops an isolated container stack automatically for each checkout.

1. Open the directory for the functional test project.
2. Install the Node.js packages and the Playwright browsers.
3. Run the Playwright tests.

## Contribute

Read [CONTRIBUTING.md](CONTRIBUTING.md) before you make changes.

## Licence

This project uses the MIT License. See [LICENSE](LICENSE).
