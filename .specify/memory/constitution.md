<!--
Sync Impact Report
- Version change: uninitialized -> 1.0.0 (initial constitution)
- Modified principles: template placeholders -> I. Clean Architecture Boundaries; II. Dependency Direction; III. Stable API Contracts; IV. Automated Business-Rule Tests; V. SOLID and Clean Code
- Added sections: API and Quality Constraints; Development Workflow
- Removed sections: none
- Follow-up TODOs: confirm the original ratification date
-->
# FinanceNow Constitution

## Core Principles

### I. Clean Architecture Boundaries
The API MUST route endpoint operations through the Application layer. Endpoints MUST NOT access the database context directly. The Domain layer MUST NOT depend on the API, Application, or Infrastructure layers. These boundaries keep business behavior independent from HTTP and persistence details.

### II. Dependency Direction
The Application layer MUST NOT depend on outer layers or concrete Infrastructure implementations. It MUST depend on abstractions for capabilities provided by outer layers. Infrastructure MUST implement and register those abstractions at the composition boundary. This keeps application policy independent from implementation details.

### III. Stable API Contracts
The API MUST NOT expose database entities in requests or responses; it MUST use API contracts such as request and response DTOs. Every response MUST use the HTTP status code appropriate to the outcome. Validation failures MUST return HTTP 400 with a ProblemDetails response. Other failures and successful operations MUST use status codes that accurately represent their result.

### IV. Automated Business-Rule Tests
Every business rule MUST be covered by automated tests. Tests MUST exercise the rule's expected outcomes, including relevant boundary and failure cases, so changes that break the rule are detected before release.

### V. SOLID and Clean Code
The application as a whole MUST follow SOLID principles, Clean Architecture, and Clean Code practices. Implementations MUST keep responsibilities clear, dependencies explicit, and complexity justified. Reviews and automated checks MUST assess compliance with these principles.

## API and Quality Constraints

- Validation errors MUST use HTTP 400 and the ProblemDetails response format.
- API endpoints MUST delegate application operations to the Application layer and MUST NOT use the database context directly.
- Persistence entities MUST remain internal to the data access boundary and MUST NOT form part of the public API contract.
- HTTP responses MUST communicate the actual result using an appropriate status code and a consistent error representation.

## Development Workflow

- Specifications and plans MUST comply with this constitution. Any conflict MUST be resolved in favor of this constitution before implementation proceeds.
- Changes to business rules MUST include or update automated tests covering those rules.
- Design and code reviews MUST check layer dependencies, API contracts, HTTP status codes, validation responses, business-rule tests, and SOLID/Clean Code compliance.
- Exceptions to a principle require a constitution amendment; a feature specification or implementation plan cannot grant an exception.

## Governance

This constitution is the governing source for project architecture and engineering practices. It takes precedence over every Spec and plan when they conflict. Work MUST be reviewed for compliance with these principles, and unresolved conflicts MUST be corrected before the affected work is accepted.

Amendments MUST update this document and its version and last-amended date. Version numbers follow semantic versioning: MAJOR for incompatible changes to principles or governance, MINOR for new principles or materially expanded requirements, and PATCH for clarifications and non-semantic wording changes. The ratification date records the original adoption date; if it cannot be established, it remains explicitly marked for follow-up.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): confirm the original adoption date | **Last Amended**: 2026-11-08
