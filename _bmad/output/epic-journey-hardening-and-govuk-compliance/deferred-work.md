## Deferred from: code review of story-accessible-validation-fractional-inputs-and-gov-uk-navigatio-plan (2026-12-21)

- Pre-existing `POST /check-answers` without an `OnPost()` handler renders blank summary values and omits `BackLinkStage` (`src/IncomeTax.Presentation.Web/Pages/CheckAnswers.cshtml:18`, `CheckAnswers.cshtml.cs:25`) — explicitly owned by Story 2 (`REQ-13`, remove `CheckAnswers` form).
- `src/AGENTS.md:21` still instructs validating inputs with framework validation attributes even though Story 1 moved form parsing/validation to `JourneyInputParser` (`INV-1`) — refresh via `bmad-project-context`.
