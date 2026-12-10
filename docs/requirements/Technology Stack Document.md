# Technology Stack Document — ArturRios.Billing.Polar

## 1. Purpose

This document is the **single source of truth for the technologies used to build
ArturRios.Billing.Polar** — the runtime platform, language, libraries, the Polar API it talks to,
cross-cutting concerns, and testing tools, together with the version each is pinned to and the role it
plays.

Every other document in this folder **references this document** for technical choices instead of
restating them, so that:

- The domain documents ([Vision](Vision%20Document.md),
  [System Requirements](System%20Requirements%20Document.md),
  [Use Case Specification](Use%20Case%20Specification%20Document.md)) stay focused on *what* the
  package does.
- The [Operations & Infrastructure Document](Operations%20%26%20Infrastructure%20Document.md) stays
  focused on the repository's structure, CI and delivery.
- The [Testing Specification Document](Testing%20Specification%20Document.md) stays focused on *how*
  to test.
- Technology versions and roles are maintained in exactly **one** place.

> **Rule:** when a technology choice changes, it changes here first. Other documents link to this one
> rather than duplicating the detail.

Versions were taken on 2026-12-10 from `dotnet-jwt`, the house reference for `ArturRios.*` libraries,
and from Polar's documentation. Renovate (`renovate.json`) keeps the pinned versions current after
that; a version recorded as "latest stable at implementation time" is pinned by the foundation work and
recorded here when it is.

---

## 2. Platform & Language

| Concern | Choice | Notes |
| --- | --- | --- |
| Runtime / framework | **.NET 10** | The package targets `net10.0`, like every `ArturRios.*` library. |
| SDK | **.NET SDK 10.0.404** | The SDK of the CI image `mcr.microsoft.com/dotnet/sdk:10.0.404`; local builds use the same major version. |
| Language | **C#, `LangVersion` `latest`** | Tracks the newest language version the SDK supports, as in `dotnet-jwt`. |
| Language features | Nullable reference types; XML documentation file generated | Project-wide, in `src/ArturRios.Billing.Polar.csproj`. Every public member is documented. |

---

## 3. Libraries

### 3.1 First-party

| Package | Version | Used by | Role |
| --- | --- | --- | --- |
| **ArturRios.Billing** | `0.1.0` | the package | The contract: `IBillingProvider`, the neutral records and enums, `CheckoutRequestValidator`, `ReferenceProof`, `PrefixedSettings`, `PlanMap`, `CouponMap`, `SignatureComparison`, `WebhookHeaders`, `BillingErrorCodes`. |
| **ArturRios.Billing.Testing** | `0.1.0` | the test project only | The conformance kit and its helpers: the programmable `HttpMessageHandler`, the log capture, the fixed clock. |

Both are the first versions of their packages, built before this one (see the family order in the
[Development Workflow Document](Development%20Workflow%20Document.md)).

### 3.2 Third-party

| Package | Version | Used by | Role |
| --- | --- | --- | --- |
| **Microsoft.Extensions.DependencyInjection.Abstractions** | latest stable at implementation time | registration | `IServiceCollection`, for `AddPolarBilling`. |
| **Microsoft.Extensions.Http** | latest stable at implementation time | `PolarClient` | `IHttpClientFactory` and typed clients; `RemoveAllLoggers()` on the client. |
| **Microsoft.Extensions.Logging.Abstractions** | latest stable at implementation time | `PolarClient` | `ILogger<T>`, for path-template logs. |

No Polar SDK is used: Polar publishes official SDKs for TypeScript and Python only, and none for .NET
(checked 2026-12-10). The package talks to Polar's REST API through its own typed `HttpClient`, as the
Paddle package does. JSON is read and written with `System.Text.Json`, part of .NET.

---

## 4. External Service — Polar API

| Concern | Choice | Notes |
| --- | --- | --- |
| API | **Polar REST API, version `2026-10`** | The version every request names, and the one the requirements were checked against on 2026-12-10. |
| Production base address | `https://api.polar.sh/v1` | Organization `production`. |
| Sandbox base address | `https://sandbox-api.polar.sh/v1` | Organization `sandbox`; own token, products and dashboard. |
| Authentication | Organization access token (`polar_oat_…`), as a bearer token | One token per environment. |
| Webhooks | **Standard Webhooks** specification | `webhook-id`, `webhook-timestamp`, `webhook-signature`; HMAC-SHA256. Only secrets generated from 8 September 2026 are supported. |
| Embedded checkout | Polar's embed script (`@polar-sh/checkout`) | Loaded by the app's page, never by the package. |
| Rate limits | 500 requests per minute per organization in production, 100 in the sandbox | Polar answers 429 above them; the package does not retry. |

---

## 5. Cross-Cutting Technologies

| Concern | Technology | Version | How it is used |
| --- | --- | --- | --- |
| Result model | `BillingResult<T>` from ArturRios.Billing | `0.1.0` | Every provider call returns Ok, Rejected or Unavailable; nothing throws for Polar or the network. |
| Input validation | `CheckoutRequestValidator` from ArturRios.Billing | `0.1.0` | Run before any call; refusals carry the `billing.` error codes. |
| Logging | Microsoft.Extensions.Logging | latest stable at implementation time | `ILogger<PolarClient>`, with method, path template and status only. The client factory's own loggers are removed. |
| Cryptography | `System.Security.Cryptography` (.NET) | .NET 10 | HMAC-SHA256 for webhook signatures and, through ArturRios.Billing, the reference proof; constant-time comparison. |
| Serialization | `System.Text.Json` (.NET) | .NET 10 | Request bodies, Polar's answers and webhook payloads. |
| Configuration | `Func<string, string?>` reader under a prefix | — | The app passes its own reader (environment variables in practice); `PrefixedSettings` reads `{PREFIX}_POLAR_*`. |

---

## 6. Testing Technologies

These are the technologies mandated for tests. **How** they are applied (naming, structure, coverage,
the per-use-case workflow) is defined in the
[Testing Specification Document](Testing%20Specification%20Document.md); this section is the
canonical list of the tools and versions.

| Concern | Technology | Version | How it is used |
| --- | --- | --- | --- |
| Test framework | xUnit v3 (`xunit.v3.mtp-off`) | `4.0.3` | Facts and theories, `[Trait("Category", "Unit")]`. |
| Test runner | `xunit.runner.visualstudio` | `4.0.1` | `dotnet test` discovery and execution. |
| Test SDK | `Microsoft.NET.Test.Sdk` | `18.12.0` | The test host. |
| Coverage collection | `coverlet.collector` | `10.1.1` | `--collect:"XPlat Code Coverage"` in `ci/coverage.sh`. |
| Coverage report | ReportGenerator (`dotnet-reportgenerator-globaltool`) | `5.6.0` | HTML report, published by the docs site at `/coverage-report/`. |
| Conformance | ArturRios.Billing.Testing | `0.1.0` | The shared contract tests, run against the stubbed Polar API. |
| Test doubles | The kit's programmable `HttpMessageHandler` | `0.1.0` | `PolarStub` is built on it. No mocking library is used. |
| Sample payloads | Recorded JSON files | — | Polar answers and webhook bodies, taken from Polar's documentation and the sandbox. |

---

## 7. Version Summary

| Category | Package / Tool | Version |
| --- | --- | --- |
| Platform | .NET (target `net10.0`) | `10` |
| SDK | .NET SDK (CI image `mcr.microsoft.com/dotnet/sdk`) | `10.0.404` |
| Language | C# | `latest` |
| First-party | ArturRios.Billing | `0.1.0` |
| First-party (tests) | ArturRios.Billing.Testing | `0.1.0` |
| Third-party | Microsoft.Extensions.DependencyInjection.Abstractions | latest stable at implementation time |
| Third-party | Microsoft.Extensions.Http | latest stable at implementation time |
| Third-party | Microsoft.Extensions.Logging.Abstractions | latest stable at implementation time |
| External API | Polar REST API | `2026-10` |
| Tests | xunit.v3.mtp-off | `4.0.3` |
| Tests | xunit.runner.visualstudio | `4.0.1` |
| Tests | Microsoft.NET.Test.Sdk | `18.12.0` |
| Tests | coverlet.collector | `10.1.1` |
| CI tool | ReportGenerator | `5.6.0` |
| Docs site | Hugo and Dart Sass | the versions `dotnet-jwt`'s docs site pins |
