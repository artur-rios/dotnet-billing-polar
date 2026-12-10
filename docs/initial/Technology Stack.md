# Technology Stack — ArturRios.Billing.Polar

## Platform & Language

C# on .NET 10 (`net10.0`), matching `ArturRios.Billing` and the other `ArturRios.*` libraries.

## Application Type

A class library, shipped as one NuGet package, `ArturRios.Billing.Polar`, which references
`ArturRios.Billing`. An app registers it with `AddPolarBilling(...)` at start-up.

## Data Storage

None.

## Data Access

None. The package talks to Polar's REST API — `https://sandbox-api.polar.sh/v1` in the sandbox,
`https://api.polar.sh/v1` in production — through Polar's official .NET SDK if one exists when the
work starts, or otherwise its own typed `HttpClient`, created by `IHttpClientFactory` with the factory's
default loggers removed, as the Paddle package does. Which of the two is decided when Polar's
documentation is checked, before any code.

## Authentication

- **To Polar:** an organization access token, sent as a bearer token.
- **From Polar:** webhooks follow the **Standard Webhooks** specification: `webhook-id`,
  `webhook-timestamp` and `webhook-signature` headers, signed with HMAC-SHA256 under the webhook
  secret.
- **Reference proof:** the core's signing feature, keyed from the webhook secret.

## Testing

xUnit v3, `[Trait("Category", ...)]` and Given-When-Then names, as in `dotnet-jwt` and the Paddle
package. Unit tests run against a stubbed HTTP server and recorded sample payloads; the
`ArturRios.Billing.Testing` conformance kit runs against the same stub. Manual tests use Polar's
sandbox only; no test uses a live token.

## External Dependencies

- **Polar's REST API** — sandbox and production.
- **Polar's embedded checkout script** — loaded by the app's page for the embedded style; not
  referenced by the package.
- **`ArturRios.Billing`** — the contract.
- **`ArturRios.Billing.Testing`** — test-only.
- The .NET extension libraries for dependency injection, `IHttpClientFactory` and logging.

## Deployment

Published to **nuget.org** from `0.1.0`, by the owner's version tag, through the yggdrasil catalog's
`publish.nuget` step. CI on Jenkins through `yggdrasil.yml`; adding the repository to the catalog is the
owner's step. A Hugo documentation site under `docs/`, as in `dotnet-jwt`. Home on Forgejo
(`git.techcraftsmen.net/artur-rios/dotnet-billing-polar`), with a read-only GitHub mirror the owner sets
up.
