# Project Overview — ArturRios.Billing.Polar

## What This Is

`ArturRios.Billing.Polar` implements `ArturRios.Billing`'s `IBillingProvider` with **Polar**
(<https://polar.sh>), a merchant of record aimed at developers and software products. Like Paddle,
Polar sells to the customer and handles sales tax and VAT, so switching from Paddle to Polar doesn't
change an app's legal model: its terms still name a merchant of record, just another one.

Unlike the Paddle package, this is **new code**, written against the contract the Paddle extraction
settles, and following the Paddle package's pattern for settings, results, logging and tests.

## The Problem

Paddle's domain review has rejected Heimdall repeatedly (up to 2026-12-10). With no second merchant of
record ready, an app whose Paddle review fails has nothing to switch to. Polar is the main alternative:
its review is reportedly lighter for developer tools — a report the owner checks, not an assumption the
package rests on.

## Who It's For

| Consumer | What it needs |
|---|---|
| **The owner's .NET APIs** (Heimdall, Fortuna, Cerberus and the ones after them) | Polar behind `IBillingProvider`, under their own setting prefix, so moving from Paddle to Polar is a package and settings change. |
| **App authors** | A README that says how to set up Polar, its products and its webhooks. |

## What It Does

- Implements every operation of `IBillingProvider` over Polar's REST API: checkout sessions,
  subscription changes and cancellation, subscription reads, the customer portal, prices, and webhooks.
- Sells subscriptions and one-off purchases, with trials, quantities and coupons.
- Offers both checkout styles: **hosted** — the customer is sent to Polar's checkout page — and
  **embedded** — Polar's checkout opened over the app's own page.
- Maps each plan code and cycle to its own Polar product, since Polar fixes the billing interval on the
  product.
- Verifies webhooks by the Standard Webhooks signature and maps every documented Polar status to the
  neutral states.
- Carries the app's reference and its proof in the checkout's metadata, and reports the reference only
  when the proof verifies.
- Reports, when asked to cancel a checkout, that Polar cannot cancel one and when it expires.
- Reads its settings under a prefix the app chooses; never logs ids, secrets or bodies.
- Ships a README covering Polar's sandbox and production organizations, the access token, products,
  the product-id map, the webhook endpoint and its events.

## What It Doesn't Do

- Store anything, act on events, or hold billing policy: those stay in each app.
- Provide the UI. A Flutter checkout for Polar belongs in the app or a future Dart package.
- Decide the business questions Polar raises for the owner: whether a seller in Brazil can be paid out,
  Polar's fees, and how each app's terms and refund policy name Polar as merchant of record.

## How Success Is Measured

- Every fact about Polar's API that the design rests on is checked against Polar's current
  documentation before the code is written, and the differences recorded.
- The package passes the `ArturRios.Billing.Testing` conformance kit.
- Manual tests use Polar's sandbox only.
- `0.1.0` is published on nuget.org with every capability above.
