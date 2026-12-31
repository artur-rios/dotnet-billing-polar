# System Requirements Document — ArturRios.Billing.Polar

## 1. Introduction

### 1.1 Purpose

This document specifies the functional and non-functional requirements for
**ArturRios.Billing.Polar**, the Polar implementation of `ArturRios.Billing`'s `IBillingProvider`.

The concrete technology stack — platform and language versions, libraries, the Polar API version and
tooling — is defined in the [Technology Stack Document](Technology%20Stack%20Document.md). This
document states requirements and refers to that one for specific technologies and versions rather than
restating them.

The rules of the contract (`ArturRios.Billing`'s `docs/initial/Business Rules.md`, cited here as
"core BR-xx") bind this package too; the requirements below realize them for Polar, together with this
repository's own [Business Rules](../initial/Business%20Rules.md).

Polar facts were checked against Polar's documentation on 2026-12-10. Where a requirement says a detail
is *confirmed against Polar's documentation at implementation time*, the use case implementing it
starts by checking that detail, and records any difference in the README and in this document.

### 1.2 Scope

The package covers six areas: registration and settings; checkouts (create, read, cancel); subscriptions
(plan change, seat change, cancel, cancellation read, status mapping); the customer portal and prices;
webhooks (authentication and reading); and the Polar API client that every operation goes through.

### 1.3 Definitions

| Term | Definition |
| --- | --- |
| **The system** | The `ArturRios.Billing.Polar` package: `AddPolarBilling`, `PolarOptions`, `PolarBillingProvider` and `PolarClient`. |
| **Prefix** | The app's own setting prefix; settings are read as `{PREFIX}_POLAR_{NAME}`. |
| **Start-up failure** | An `InvalidOperationException` thrown by registration, naming the setting and never its value. Registration is the only place the system throws. |
| **Library error code** | One of `ArturRios.Billing`'s `BillingErrorCodes`, prefixed `billing.`, used when the system refuses a request before calling Polar. |
| **Path template** | A request path with its ids replaced by names, such as `/checkouts/{id}`, used in logs instead of the real path. |

Every other term is defined in the [Vision Document](Vision%20Document.md) §1.3.

---

## 2. System Overview

```mermaid
graph LR
    subgraph Clients
        APP[Consuming app]
        HOOK[App's webhook endpoint]
    end

    subgraph ArturRios.Billing.Polar
        REG[AddPolarBilling<br/>PolarOptions]
        PROV[PolarBillingProvider]
        READER[Webhook reader]
        CLIENT[PolarClient]
    end

    subgraph Infrastructure
        CORE[ArturRios.Billing<br/>contract and helpers]
        POLAR[Polar REST API]
    end

    APP --> REG
    APP --> PROV
    HOOK --> READER
    PROV --> CLIENT
    CLIENT --> POLAR
    REG --> CORE
    PROV --> CORE
    READER --> CORE
```

---

## 3. Functional Requirements

### 3.1 Registration and Settings (RG)

| ID | Requirement |
| --- | --- |
| FR-RG-01 | The system shall register Polar through `AddPolarBilling(services, read, prefix, options)`, reading `{PREFIX}_POLAR_ENVIRONMENT`, `_ACCESS_TOKEN`, `_WEBHOOK_SECRET`, `_PRODUCT_IDS`, `_COUPON_IDS`, `_SUCCESS_URL` and `_EMBED_ORIGIN` through `PrefixedSettings`. |
| FR-RG-02 | The system shall offer an `AddPolarBilling` overload that takes a ready `PolarOptions` object and validates it by the same rules as the settings. |
| FR-RG-03 | The system shall accept `sandbox` or `production`, in any case, for the environment, and fail start-up for any other value. |
| FR-RG-04 | The system shall use `https://sandbox-api.polar.sh/v1` as the base address in the sandbox and `https://api.polar.sh/v1` in production. |
| FR-RG-05 | The system shall fail start-up when `_ENVIRONMENT`, `_ACCESS_TOKEN`, `_WEBHOOK_SECRET` or `_PRODUCT_IDS` is missing or blank, naming every missing setting and no value. |
| FR-RG-06 | The system shall read `_PRODUCT_IDS` with `PlanMap`: `plan:monthlyProductId:yearlyProductId` entries for plans and `product:productId` entries for one-off products, comma-separated. |
| FR-RG-07 | The system shall fail start-up when `_PRODUCT_IDS` repeats a code or a product id, naming the repeated product id. |
| FR-RG-08 | The system shall fail start-up, naming the missing plan codes, when the app passes its plan codes and `_PRODUCT_IDS` lacks any of them. |
| FR-RG-09 | The system shall read the optional `_COUPON_IDS` with `CouponMap` (`code:discountId` entries, comma-separated) and fail start-up when it repeats a code or a discount id. |
| FR-RG-10 | The system shall fail start-up when `_SUCCESS_URL` is set and is not an absolute `https` address, or `http` on localhost. |
| FR-RG-11 | The system shall fail start-up when `_EMBED_ORIGIN` is set and is not an origin — scheme `https` (or `http` on localhost), host and optional port, with no path or query. |
| FR-RG-12 | The system shall fail start-up when `_WEBHOOK_SECRET` is not `whsec_` followed by valid base64, the form of Standard Webhooks secrets; the exact form is confirmed against Polar's documentation at implementation time. |
| FR-RG-13 | The system shall register `PolarBillingProvider` as `IBillingProvider`, with the name `polar`, and make no network call while registering. |
| FR-RG-14 | The system shall sign and verify references with the `ReferenceProofOptions` the app passes in the registration options, or the library's defaults when it passes none. |
| FR-RG-15 | The system shall ship a README that explains the sandbox and production organizations, the access token, one product per plan and cycle and per one-off product, and the `_PRODUCT_IDS` and `_COUPON_IDS` formats. |
| FR-RG-16 | The system's README shall explain the webhook endpoint, the events to subscribe to (`subscription.*` and `order.paid`), and that a secret generated before 8 September 2026 must be regenerated. |
| FR-RG-17 | The system's README shall explain `_SUCCESS_URL`, `_EMBED_ORIGIN`, registering the origin under Polar's embedding settings, and the business checks left to the owner (payouts, fees, terms naming Polar). |

### 3.2 Checkouts (CK)

| ID | Requirement |
| --- | --- |
| FR-CK-01 | The system shall run `CheckoutRequestValidator` on every checkout request before calling Polar, and answer Rejected with the library error code it returns. |
| FR-CK-02 | The system shall resolve a subscription checkout's plan code and cycle to a product id through the product-id map, and answer Rejected `billing.unknown_plan`, without calling Polar, when there is none. |
| FR-CK-03 | The system shall resolve a one-off checkout's product code to a product id, and answer Rejected `billing.unknown_product`, without calling Polar, when there is none. |
| FR-CK-04 | The system shall create the checkout with `POST /checkouts/`, its `products` list holding the one resolved product id. |
| FR-CK-05 | The system shall put the reference and its proof in the checkout's `metadata`, under the field names of the `ReferenceProofOptions` in use. |
| FR-CK-06 | The system shall send the request's customer id as the checkout's `customer_id` when it is given. |
| FR-CK-07 | The system shall resolve a coupon code to a discount id through the coupon map and send it as `discount_id`, and answer Rejected `billing.unknown_coupon`, without calling Polar, when the code is not in the map. |
| FR-CK-08 | The system shall send `allow_discount_codes` equal to the request's `AllowCustomerCoupons`. |
| FR-CK-09 | The system shall send the request's quantity as `seats` when it is above one, and send no `seats` when it is one. |
| FR-CK-10 | The system shall send no trial setting, so the product's own trial applies. |
| FR-CK-11 | The system shall, for the hosted style, send `_SUCCESS_URL` as `success_url` when it is set. |
| FR-CK-12 | The system shall, for the embedded style, send `_EMBED_ORIGIN` as `embed_origin`. |
| FR-CK-13 | The system shall answer Rejected `billing.style_not_configured`, without calling Polar, for an embedded checkout when `_EMBED_ORIGIN` is not set. |
| FR-CK-14 | The system shall answer a created checkout with a `CheckoutSession` holding Polar's checkout id, the requested style, the checkout's `url`, no client secret, and its `expires_at`. |
| FR-CK-15 | The system shall read a checkout's state with `GET /checkouts/{id}`, mapping `open` to Open, `confirmed` to Processing, `succeeded` to Paid, `failed` to Failed and `expired` to Expired, and keeping the raw status. |
| FR-CK-16 | The system shall answer Unavailable for a checkout status Polar does not document, logging the path template and the status. |
| FR-CK-17 | The system shall answer a checkout cancellation by reading the checkout with `GET /checkouts/{id}`, and send Polar no change. |
| FR-CK-18 | The system shall answer NotCancelable, with the checkout's `expires_at`, for an `open` or `confirmed` checkout. |
| FR-CK-19 | The system shall answer NotCancelable, with the checkout's `expires_at`, for a `failed` checkout. |
| FR-CK-20 | The system shall answer AlreadyExpired for an `expired` checkout. |
| FR-CK-21 | The system shall answer AlreadyPaid for a `succeeded` checkout. |
| FR-CK-22 | The system shall answer Unavailable when asked to cancel a checkout whose status Polar does not document. |
| FR-CK-23 | The system shall send the request's customer email as the checkout's `customer_email` when the request has no customer id, and no email when it has one. |

### 3.3 Subscriptions (SU)

| ID | Requirement |
| --- | --- |
| FR-SU-01 | The system shall resolve a plan change's plan code and cycle to a product id, and answer Rejected `billing.unknown_plan`, without calling Polar, when there is none. |
| FR-SU-02 | The system shall change a subscription's plan with `PATCH /subscriptions/{id}` carrying `product_id` and `proration_behavior` `invoice`, answering Ok `true` on success. |
| FR-SU-03 | The system shall answer Rejected `billing.quantity_invalid`, without calling Polar, for a quantity change below one. |
| FR-SU-04 | The system shall change a subscription's seats with its own `PATCH /subscriptions/{id}` carrying `seats` and `proration_behavior` `invoice`, answering Ok `true` on success. |
| FR-SU-05 | The system shall cancel a subscription asked Immediately with `PATCH /subscriptions/{id}` carrying `revoke: true`, answering Ok `true` on success; whether Polar's separate revoke endpoint is preferred is confirmed against Polar's documentation at implementation time. |
| FR-SU-06 | The system shall read whether a subscription is canceled with `GET /subscriptions/{id}`, answering Canceled for the status `canceled`. |
| FR-SU-07 | The system shall answer NotCanceled for every other subscription status Polar documents. |
| FR-SU-08 | The system shall answer Unavailable, a 4xx included, when it cannot read a subscription whose cancellation it is asked about, and for a subscription status Polar does not document, logging the path template and the status. |
| FR-SU-09 | The system shall map Polar's subscription statuses one to one — `incomplete` Incomplete, `incomplete_expired` IncompleteExpired, `trialing` Trialing, `trial_ended` TrialEnded, `active` Active, `past_due` PastDue, `unpaid` Unpaid, `paused` Paused, `canceled` Canceled — any other status to Unknown, and keep the raw status. |
| FR-SU-10 | The system shall report a subscription with `cancel_at_period_end` true as canceling at period end, with the end of its current period as the cancellation date. |
| FR-SU-11 | The system shall report a subscription's `trial_end` as its trial end. |
| FR-SU-12 | The system shall report a subscription's `seats` as its quantity, and one when Polar gives no seats. |
| FR-SU-13 | The system shall report the plan code and cycle its product id maps to, and no plan code or cycle when the product id is not in the map. |
| FR-SU-14 | The system shall report a subscription's `current_period_end` as its period end. |
| FR-SU-15 | The system shall report a subscription's `id` and `customer_id` as its id and customer id. |
| FR-SU-16 | The system shall cancel a subscription asked AtPeriodEnd with `PATCH /subscriptions/{id}` carrying `cancel_at_period_end: true`, answering Ok `true` on success. |

### 3.4 Portal and Prices (PP)

| ID | Requirement |
| --- | --- |
| FR-PP-01 | The system shall open the customer portal with `POST /customer-sessions/` carrying the customer id as `customer_id`, answering Ok with the returned `customer_portal_url`. |
| FR-PP-02 | The system shall accept a subscription id for the portal and not send it, since Polar's portal has no per-subscription focus. |
| FR-PP-03 | The system shall read prices by reading every product in the product-id map with `GET /products/{id}`. |
| FR-PP-04 | The system shall report a product's fixed price as a `Price` with the product's code, its cycle (none for a one-off product), and one `PriceAmount`: `price_amount` in minor units and `price_currency` in upper case. |
| FR-PP-05 | The system shall report a seat-based product's price per seat; the field it is read from is confirmed against Polar's documentation at implementation time. |
| FR-PP-06 | The system shall answer Unavailable for the whole price read when a product's price has a form the system does not read, logging the path template. |
| FR-PP-07 | The system shall answer the whole price read with the outcome of the first product read that is not Ok. |

### 3.5 Webhooks (WH)

| ID | Requirement |
| --- | --- |
| FR-WH-01 | The system shall read the `webhook-id`, `webhook-timestamp` and `webhook-signature` headers whatever their case. |
| FR-WH-02 | The system shall read a request lacking any of the three headers as Invalid. |
| FR-WH-03 | The system shall read a request whose `webhook-timestamp` is not a whole number of Unix seconds as Invalid. |
| FR-WH-04 | The system shall read a request whose timestamp is more than 5 minutes from the `now` it is given, either way, as Invalid; the tolerance matches Polar's SDKs and is confirmed against Polar's documentation at implementation time. |
| FR-WH-05 | The system shall compute the signature as the HMAC-SHA256 of `"{webhook-id}.{webhook-timestamp}.{body}"`, keyed by the base64-decoded part of the secret after `whsec_`. |
| FR-WH-06 | The system shall compare every space-separated `v1,<base64>` signature in the header in constant time, read the request as authentic when any matches, and ignore signatures of other versions. |
| FR-WH-07 | The system shall never throw while authenticating, reading a malformed signature header as Invalid. |
| FR-WH-08 | The system shall read an authentic request whose body is not JSON, or lacks `type` or `data`, as Unreadable. |
| FR-WH-09 | The system shall report an event's id as the `webhook-id`, its type as the payload's `type`, and its time as the payload's `timestamp`; the payload fields are confirmed against Polar's documentation at implementation time. |
| FR-WH-10 | The system shall report every `subscription.*` event with the subscription its `data` holds, read by FR-SU-09 to FR-SU-15. |
| FR-WH-11 | The system shall report an `order.paid` event whose order's `billing_reason` is `purchase` as a purchase: the order's id, customer id, the product code its product maps to, quantity, amount, currency and verified reference; the amount and quantity fields are confirmed against Polar's documentation at implementation time. |
| FR-WH-12 | The system shall report every other authentic event, including `order.paid` for a subscription and every `checkout.*` event, with neither a subscription nor a purchase. |
| FR-WH-13 | The system shall report a reference only when the proof beside it in the metadata verifies with `ReferenceProof`, and no reference otherwise. |

### 3.6 Polar API Client (HT)

| ID | Requirement |
| --- | --- |
| FR-HT-01 | The system shall send the access token as a bearer token on every request. |
| FR-HT-02 | The system shall name the Polar API version recorded in the Technology Stack Document on every request; the header carrying it is confirmed against Polar's documentation at implementation time. |
| FR-HT-03 | The system shall answer Ok, with the value read from the body, for a 2xx answer holding what was asked. |
| FR-HT-04 | The system shall answer Rejected for a 4xx answer other than 429, carrying the body's `error` code, or no code when the body has none (as in a 422 validation answer). |
| FR-HT-05 | The system shall answer Unavailable for a 429 answer. |
| FR-HT-06 | The system shall answer Unavailable for a 5xx answer, a timeout or a network failure. |
| FR-HT-07 | The system shall answer Unavailable for a 2xx answer whose body is not what was asked. |
| FR-HT-08 | The system shall time every call out after 15 seconds. |
| FR-HT-09 | The system shall log only the method, the path template and the status of a failed call, and remove the client factory's own loggers. |
| FR-HT-10 | The system shall let an `OperationCanceledException` from the caller's own cancellation token propagate. |
| FR-HT-11 | The system shall check a creating or changing call's idempotency key with the core's `IdempotencyKeys` before anything else, answering Rejected with its code without calling Polar, and shall send Polar no key, since Polar documents none; that it still takes none is confirmed against Polar's documentation at implementation time. |

---

## 4. Data Model

### 4.0 Identifier Strategy

The package stores nothing and has no identifiers of its own. Polar's ids — checkout, subscription,
customer, product, discount and order ids — are carried as opaque strings, exactly as Polar gives them.
The app's identifier is the reference, an opaque string of at most 200 characters, carried in the
checkout's metadata beside its proof and returned on what the checkout creates. Plan codes, product
codes and coupon codes are the app's own; the two maps translate them to Polar ids and back.

### 4.1 Entity Relationship Diagram

```mermaid
erDiagram
    POLAR_OPTIONS ||--|{ PRODUCT_MAP_ENTRY : holds
    POLAR_OPTIONS ||--o{ COUPON_MAP_ENTRY : holds
    PRODUCT_MAP_ENTRY ||--|| PRODUCT : "names"
    COUPON_MAP_ENTRY ||--|| DISCOUNT : "names"
    CHECKOUT_SESSION }o--|| PRODUCT : sells
    CHECKOUT_SESSION ||--o| SUBSCRIPTION : creates
    CHECKOUT_SESSION ||--o| ORDER : creates
    WEBHOOK_DELIVERY ||--|| WEBHOOK_PAYLOAD : carries
    WEBHOOK_PAYLOAD }o--o| SUBSCRIPTION : "is about"
    WEBHOOK_PAYLOAD }o--o| ORDER : "is about"
```

### 4.2 PolarOptions Fields

| Field | Type | Constraints | Description |
| --- | --- | --- | --- |
| Environment | `PolarEnvironments` | required; Sandbox or Production | Which organization and base address. |
| AccessToken | string | required; never logged | Organization access token. |
| WebhookSecret | string | required; `whsec_` + base64; never logged | Standard Webhooks secret. |
| Products | `PlanMap` | required; unique codes and ids | Plan code + cycle, and product code, to product id. |
| Coupons | `CouponMap` | optional; unique codes and ids | Coupon code to discount id. |
| SuccessUrl | `Uri?` | optional; `https`, or `http` on localhost | Where Polar returns the customer after a hosted checkout. |
| EmbedOrigin | string? | optional; an origin | The app page's origin for embedded checkouts. |

### 4.3 Checkout Session Fields Used

| Field | Type | Constraints | Description |
| --- | --- | --- | --- |
| id | string | required | Polar's checkout id; the session id the app keeps. |
| status | string | `open`, `confirmed`, `succeeded`, `failed`, `expired` | Mapped by FR-CK-15. |
| url | string | required | Hosted page, or the address the embed script opens. |
| expires_at | timestamp | required | 24 hours after creation. |
| metadata | object | at most 50 pairs; keys 1–40 characters; values 1–500 characters | Carries the reference and its proof. |

### 4.4 Subscription Fields Used

| Field | Type | Constraints | Description |
| --- | --- | --- | --- |
| id | string | required | Subscription id. |
| customer_id | string | required | Polar's customer id. |
| status | string | one of nine documented statuses | Mapped by FR-SU-09. |
| product_id | string | required | Mapped back to a plan code and cycle. |
| seats | integer | optional | Quantity for seat-based products. |
| cancel_at_period_end | boolean | required | Canceling at period end. |
| current_period_end | timestamp | optional | Period end, and the cancellation date when canceling. |
| trial_end | timestamp | optional | Trial end. |
| metadata | object | copied from the checkout | Reference and proof. |

### 4.5 Order Fields Used

| Field | Type | Constraints | Description |
| --- | --- | --- | --- |
| id | string | required | Order id; the purchase id. |
| customer_id | string | required | Polar's customer id. |
| billing_reason | string | `purchase` for a one-off | Tells a purchase from a renewal. |
| product_id | string | required | Mapped back to a product code. |
| amount and currency | integer, string | minor units; ISO 4217 | The fields are confirmed at implementation time (FR-WH-11). |
| metadata | object | copied from the checkout | Reference and proof. |

### 4.6 Webhook Delivery Fields Used

| Field | Type | Constraints | Description |
| --- | --- | --- | --- |
| webhook-id | header | required | Event id; Polar's deduplication key. |
| webhook-timestamp | header | Unix seconds | Checked against `now`. |
| webhook-signature | header | one or more `v1,<base64>` | HMAC-SHA256 signatures. |
| type | payload string | required | Event type, such as `subscription.updated` or `order.paid`. |
| timestamp | payload timestamp | required | When the event occurred. |
| data | payload object | required | The subscription, order or other object. |

---

## 5. Public API Surface

### 5.1 .NET API

| Member | Description | Requirement |
| --- | --- | --- |
| `AddPolarBilling(IServiceCollection, Func<string,string?> read, string prefix, PolarRegistrationOptions? options)` | Reads, validates and registers. | FR-RG-01, FR-RG-03 – FR-RG-14 |
| `AddPolarBilling(IServiceCollection, PolarOptions options, PolarRegistrationOptions? registration)` | Registers ready options. | FR-RG-02 |
| `PolarRegistrationOptions` | The app's plan codes and `ReferenceProofOptions`. | FR-RG-08, FR-RG-14 |
| `PolarOptions`, `PolarEnvironments` | The validated settings. | FR-RG-03 – FR-RG-12 |
| `PolarBillingProvider : IBillingProvider` (`Name` = `polar`) | Every contract operation. | FR-CK-*, FR-SU-*, FR-PP-*, FR-WH-* |

### 5.2 Polar API Calls

| Method | Path | Description | Requirement |
| --- | --- | --- | --- |
| POST | `/checkouts/` | Create a checkout session. | FR-CK-04 |
| GET | `/checkouts/{id}` | Read a checkout, for its state or a cancellation. | FR-CK-15, FR-CK-17 |
| PATCH | `/subscriptions/{id}` | Change product, change seats, or revoke. | FR-SU-02, FR-SU-04, FR-SU-05 |
| GET | `/subscriptions/{id}` | Read a subscription. | FR-SU-06 |
| POST | `/customer-sessions/` | Create a customer portal session. | FR-PP-01 |
| GET | `/products/{id}` | Read a product and its price. | FR-PP-03 |

Paths are relative to the environment's base address (FR-RG-04). Webhooks are received by the app and
passed to `ReadWebhook`; the package exposes no endpoint.

---

## 6. Non-Functional Requirements

| ID | Category | Requirement |
| --- | --- | --- |
| NFR-01 | Security | The system shall never log the access token, the webhook secret, a request or response body, a reference, or a path with real ids. |
| NFR-02 | Security | The system shall compare every signature in constant time. |
| NFR-03 | Reliability | The system shall never throw from a provider call or a webhook reading for anything Polar or the network does. |
| NFR-04 | Performance | The system shall make at most one Polar call per operation, except the price read, which makes one per configured product. No other latency or throughput target is set for the first version. |
| NFR-05 | Compatibility | The system shall depend only on ArturRios.Billing, the .NET extension libraries and .NET itself, as listed in the [Technology Stack Document](Technology%20Stack%20Document.md). |
| NFR-06 | Maintainability | The system shall document every public member with XML documentation. |
| NFR-07 | Testability | The system shall verify webhooks against the `now` it is given, never the system clock. |
| NFR-08 | Operability | The system shall not retry a call Polar rate-limits; it answers Unavailable and leaves retrying to the app. |
| NFR-09 | Conformance | The system shall pass the ArturRios.Billing.Testing conformance kit, declaring the hosted and embedded styles, no checkout cancellation, Polar's documented statuses, and a 5-minute webhook tolerance. |

---

## 7. Authorization Matrix

The package has no users or roles: the consuming app holds every operation. What stands in for
authorization is a credential check on each side.

| Operation | Access token | Webhook secret | Reference proof |
| --- | --- | --- | --- |
| Checkout, subscription, portal and price calls | ✅ required on every call | ❌ not used | ⚠️ sent with every checkout |
| Reading a webhook | ❌ not used | ✅ required to authenticate | ⚠️ required to report a reference |

Legend: ✅ required · ⚠️ applies under the stated condition · ❌ not involved.

---

## 8. Checkout and Subscription Lifecycle

```mermaid
flowchart TD
    A[App starts a checkout] --> B{Request valid and codes mapped?}
    B -->|No| R[Rejected with a library error code]
    B -->|Yes| C[Polar checkout: open]
    C --> D{Customer pays?}
    D -->|Confirms| E[confirmed: Processing]
    E -->|Payment succeeds| F[succeeded: Paid]
    E -->|Payment fails| G[failed: Failed]
    D -->|24 hours pass| H[expired: Expired]
    F --> I{Kind}
    I -->|Subscription| J[Subscription created, metadata copied]
    I -->|Purchase| K[Order paid, metadata copied]
    J --> L{Later}
    L -->|Plan or seat change| J
    L -->|App cancels| M[revoke: canceled]
    L -->|Payments fail| N[past_due, then unpaid or canceled]
```

The app's cancel never ends a Polar checkout: Polar has no such call, so the package reports
NotCancelable with the expiry, AlreadyExpired or AlreadyPaid. Nothing is deleted: the package stores
nothing, and Polar keeps its own records.

---

## 9. Traceability

| Feature | Requirements |
| --- | --- |
| F-01 Registration and settings | FR-RG-01 through FR-RG-17 |
| F-02 Checkouts | FR-CK-01 through FR-CK-23 |
| F-03 Subscriptions | FR-SU-01 through FR-SU-16 |
| F-04 Portal and prices | FR-PP-01 through FR-PP-07 |
| F-05 Webhooks | FR-WH-01 through FR-WH-13 |
| F-06 Polar API client | FR-HT-01 through FR-HT-11 |

| Business Rule | Realized by |
| --- | --- |
| BR-01 | FR-RG-03, FR-RG-04 |
| BR-02 | FR-RG-06, FR-RG-07, FR-RG-08, FR-CK-02, FR-CK-03, FR-SU-01 |
| BR-03 | FR-RG-01, FR-RG-05 |
| BR-04 | FR-HT-03, FR-HT-04, FR-HT-06, FR-HT-07 |
| BR-05 | FR-WH-04, FR-WH-05, FR-WH-06, FR-WH-07 |
| BR-06 | FR-SU-09 |
| BR-07 | FR-SU-10 |
| BR-08 | FR-CK-15, FR-CK-16 |
| BR-09 | FR-CK-17, FR-CK-18, FR-CK-19, FR-CK-20, FR-CK-21 |
| BR-10 | FR-SU-02 |
| BR-11 | FR-SU-05 |
| BR-12 | FR-SU-06, FR-SU-07, FR-SU-08 |
| BR-13 | FR-CK-05, FR-WH-13 |
| BR-14 | FR-WH-11, FR-WH-12 |
| BR-15 | FR-CK-11, FR-CK-12, FR-CK-14 |
| BR-16 | FR-RG-05, FR-RG-13 |
| BR-17 | FR-RG-12, FR-RG-16, FR-WH-05 |
| BR-18 | FR-RG-09, FR-CK-07, FR-CK-08 |
| BR-19 | FR-CK-10, FR-SU-11 |
| BR-20 | FR-CK-09, FR-SU-04, FR-SU-12 |
| BR-21 | FR-RG-11, FR-CK-12, FR-CK-13 |
| BR-22 | FR-HT-04 |
| BR-23 | FR-HT-11, FR-CK-23, FR-SU-05, FR-SU-16, FR-PP-04 |

| Area code | Area |
| --- | --- |
| RG | Registration and settings |
| CK | Checkouts |
| SU | Subscriptions |
| PP | Portal and prices |
| WH | Webhooks |
| HT | Polar API client |
