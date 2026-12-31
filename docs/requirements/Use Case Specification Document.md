# Use Case Specification Document — ArturRios.Billing.Polar

## 1. Introduction

### 1.1 Purpose

This document specifies the use cases for **ArturRios.Billing.Polar**. Each use case describes actor
interactions, preconditions, postconditions, main flows, and alternative/exception flows.

Every id in these flows — checkout, subscription, customer, product, discount, order — is Polar's own
id, carried as an opaque string; the reference is the app's own identifier (see
[System Requirements Document](System%20Requirements%20Document.md) §4.0). Where a step says a Polar
detail is *confirmed against Polar's documentation*, the implementer checks it before writing the code
for that step, and records any difference in the README and the requirements.

The numbering UC-01 to UC-11 is the same in the Paddle, Polar and Stripe packages.

### 1.2 Actors

| Actor | Description |
| --- | --- |
| **Consuming app** | The .NET API that registers the package and calls `IBillingProvider`. It holds every operation; there are no roles. |
| **App operator** | Whoever sets the app's `{PREFIX}_POLAR_*` settings and configures Polar's dashboard, following the README. |
| **Polar** | The external payment provider: answers the package's API calls and sends signed webhooks to the app. |

### 1.3 Use Case Overview

```mermaid
graph LR
    subgraph Actors
        APP(("Consuming app"))
        OPS(("App operator"))
        POLAR(("Polar"))
    end

    subgraph "Registration and settings"
        UC01[UC-01: Register the provider]
    end

    subgraph "Checkouts"
        UC02[UC-02: Start a checkout]
        UC03["UC-03: Read a checkout's state"]
        UC04[UC-04: Cancel a checkout]
    end

    subgraph "Subscriptions"
        UC05["UC-05: Change a subscription's plan"]
        UC06["UC-06: Change a subscription's quantity"]
        UC07[UC-07: Cancel a subscription]
        UC08[UC-08: Read whether a subscription is canceled]
    end

    subgraph "Portal and prices"
        UC09[UC-09: Open the customer portal]
        UC10[UC-10: Read prices]
    end

    subgraph "Webhooks"
        UC11[UC-11: Read a webhook]
    end

    OPS --> UC01
    APP --> UC01
    APP --> UC02
    APP --> UC03
    APP --> UC04
    APP --> UC05
    APP --> UC06
    APP --> UC07
    APP --> UC08
    APP --> UC09
    APP --> UC10
    APP --> UC11
    UC02 --> POLAR
    UC03 --> POLAR
    UC04 --> POLAR
    UC05 --> POLAR
    UC06 --> POLAR
    UC07 --> POLAR
    UC08 --> POLAR
    UC09 --> POLAR
    UC10 --> POLAR
    POLAR --> UC11
```

---

## 2. Use Case Specifications

---

### UC-01: Register the provider

| Field | Value |
| --- | --- |
| **ID** | UC-01 |
| **Name** | Register the provider |
| **Actors** | Consuming app, App operator |
| **Description** | The app registers Polar as its `IBillingProvider` at start-up, from settings read under its own prefix, so a wrong setting stops the app before any customer reaches a checkout. |
| **Preconditions** | The operator has set up Polar following the README and set the app's `{PREFIX}_POLAR_*` settings. |
| **Postconditions** | `PolarBillingProvider` is registered as `IBillingProvider` with the name `polar`; no call was made to Polar. |
| **Requirements** | FR-RG-01, FR-RG-02, FR-RG-03, FR-RG-04, FR-RG-05, FR-RG-06, FR-RG-07, FR-RG-08, FR-RG-09, FR-RG-10, FR-RG-11, FR-RG-12, FR-RG-13, FR-RG-14, FR-RG-15, FR-RG-16, FR-RG-17 |

**Main Flow**

1. The app calls `AddPolarBilling` with its setting reader, its prefix and, optionally, its plan codes
   and `ReferenceProofOptions` — or with a ready `PolarOptions`.
2. The system reads `{PREFIX}_POLAR_ENVIRONMENT`, `_ACCESS_TOKEN`, `_WEBHOOK_SECRET`, `_PRODUCT_IDS`,
   `_COUPON_IDS`, `_SUCCESS_URL` and `_EMBED_ORIGIN`.
3. The system checks the environment and chooses the sandbox or production base address.
4. The system checks the webhook secret's form, confirmed against Polar's documentation.
5. The system reads the product-id map and the coupon map, checking that no code or id repeats and that
   the app's plan codes are all present.
6. The system checks the success URL and the embed origin when they are set.
7. The system registers the typed Polar client, without the factory's loggers, and
   `PolarBillingProvider` as `IBillingProvider`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | A required setting is missing or blank | Start-up fails, naming every missing setting and no value. |
| AF-02 | The environment is neither `sandbox` nor `production` | Start-up fails, naming the setting. |
| AF-03 | The webhook secret is not `whsec_` followed by base64 | Start-up fails, naming the setting; the README says to regenerate an older secret. |
| AF-04 | The product-id map is malformed, or repeats a code or a product id | Start-up fails, naming the setting and the repeated product id. |
| AF-05 | The app passed plan codes and the map lacks some | Start-up fails, naming the missing plan codes. |
| AF-06 | The coupon map is malformed, or repeats a code or a discount id | Start-up fails, naming the setting. |
| AF-07 | The success URL or the embed origin is set and malformed | Start-up fails, naming the setting. |

---

### UC-02: Start a checkout

| Field | Value |
| --- | --- |
| **ID** | UC-02 |
| **Name** | Start a checkout |
| **Actors** | Consuming app, Polar |
| **Description** | The app starts a Polar checkout for a subscription plan and cycle, or for a one-off product, in the hosted or embedded style, with an optional quantity, coupon and customer, carrying its signed reference. |
| **Preconditions** | UC-01 succeeded. |
| **Postconditions** | Polar holds an open checkout session whose metadata carries the reference and its proof; the app holds a `CheckoutSession` with its id, URL and expiry. |
| **Requirements** | FR-CK-01, FR-CK-02, FR-CK-03, FR-CK-04, FR-CK-05, FR-CK-06, FR-CK-07, FR-CK-08, FR-CK-09, FR-CK-10, FR-CK-11, FR-CK-12, FR-CK-13, FR-CK-14, FR-HT-01, FR-HT-02, FR-HT-03, FR-HT-04, FR-HT-05, FR-HT-06, FR-HT-07, FR-HT-08, FR-HT-09, FR-HT-10, FR-CK-23, FR-HT-11 |

**Main Flow**

1. The app calls `CreateCheckoutAsync` with a `CheckoutRequest`.
2. The system validates the request with `CheckoutRequestValidator`.
3. The system resolves the plan code and cycle, or the product code, to a Polar product id.
4. The system resolves the coupon code, if any, to a discount id.
5. The system signs the reference and builds the metadata.
6. The system sends `POST /checkouts/` with the product, metadata, customer id, discount id,
   `allow_discount_codes`, seats when the quantity is above one, and `success_url` (hosted) or
   `embed_origin` (embedded), naming the pinned API version with the access token.
7. Polar answers with the checkout.
8. The system answers Ok with a `CheckoutSession`: the checkout's id, the style, its `url` and its
   `expires_at`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The request is invalid (reference missing or over 200 characters, quantity below one, kind and cycle incoherent) | Rejected with the validator's `billing.` code; Polar is not called. |
| AF-02 | The plan code and cycle, or the product code, is not in the product-id map | Rejected `billing.unknown_plan` or `billing.unknown_product`; Polar is not called. |
| AF-03 | The coupon code is not in the coupon map | Rejected `billing.unknown_coupon`; Polar is not called. |
| AF-04 | The style is embedded and `_EMBED_ORIGIN` is not set | Rejected `billing.style_not_configured`; Polar is not called. |
| AF-05 | Polar refuses the checkout (4xx other than 429), for example seats on a product without seat-based pricing or a discount it will not apply | Rejected with Polar's `error` code, or no code for a 422 validation answer; Polar's exact error for a refused discount is confirmed against its documentation. |
| AF-06 | Polar rate-limits the call (429) | Unavailable. |
| AF-07 | Polar fails (5xx), times out after 15 seconds, or cannot be reached | Unavailable; the method, path template and status are logged. |
| AF-08 | Polar answers 2xx without a usable checkout | Unavailable. |
| AF-09 | The caller cancels its token | The `OperationCanceledException` propagates. |
| AF-10 | The idempotency key is missing or longer than 255 characters | Rejected with the core's code; Polar is not called. |
| AF-11 | The request carries a customer email and no customer id | The checkout is created with that `customer_email`; with a customer id, no email is sent. |
| AF-12 | The app repeats the call with the same key after a timeout | Polar takes no key, so a second checkout is opened; the first never reached the customer and expires unpaid (BR-23). |

---

### UC-03: Read a checkout's state

| Field | Value |
| --- | --- |
| **ID** | UC-03 |
| **Name** | Read a checkout's state |
| **Actors** | Consuming app, Polar |
| **Description** | The app asks where a checkout it started stands, so it can decide whether a new checkout may start. |
| **Preconditions** | UC-01 succeeded; the app holds a checkout id from UC-02. |
| **Postconditions** | The app holds the checkout's neutral state and Polar's raw status. |
| **Requirements** | FR-CK-15, FR-CK-16 |

**Main Flow**

1. The app calls `GetCheckoutStateAsync` with the checkout id.
2. The system sends `GET /checkouts/{id}`.
3. The system maps the status: `open` Open, `confirmed` Processing, `succeeded` Paid, `failed` Failed,
   `expired` Expired.
4. The system answers Ok with a `CheckoutStatus` holding the state and the raw status.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | Polar does not know the checkout (404) | Rejected with Polar's `error` code. |
| AF-02 | Polar answers a status it does not document | Unavailable; the path template and status are logged. |
| AF-03 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |

---

### UC-04: Cancel a checkout

| Field | Value |
| --- | --- |
| **ID** | UC-04 |
| **Name** | Cancel a checkout |
| **Actors** | Consuming app, Polar |
| **Description** | The app asks to cancel a checkout it no longer wants paid. Polar cannot cancel a checkout, so the system reports how the checkout stands and, while it can still be paid, when it expires. |
| **Preconditions** | UC-01 succeeded; the app holds a checkout id from UC-02. |
| **Postconditions** | The app knows whether the checkout can still be paid and until when; Polar's checkout is unchanged. |
| **Requirements** | FR-CK-17, FR-CK-18, FR-CK-19, FR-CK-20, FR-CK-21, FR-CK-22, FR-HT-11 |

**Main Flow**

1. The app calls `CancelCheckoutAsync` with the checkout id.
2. The system sends `GET /checkouts/{id}` and sends no change.
3. The checkout is `open` or `confirmed`.
4. The system answers Ok with `CheckoutCancellation` NotCancelable and the checkout's `expires_at`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The checkout is `failed` | Ok, NotCancelable with `expires_at`. |
| AF-02 | The checkout is `expired` | Ok, AlreadyExpired. |
| AF-03 | The checkout is `succeeded` | Ok, AlreadyPaid. |
| AF-04 | Polar answers a status it does not document | Unavailable. |
| AF-05 | Polar does not know the checkout (404) | Rejected with Polar's `error` code. |
| AF-06 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |
| AF-07 | The idempotency key is missing or longer than 255 characters | Rejected with the core's code; Polar is not called. |

---

### UC-05: Change a subscription's plan

| Field | Value |
| --- | --- |
| **ID** | UC-05 |
| **Name** | Change a subscription's plan |
| **Actors** | Consuming app, Polar |
| **Description** | The app moves a subscription to another plan or cycle, prorated and charged at once. |
| **Preconditions** | UC-01 succeeded; the app holds a subscription id. |
| **Postconditions** | Polar's subscription is on the product of the new plan and cycle. |
| **Requirements** | FR-SU-01, FR-SU-02, FR-HT-11 |

**Main Flow**

1. The app calls `ChangePlanAsync` with the subscription id, plan code and cycle.
2. The system resolves the plan code and cycle to a product id.
3. The system sends `PATCH /subscriptions/{id}` with `product_id` and `proration_behavior` `invoice`.
4. The system answers Ok `true`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The plan code and cycle are not in the map | Rejected `billing.unknown_plan`; Polar is not called. |
| AF-02 | Polar refuses the change — the subscription is canceled, locked, or does not exist, or the product is not recurring | Rejected with Polar's `error` code. |
| AF-03 | Polar's charge fails (402) | Rejected with Polar's `error` code. |
| AF-04 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |
| AF-05 | The idempotency key is missing or longer than 255 characters | Rejected with the core's code; Polar is not called. |

---

### UC-06: Change a subscription's quantity

| Field | Value |
| --- | --- |
| **ID** | UC-06 |
| **Name** | Change a subscription's quantity |
| **Actors** | Consuming app, Polar |
| **Description** | The app changes how many seats a seat-based subscription has, prorated and charged at once. |
| **Preconditions** | UC-01 succeeded; the app holds the id of a subscription to a seat-based product. |
| **Postconditions** | Polar's subscription has the new number of seats. |
| **Requirements** | FR-SU-03, FR-SU-04, FR-HT-11 |

**Main Flow**

1. The app calls `ChangeQuantityAsync` with the subscription id and the quantity.
2. The system checks the quantity is at least one.
3. The system sends `PATCH /subscriptions/{id}` with `seats` and `proration_behavior` `invoice`, as a
   call of its own.
4. The system answers Ok `true`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The quantity is below one | Rejected `billing.quantity_invalid`; Polar is not called. |
| AF-02 | The product has no seat-based pricing, or the seats are outside its limits | Rejected with Polar's `error` code, or no code for a 422 validation answer. |
| AF-03 | Polar refuses for the subscription's state (canceled, locked, unknown) | Rejected with Polar's `error` code. |
| AF-04 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |
| AF-05 | The idempotency key is missing or longer than 255 characters | Rejected with the core's code; Polar is not called. |

---

### UC-07: Cancel a subscription

| Field | Value |
| --- | --- |
| **ID** | UC-07 |
| **Name** | Cancel a subscription |
| **Actors** | Consuming app, Polar |
| **Description** | The app cancels a subscription at once, so Polar takes no further payment, or at the end of its period, so the customer keeps what was paid for. |
| **Preconditions** | UC-01 succeeded; the app holds a subscription id. |
| **Postconditions** | Polar's subscription is `canceled`. |
| **Requirements** | FR-SU-05, FR-SU-16, FR-HT-11 |

**Main Flow**

1. The app calls `CancelSubscriptionAsync` with the subscription id, Immediately, and an idempotency key.
2. The system confirms against Polar's documentation whether the update call with `revoke: true` or the
   separate revoke endpoint is the documented way to revoke at once.
3. The system sends `PATCH /subscriptions/{id}` with `revoke: true`.
4. The system answers Ok `true`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The subscription is already canceled (`AlreadyCanceledSubscription`) | Rejected with that code; the app may confirm with UC-08. |
| AF-02 | Polar refuses for another reason (inactive, locked, unknown) | Rejected with Polar's `error` code. |
| AF-03 | Polar rate-limits, fails, times out or cannot be reached | Unavailable; the app may retry or confirm with UC-08. |
| AF-04 | The app asks AtPeriodEnd | The system sends `PATCH /subscriptions/{id}` with `cancel_at_period_end: true` and answers Ok `true`; the subscription stays `active` until its period ends. |
| AF-05 | The idempotency key is missing or longer than 255 characters | Rejected with the core's code; Polar is not called. |

---

### UC-08: Read whether a subscription is canceled

| Field | Value |
| --- | --- |
| **ID** | UC-08 |
| **Name** | Read whether a subscription is canceled |
| **Actors** | Consuming app, Polar |
| **Description** | The app asks whether Polar has canceled a subscription — typically after a refused or failed cancel — and only Polar's own `canceled` answers Canceled. |
| **Preconditions** | UC-01 succeeded; the app holds a subscription id. |
| **Postconditions** | The app knows whether Polar may still charge the subscription. |
| **Requirements** | FR-SU-06, FR-SU-07, FR-SU-08 |

**Main Flow**

1. The app calls `GetSubscriptionStateAsync` with the subscription id.
2. The system sends `GET /subscriptions/{id}`.
3. The status is `canceled`.
4. The system answers Ok Canceled.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | The status is any other documented status | Ok, NotCanceled. |
| AF-02 | The status is one Polar does not document | Unavailable; the path template and status are logged. |
| AF-03 | Polar refuses the read with a 4xx, as when it does not know the subscription (404) | Unavailable: a subscription that cannot be read is never reported as refused or canceled (core BR-13). |
| AF-04 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |

---

### UC-09: Open the customer portal

| Field | Value |
| --- | --- |
| **ID** | UC-09 |
| **Name** | Open the customer portal |
| **Actors** | Consuming app, Polar |
| **Description** | The app sends a customer to Polar's customer portal to manage payment methods, invoices and subscriptions. |
| **Preconditions** | UC-01 succeeded; the app holds the customer's Polar id. |
| **Postconditions** | The app holds a portal URL for that customer. |
| **Requirements** | FR-PP-01, FR-PP-02 |

**Main Flow**

1. The app calls `CreatePortalSessionAsync` with the customer id and, optionally, a subscription id.
2. The system sends `POST /customer-sessions/` with `customer_id`; a subscription id is not sent.
3. The system answers Ok with the `customer_portal_url`.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | Polar does not know the customer | Rejected with Polar's `error` code. |
| AF-02 | Polar answers 2xx without a portal URL | Unavailable. |
| AF-03 | Polar rate-limits, fails, times out or cannot be reached | Unavailable. |

---

### UC-10: Read prices

| Field | Value |
| --- | --- |
| **ID** | UC-10 |
| **Name** | Read prices |
| **Actors** | Consuming app, Polar |
| **Description** | The app reads what every configured plan and cycle, and every one-off product, costs, to show it before checkout. |
| **Preconditions** | UC-01 succeeded. |
| **Postconditions** | The app holds one `Price` per entry of the product-id map. |
| **Requirements** | FR-PP-03, FR-PP-04, FR-PP-05, FR-PP-06, FR-PP-07 |

**Main Flow**

1. The app calls `GetPricesAsync`.
2. The system sends `GET /products/{id}` for every product in the product-id map.
3. For each, the system reads the fixed price — or, for a seat-based product, the price per seat, from
   the field confirmed against Polar's documentation.
4. The system answers Ok with a `Price` per entry: code, cycle, and one amount in minor units with its currency in upper
   case.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | A product's price has a form the system does not read (custom or free pricing) | Unavailable for the whole read; the path template is logged. |
| AF-02 | A product read is Rejected (the product does not exist or is archived) | Rejected for the whole read, with Polar's `error` code. |
| AF-03 | A product read is Unavailable | Unavailable for the whole read. |

---

### UC-11: Read a webhook

| Field | Value |
| --- | --- |
| **ID** | UC-11 |
| **Name** | Read a webhook |
| **Actors** | Polar, Consuming app |
| **Description** | Polar sends a signed webhook to the app's endpoint; the app passes its headers, body and the current time to the system, which authenticates it and reads it into a neutral event. Acting on it is the app's job. |
| **Preconditions** | UC-01 succeeded; the operator registered the app's endpoint in Polar with a secret generated from 8 September 2026. |
| **Postconditions** | The app holds a `WebhookReading`: Invalid, Unreadable, or an Event with its subscription or purchase. |
| **Requirements** | FR-WH-01, FR-WH-02, FR-WH-03, FR-WH-04, FR-WH-05, FR-WH-06, FR-WH-07, FR-WH-08, FR-WH-09, FR-WH-10, FR-WH-11, FR-WH-12, FR-WH-13, FR-SU-09, FR-SU-10, FR-SU-11, FR-SU-12, FR-SU-13, FR-SU-14, FR-SU-15 |

**Main Flow**

1. Polar posts a webhook to the app; the app calls `ReadWebhook` with the headers, the raw body and
   `now`.
2. The system reads the `webhook-id`, `webhook-timestamp` and `webhook-signature` headers in any case.
3. The system checks the timestamp is within 5 minutes of `now` (tolerance confirmed against Polar's
   documentation).
4. The system computes the HMAC-SHA256 of `"{id}.{timestamp}.{body}"` and compares it, in constant
   time, with every `v1` signature in the header.
5. The system parses the payload and reads its `type`, `timestamp` and `data` (fields confirmed
   against Polar's documentation).
6. For a `subscription.*` event, the system reads the subscription: neutral state, raw status, plan code
   and cycle, seats, trial end, period end, canceling at period end.
7. The system verifies the reference proof in the metadata and reports the reference when it verifies.
8. The system answers an Event with the event id, type, time and subscription.

**Alternative Flows**

| ID | Condition | Outcome |
| --- | --- | --- |
| AF-01 | A header is missing, the timestamp is malformed or outside the tolerance, or no signature matches | Invalid; nothing throws. |
| AF-02 | The request is authentic but its body is not JSON, or lacks `type` or `data` | Unreadable. |
| AF-03 | The event is `order.paid` for an order whose `billing_reason` is `purchase` | An Event with a purchase: order id, customer id, product code, quantity, amount, currency and verified reference (fields confirmed against Polar's documentation). |
| AF-04 | The event is any other type, including `order.paid` for a subscription and `checkout.*` | An Event with neither a subscription nor a purchase. |
| AF-05 | The metadata has no proof, or a proof that does not verify | The event is reported with no reference. |
| AF-06 | The subscription's product id is not in the map | The subscription is reported with no plan code or cycle. |
| AF-07 | The subscription's status is one Polar does not document | The subscription is reported Unknown, with its raw status. |

---

## 3. Use Case — Requirements Traceability

| Use Case | Requirements |
| --- | --- |
| UC-01: Register the provider | FR-RG-01 through FR-RG-17 |
| UC-02: Start a checkout | FR-CK-01 through FR-CK-14, FR-HT-01 through FR-HT-10, FR-CK-23, FR-HT-11 |
| UC-03: Read a checkout's state | FR-CK-15, FR-CK-16 |
| UC-04: Cancel a checkout | FR-CK-17 through FR-CK-22, FR-HT-11 |
| UC-05: Change a subscription's plan | FR-SU-01, FR-SU-02, FR-HT-11 |
| UC-06: Change a subscription's quantity | FR-SU-03, FR-SU-04, FR-HT-11 |
| UC-07: Cancel a subscription | FR-SU-05, FR-SU-16, FR-HT-11 |
| UC-08: Read whether a subscription is canceled | FR-SU-06, FR-SU-07, FR-SU-08 |
| UC-09: Open the customer portal | FR-PP-01, FR-PP-02 |
| UC-10: Read prices | FR-PP-03 through FR-PP-07 |
| UC-11: Read a webhook | FR-WH-01 through FR-WH-13, FR-SU-09 through FR-SU-15 |

The Polar API client requirements (FR-HT-01 to FR-HT-10) are built with UC-02, the first use case that
calls Polar, and every later use case that calls Polar goes through them.

---

## 4. State Diagrams

### 4.1 Checkout Session Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Open : POST /checkouts/
    Open --> Processing : customer confirms (confirmed)
    Processing --> Paid : payment succeeds (succeeded)
    Processing --> Failed : payment fails (failed)
    Open --> Expired : 24 hours pass (expired)
    Paid --> [*]
    Failed --> [*]
    Expired --> [*]
```

The app's cancel does not appear: Polar has no transition for it.

### 4.2 Subscription Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Incomplete : first payment pending
    [*] --> Trialing : product has a trial
    Incomplete --> Active : payment confirmed
    Incomplete --> IncompleteExpired : payment never confirmed
    Trialing --> Active : trial converts
    Trialing --> TrialEnded : trial ends without a payment method
    Active --> PastDue : renewal fails
    PastDue --> Active : retry succeeds
    PastDue --> Unpaid : retries exhausted
    PastDue --> Canceled : retries exhausted
    Active --> Paused : paused
    Paused --> Active : resumed
    Active --> Canceled : revoked, or period ends after cancel_at_period_end
    Unpaid --> Canceled : canceled
    Canceled --> [*]
    IncompleteExpired --> [*]
    TrialEnded --> [*]
```

Polar's documentation disagrees on whether exhausted retries end in `unpaid` or `canceled`; both are
shown, and the package reports whichever status Polar sends.
