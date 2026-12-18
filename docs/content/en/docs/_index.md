---
title: Documentation
linkTitle: Documentation
weight: 20
description: >-
  Polar for ArturRios.Billing: the billing provider .NET apps sell through Polar, a merchant of record, with.
---

`ArturRios.Billing.Polar` is `ArturRios.Billing`'s `IBillingProvider` on Polar's REST API: checkouts,
subscriptions, the customer portal and Polar's Standard Webhooks. Polar is the merchant of record: it sells to the
customer and handles sales tax and VAT.

> The package has no code yet: its first use case, registering the provider, comes next, and it is not on nuget.org
> until its first release. The
> [specifications](https://git.techcraftsmen.net/artur-rios/dotnet-billing-polar/src/branch/develop/docs/requirements)
> are the reference for how it behaves.

## Requirements

- .NET 10.0 or later
- A Polar organization (sandbox first), with an organization access token and a webhook endpoint's secret

## Installation

Once released:

```bash
dotnet add package ArturRios.Billing.Polar
```
