# ArturRios.Billing.Polar — brainstorm

> Status: **idea only, no code yet.** Written on 2026-12-10, at the start of the project, so that a later session
> (human or Claude) can pick the work up. Nothing here is decided until the owner confirms it. Read
> `dotnet-billing/docs/initial/Brainstorm.md` first: it describes the whole family and the contract this package
> implements.

## The idea

`ArturRios.Billing.Polar` implements `ArturRios.Billing`'s `IBillingProvider` with **Polar** (<https://polar.sh>),
a merchant of record aimed at developers and software products. Like Paddle, Polar sells to the customer and handles
sales tax and VAT, so switching from Paddle to Polar shouldn't change the app's legal model: the terms still name a
merchant of record, just another one.

Why Polar: it's the main alternative if Paddle's domain review keeps rejecting Heimdall (rejected repeatedly up to
2026-12-10). Its review is reportedly lighter for developer tools, but **check that, don't assume it**.

Unlike the Paddle package, this is **new code**, written against the contract that the Paddle extraction settles.

## What needs verifying first

Everything in this section is from memory at the time of writing and may be out of date. Check it against Polar's
current API reference (<https://docs.polar.sh>) before designing:

- **API:** REST at `https://api.polar.sh/v1`, with a sandbox at `https://sandbox-api.polar.sh/v1` and its own
  dashboard. Server calls use an **organization access token** sent as a bearer token.
- **Catalogue:** products with prices. Polar has modelled the recurring interval on the *product*, so monthly and
  yearly may be **separate products**. That decides how "plan code + cycle" maps to Polar ids: a product-id map
  instead of Paddle's price-id map.
- **Checkout:** create a checkout session for a product. It returns a hosted checkout URL. Polar also has an
  embedded checkout script. Metadata or an external customer id can carry the app's reference.
- **Customer portal:** create a customer session, which returns a portal URL.
- **Subscriptions:** a plan change updates the subscription's product, with proration settings. Cancel can be at
  period end, or revoke immediately. Statuses include `incomplete`, `trialing`, `active`, `past_due`, `canceled`
  and `unpaid`. Map them to the neutral Active, PastDue and Ended.
- **Webhooks:** Polar follows the **Standard Webhooks** specification: `webhook-id`, `webhook-timestamp` and
  `webhook-signature` headers, signed with HMAC-SHA256. Check the secret's encoding. Relevant events include
  `checkout.*`, `order.*` and `subscription.*` (created, updated, active, canceled, uncanceled, revoked).
- **.NET SDK:** Polar has official SDKs for several languages. Check whether a .NET one exists now. If not, write a
  small typed `HttpClient`, as Heimdall did for Paddle.
- **Fees, payouts, availability:** in particular, whether a seller in Brazil can be paid out. That's for the owner
  to check.

## Mapping the contract onto Polar (to confirm)

| `IBillingProvider` | Polar (likely) |
|---|---|
| `CreateCheckoutAsync` | Create a checkout session for the plan and cycle's product, with the reference in metadata; return its id and URL |
| `GetCheckoutStateAsync` | Read the checkout: open, succeeded or confirmed counts as Paid, expired counts as Closed |
| `CancelCheckoutAsync` | No direct cancel may exist; an unpaid checkout expires. Decide whether Ok-if-expired is acceptable |
| `ChangePlanAsync` | Update the subscription's product |
| `CancelSubscriptionAsync` | Revoke the subscription (immediate) |
| `GetSubscriptionStateAsync` | Read the subscription; only a documented canceled or revoked answers Canceled |
| `CreatePortalSessionAsync` | Create a customer session and return its portal URL |
| `GetPricesAsync` | Read the configured products' prices |
| `ReadWebhook` | Verify the Standard Webhooks signature with a timestamp tolerance, then map `subscription.*` events |

## Scope

**In:** the provider, its options (API token, environment, webhook secret, product-id map) under a prefix the app
chooses, a typed HTTP client that never logs ids, the webhook verifier and reader, unit tests against a stubbed
HTTP server and recorded sample payloads, and a README for setting up Polar.

**Out:** the UI. A Flutter `HostedCheckout` for Polar, a redirect or Polar's embed, belongs in the app or in the
future Dart package.

## Open questions

1. The core package's open questions (correlation id, one-time payments, trials) apply here.
2. Is the hosted checkout redirect enough, or does the owner want Polar's embedded checkout over the app, as Heimdall
   does with Paddle.js?
3. Monthly and yearly as two products, or one product with two prices, as Polar supports today?
4. Does Polar's merchant-of-record terms page need wording changes in each app's terms and refund policy? Heimdall's
   texts name Paddle.

## Instructions for the next session

1. Read `dotnet-billing/docs/initial/Brainstorm.md` first, and its "Instructions for the next session": the
   conventions, Forgejo, the API token rules and CI all apply here too. This repository's home is
   <https://git.techcraftsmen.net/artur-rios/dotnet-billing-polar>. Only `main` exists, holding this file. Create
   `develop` before the first feature.
2. Build after `ArturRios.Billing` and `ArturRios.Billing.Paddle` have first versions. The Paddle package is the
   pattern to follow for options, results, logging and tests.
3. **Verify the "What needs verifying first" section** against Polar's live docs, and update this file or the README
   with what turned out to be different, before writing code.
4. Use Polar's **sandbox** for any manual test. Never use live keys in tests.
