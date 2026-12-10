# Vision Document — ArturRios.Billing.Polar

## 1. Introduction

### 1.1 Purpose

This document establishes why `ArturRios.Billing.Polar` exists and what it must achieve.
`ArturRios.Billing.Polar` is a .NET class library that implements `ArturRios.Billing`'s
`IBillingProvider` with **Polar** (<https://polar.sh>), a merchant of record for developers and
software products, so that an app coded against the neutral billing contract can sell through Polar by
registering this package and its settings.

### 1.2 Scope

The package covers every operation of the contract over Polar's API: starting a checkout for a
subscription or a one-off purchase (with quantities, coupons and the product's trial), reading and
cancelling a checkout, changing a subscription's plan or seats, cancelling a subscription, reading
whether it is canceled, opening the customer portal, reading prices, and reading Polar's webhooks. It
reads its settings under a prefix the app chooses, and ships a README for setting Polar up.

It does **not**:

- store anything — customers, subscriptions, checkouts and processed events stay in each app;
- act on events, or hold billing policy such as grace periods;
- provide a UI — a Flutter checkout for Polar belongs in the app or a future Dart package;
- decide the business questions Polar raises for the owner: payouts to a seller in Brazil, Polar's fees,
  and how each app's terms and refund policy name Polar as merchant of record;
- support webhook secrets generated before 8 September 2026, which Polar signs by a legacy scheme.

### 1.3 Definitions and Acronyms

| Term | Definition |
| --- | --- |
| **Merchant of record** | The party that sells to the customer, collects and pays sales tax and VAT, and issues the invoice. Polar is one. |
| **Contract** | `ArturRios.Billing`: `IBillingProvider` and the neutral records and enums it uses. |
| **Consuming app** | A .NET API that registers this package and calls `IBillingProvider`. |
| **Polar environment** | The Polar organization the package talks to: `sandbox` or `production`. |
| **Product** | Polar's catalogue item. A recurring product has one fixed billing interval; a one-off product has none. |
| **Plan code** | The app's own name for a subscription plan; with a cycle (Monthly or Yearly) it maps to one Polar product. |
| **Product code** | The app's own name for a one-off product; it maps to one Polar product. |
| **Product-id map** | The `_PRODUCT_IDS` setting: plan codes and cycles, and product codes, to Polar product ids. |
| **Coupon map** | The `_COUPON_IDS` setting: the app's coupon codes to Polar discount ids. |
| **Checkout session** | Polar's checkout for a product, with a URL and an expiry 24 hours after creation. |
| **Checkout style** | Hosted (the customer is sent to Polar's page) or embedded (Polar's checkout opens over the app's page). |
| **Seats** | Polar's quantity, accepted by seat-based products only. |
| **Order** | Polar's record of a payment; a paid one-off order is a purchase. |
| **Customer session** | A Polar customer-portal session, with its portal URL. |
| **Reference** | The app's own opaque identifier for whoever pays, at most 200 characters. |
| **Reference proof** | An HMAC of the reference, sent with it so an event is credited only to a reference the app itself sent. |
| **Standard Webhooks** | The webhook signing specification Polar follows: `webhook-id`, `webhook-timestamp`, `webhook-signature`. |
| **Conformance kit** | `ArturRios.Billing.Testing`: contract tests every provider package runs. |

---

## 2. Problem Statement

Paddle's domain review has rejected Heimdall repeatedly, up to 2026-12-10. The owner's apps have no
second merchant of record ready behind the same interface, so an app whose Paddle review fails has
nothing to switch to without rewriting its billing. Polar is the main alternative merchant of record,
but Polar's model differs from Paddle's in ways an app should not have to know: a billing interval
fixed on the product, checkouts that cannot be canceled, seats instead of quantities, Standard Webhooks
signatures, and its own status names. Without this package, each app would integrate Polar on its own,
again.

---

## 3. Product Position Statement

| Attribute | Description |
| --- | --- |
| **For** | the owner's .NET APIs, and any other .NET app that uses `ArturRios.Billing` |
| **Who** | need a merchant of record other than Paddle, behind the same interface |
| **The ArturRios.Billing.Polar** | Is a .NET class library published on nuget.org |
| **That** | implements the neutral billing contract with Polar, so switching to Polar is a package and settings change |
| **Unlike** | integrating Polar's REST API by hand in each app, or copying Heimdall's Paddle-only billing |
| **Our product** | maps every Polar status, checkout and event to the contract's neutral terms, proves the reference, and passes the same conformance kit as every other provider |

---

## 4. Stakeholders

| Stakeholder | Role | Concern |
| --- | --- | --- |
| Owner (Artur Rios) | Builds and releases the package; runs the apps that use it | A working alternative to Paddle; no business decision hidden in code. |
| Consuming apps (Heimdall, Fortuna, Cerberus and others) | Call `IBillingProvider` | The same outcomes, states and events whichever provider is registered. |
| App authors | Configure Polar and the package | A README that says how to set up products, coupons, webhooks and the embed origin. |
| Customers | Pay through Polar's checkout | A checkout that charges what the app showed, with the discount and trial they were offered. |
| Polar | Payment provider and merchant of record | Correct use of its API, within its rate limits. |
| Maintainers of ArturRios.Billing and ArturRios.Billing.Testing | Own the contract and the kit | The package honours the contract and passes the kit. |

---

## 5. High-Level Architecture

```mermaid
C4Context
    title ArturRios.Billing.Polar — Context Diagram

    Person(customer, "Customer", "Buys a plan or a one-off product")
    System_Ext(app, "Consuming app", ".NET API coded against IBillingProvider")
    System(pkg, "ArturRios.Billing.Polar", "IBillingProvider over Polar's REST API and webhooks")
    System_Ext(core, "ArturRios.Billing", "The neutral contract and shared helpers")
    System_Ext(polar, "Polar", "Merchant of record: API, hosted and embedded checkout, customer portal")

    Rel(customer, polar, "Pays on Polar's checkout; manages the subscription in the portal")
    Rel(app, pkg, "Starts checkouts, changes subscriptions, reads webhooks")
    Rel(pkg, core, "Implements the contract; uses its helpers")
    Rel(pkg, polar, "Calls the REST API with the access token")
    Rel(polar, app, "Sends signed webhooks")
```

---

## 6. Core Features

| ID | Feature | Description |
| --- | --- | --- |
| F-01 | Registration and settings | Registers Polar as the app's provider from settings read under the app's prefix, checked at start-up. |
| F-02 | Checkouts | Starts checkouts for subscriptions and one-off purchases, in the hosted or embedded style, with seats and coupons; reads their state; reports that a checkout cannot be canceled and when it expires. |
| F-03 | Subscriptions | Changes a subscription's plan or seats, cancels it at once, reads whether it is canceled, and maps every Polar status to the neutral states. |
| F-04 | Portal and prices | Opens Polar's customer portal for a customer, and reads the price of every configured product. |
| F-05 | Webhooks | Authenticates Polar's Standard Webhooks requests and reads subscription and one-off purchase events, with the verified reference. |
| F-06 | Polar API client | Calls Polar's API with the token and the pinned API version, maps every answer to the contract's outcomes, and logs nothing sensitive. |

---

## 7. Domain Model Overview

```mermaid
erDiagram
    PRODUCT_MAP_ENTRY ||--|| PRODUCT : "maps to"
    COUPON_MAP_ENTRY ||--|| DISCOUNT : "maps to"
    CHECKOUT_SESSION }o--|| PRODUCT : "sells"
    CHECKOUT_SESSION }o--o| DISCOUNT : "applies"
    CHECKOUT_SESSION ||--o| SUBSCRIPTION : "creates"
    CHECKOUT_SESSION ||--o| ORDER : "creates"
    CUSTOMER ||--o{ SUBSCRIPTION : "holds"
    CUSTOMER ||--o{ ORDER : "pays"
    WEBHOOK_EVENT }o--o| SUBSCRIPTION : "reports"
    WEBHOOK_EVENT }o--o| ORDER : "reports"
    PRODUCT_MAP_ENTRY {
        string Code
        string Cycle
        string ProductId
    }
    CHECKOUT_SESSION {
        string Id
        string Status
        string Url
        datetime ExpiresAt
        json Metadata
    }
    SUBSCRIPTION {
        string Id
        string Status
        string ProductId
        int Seats
        bool CancelAtPeriodEnd
    }
    ORDER {
        string Id
        string BillingReason
        string ProductId
    }
```

A plan code and cycle map to their own product because Polar fixes the billing interval on the
product. The checkout's metadata — the reference and its proof — is copied by Polar onto the order or
subscription it creates, which is how events carry the reference back. The package stores none of
these entities; it reads them from Polar and reports them in the contract's neutral records.

---

## 8. Roles Hierarchy

The package has a single kind of actor — the consuming app — and no roles; what stands in for access
control is the access token, the webhook signature and the reference proof.

---

## 9. Constraints

- The package implements `ArturRios.Billing`'s contract exactly, and depends on no app.
- It is built on the platform and libraries in the
  [Technology Stack Document](Technology%20Stack%20Document.md), and on Polar's API version recorded
  there.
- No provider call throws for anything Polar or the network does; every call returns a billing result.
- Nothing sensitive is logged: no token, secret, body, reference, or real path with ids.
- Only Standard Webhooks secrets (generated from 8 September 2026) are supported.
- Polar cannot cancel a checkout; the package must report that, with the expiry, never hide it.
- Tests run against stubs only; manual tests use Polar's sandbox; no live token is ever used in a test.
- Published on nuget.org, so its users — not the package — decide whether Polar suits their business.

---

## 10. Success Criteria

- Every Polar fact a requirement rests on is checked against Polar's documentation when the use case
  is implemented, and any difference is recorded in the README and the requirements.
- The package passes the `ArturRios.Billing.Testing` conformance kit.
- Every use case in the [Use Case Specification Document](Use%20Case%20Specification%20Document.md)
  has tests for its main flow and each alternative flow, and the full suite passes.
- A manual run against Polar's sandbox starts, pays and reads a subscription checkout and a one-off
  checkout, and reads their webhooks.
- The first version is published on nuget.org and listed at its flat-container index.
