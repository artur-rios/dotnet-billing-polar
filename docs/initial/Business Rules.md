# Business Rules — ArturRios.Billing.Polar

The rules of `ArturRios.Billing` (its `docs/initial/Business Rules.md`) all apply here. These are the
rules specific to Polar. The Polar facts below were checked against Polar's documentation
(<https://polar.sh/docs>, API version 2026-10) on 2026-12-10; the requirements re-check each one before
it becomes a requirement.

## Domain Entities

| Entity | What it represents |
|---|---|
| **Polar environment** | Which Polar organization the API talks to: Sandbox or Production, each with its own token, products and dashboard. |
| **Polar settings** | Environment, access token, webhook secret and product-id map, read under the app's prefix. |
| **Product** | Polar's catalogue item. A recurring product carries one fixed billing interval, so a monthly and a yearly plan are two products. A one-off product has no interval. |
| **Checkout session** | Polar's checkout for one or more products, with a hosted URL and an expiry. |
| **Subscription** | Polar's subscription, read and changed by id. |
| **Customer session** | A Polar customer-portal session, with its portal URL. |
| **Discount** | Polar's coupon, applied at checkout. |
| **Order** | Polar's record of a payment; a one-off purchase is reported from it. |
| **Webhook** | Polar's signed event, under the Standard Webhooks headers. |
| **Metadata** | The checkout's key-value data, carrying the reference and its proof, returned on what the checkout creates. |

## Relationships

| From | To | Cardinality |
|---|---|---|
| Plan code + cycle, or product code | Polar product id | exactly one, each way |
| Checkout session | Product | the one product the plan, cycle or product code maps to |
| Checkout session | Subscription or order | zero or one, once paid |
| Subscription | Customer | one |
| Webhook | Subscription or order | zero or one |

## Rules

| ID | Rule | Rationale |
|---|---|---|
| BR-01 | The environment is `sandbox` or `production`; nothing else is accepted. | Two organizations, nothing in between. |
| BR-02 | Each plan code and cycle maps to its own Polar product id, and each one-off product code to one product id; a product id appears once in the map. | Polar fixes the interval on the product: "The billing cycle is fixed once the product is created." |
| BR-03 | Settings are read under the app's prefix: `{PREFIX}_POLAR_ENVIRONMENT`, `_ACCESS_TOKEN`, `_WEBHOOK_SECRET`, `_PRODUCT_IDS`, `_COUPON_IDS`, `_SUCCESS_URL` and `_EMBED_ORIGIN`. | The core's prefix rule. |
| BR-04 | A Polar answer maps to the contract's outcomes as the Paddle package's does: 2xx Ok; 4xx Rejected with Polar's error code; 5xx, a timeout, a network failure, or a 2xx that is not what was asked Unavailable. | The Paddle package is the pattern. |
| BR-05 | A webhook is authentic only when its Standard Webhooks signature verifies under the webhook secret and its timestamp is within the tolerance of `now`. Every signature in the header is compared in constant time; an unparsable header is invalid and never throws. | Same guarantees as the Paddle package. |
| BR-06 | Every subscription status Polar documents maps one to one: `incomplete` Incomplete, `incomplete_expired` IncompleteExpired, `trialing` Trialing, `trial_ended` TrialEnded, `active` Active, `past_due` PastDue, `unpaid` Unpaid, `paused` Paused, `canceled` Canceled; any other status Unknown. The raw status is kept. | The core's full state set, with nothing left out. |
| BR-07 | A subscription set to cancel at period end, which Polar keeps `active`, is reported Active and canceling at period end, with the date. | Polar labels it "Canceling" without changing its status. |
| BR-08 | A checkout's status maps: `open` Open; `confirmed` Processing; `succeeded` Paid; `failed` Failed; `expired` Expired. | Polar's `confirmed` "is not indicative of the payment's success status". |
| BR-09 | Polar has no way to cancel or expire a checkout session; it expires on its own. Cancelling an open or confirmed checkout answers NotCancelable with the session's `expires_at`; an expired one answers AlreadyExpired; a succeeded one AlreadyPaid. | The owner's rule: the expiration is always reported, never hidden behind Ok. |
| BR-10 | A plan change updates the subscription's product, prorated and charged at once (`invoice`), the closest match to the Paddle package's immediate proration. | The Paddle package is the pattern. |
| BR-11 | Cancelling a subscription revokes it at once. | The contract's cancel is immediate. |
| BR-12 | Only a documented `canceled` status answers Canceled when the app asks whether a subscription is canceled; any status Polar does not document is Unavailable. | The core's BR-13. |
| BR-13 | The reference and its proof travel in the checkout's metadata; the reference is reported only when its proof verifies. | The core's signing rule. |
| BR-14 | A paid one-off order (`order.paid`) is reported as a purchase; any other event carries neither a subscription nor a purchase. | One-off purchases are part of the first version. |
| BR-15 | In the hosted style the checkout address is Polar's hosted checkout URL; in the embedded style it is the same `url`, opened by Polar's embed script on the app's page. | Both styles, chosen by the app. |
| BR-16 | A setting that is missing or wrong fails start-up, naming the setting and never its value. Registering makes no network call. | Same as the Paddle package. |
| BR-17 | The webhook secret is verified by the Standard Webhooks scheme of secrets generated from 8 September 2026; an older secret, signed by Polar's legacy scheme, is not supported, and the README says to regenerate it. | Polar's signing depends on when the secret was generated; one scheme keeps the verifier simple. |
| BR-18 | A coupon is applied by its Polar `discount_id`, looked up in the coupon map; a checkout may also allow discount codes on Polar's page (`allow_discount_codes`). | Polar's API takes the discount's id. |
| BR-19 | Trials come from the Polar product's trial settings; the package reports them and sets none per checkout. | The core's trial rule. |
| BR-20 | A quantity is Polar's `seats`, which only seat-based products accept; a quantity above one for any other product is Rejected. A seat change is its own call, apart from a plan change. | Polar's update body takes one kind of change at a time. |
| BR-21 | The embedded style needs `_EMBED_ORIGIN`, sent as the checkout's `embed_origin`, and returns the checkout's `url` for Polar's embed script; without it, an embedded request is Rejected. | Polar embeds only on registered origins. |
| BR-22 | Polar's error bodies carry an `error` code and a `detail`; a Rejected result carries the `error` code. | The contract's error code. |
| BR-23 | Polar's API documents no idempotency key header (checked 2026-12-12), so the package checks the app's key and sends none, keeping each call harmless to repeat as the core's BR-47 describes: a repeated checkout leaves a second open checkout that expires unpaid, and a repeated change or cancellation changes nothing again. A checkout with a customer email and no customer id sends it as `customer_email`. A subscription is cancelled at once with `revoke: true`, or at the end of its period with `cancel_at_period_end: true`. A product carries at most one fixed price, so each price is reported in its one currency. | The core's BR-47, BR-48 and BR-49, on Polar's own fields. |

## Validation Constraints

| Field | Constraints |
|---|---|
| `_ENVIRONMENT` | Required; `sandbox` or `production`, case-insensitive. |
| `_ACCESS_TOKEN` | Required; never logged. |
| `_WEBHOOK_SECRET` | Required; never logged. |
| `_PRODUCT_IDS` | Required; well-formed entries; no repeated plan code or product id; covers the app's plan codes when given. |
| `_COUPON_IDS` | Optional; well-formed entries; no repeated code or discount id. |
| `_SUCCESS_URL` | Optional; absolute `https`, or `http` on localhost. |
| `_EMBED_ORIGIN` | Optional; required for the embedded style; an origin (scheme, host, port). |

## Permissions

None beyond the core's: the webhook signature and the reference proof.

## Lifecycle

- **Checkout session:** `open` → `confirmed` → `succeeded` or `failed`; `open` → `expired` after 24
  hours. It cannot be canceled.
- **Subscription:** `incomplete` → `active` or `incomplete_expired`; `trialing` → `active` or
  `trial_ended`; `active` ⇄ `past_due` → `unpaid` or `canceled`; `active` ⇄ `paused`; revoked →
  `canceled` at once. Each is reported, never acted on, by the package.
- **Deletion:** not applicable; the package stores nothing.

## Prohibitions

- Never log the access token, the webhook secret, a body, or a real path with ids.
- Never use a live token in tests; manual tests use the sandbox.
- Never let an SDK type, if one is used, into the neutral contract.
- Never report a checkout as canceled when Polar has not ended it.
