# Testing Specification Document — ArturRios.Billing.Polar

## 1. Purpose

This document defines **how a use case is tested once it has been implemented**. It is a standard to
be followed by any human or agent that builds tests for this package, so that every use case in the
[Use Case Specification Document](Use%20Case%20Specification%20Document.md) receives the same shape of
testing, with the same tools, naming, and structure.

The rule is simple:

> **After a use case is developed, tests are built for it in the same change — before it is
> considered done.** A use case without its tests is incomplete.

The tools and versions used are defined in the
[Technology Stack Document](Technology%20Stack%20Document.md); when the tests run in the delivery flow
is defined in the [Development Workflow Document](Development%20Workflow%20Document.md).

## 2. Testing philosophy

1. **Behavior-driven.** Tests describe *behavior* — what the app receives for what Polar answers — not
   implementation.
2. **Test at the right layer.** Settings, maps and request building are tested directly; every
   operation is tested through `PolarBillingProvider` against a stubbed Polar API; webhook reading is
   tested through `ReadWebhook` with signed sample bodies.
3. **Isolation.** No test reaches Polar or the network. Polar is replaced by `PolarStub`, built on the
   conformance kit's programmable `HttpMessageHandler`; the clock is the `now` each test passes.
4. **Realism in payloads.** Stub answers and webhook bodies are recorded JSON in Polar's own shapes,
   taken from Polar's documentation and the sandbox, so a mapping is tested against what Polar really
   sends.
5. **Conformance.** The `ArturRios.Billing.Testing` kit runs against the same stub, so the package is
   held to the contract the same way as every other provider.
6. **Same pattern every time.** The workflow in §8 is applied identically to every use case.

## 3. What to test for each use case

| Artifact produced | Test kind | Test location |
| --- | --- | --- |
| Setting reading and validation (`PolarOptions`, registration) | Unit | `tests/ArturRios.Billing.Polar.Tests/Registration/` |
| An operation of `PolarBillingProvider` | Unit, against `PolarStub` | `tests/ArturRios.Billing.Polar.Tests/Provider/` |
| Polar answer mapping in `PolarClient` (outcomes, timeouts, logging) | Unit, against `PolarStub` | `tests/ArturRios.Billing.Polar.Tests/Client/` |
| Webhook authentication and reading | Unit, with signed recorded bodies | `tests/ArturRios.Billing.Polar.Tests/Webhooks/` |
| The contract as a whole | Unit, the conformance kit's inherited tests | `tests/ArturRios.Billing.Polar.Tests/Conformance/` |

Deliberately untested: plain records with no behaviour beyond what the compiler checks, and the README
(reviewed by hand in the pull request). The neutral types themselves are tested in `ArturRios.Billing`.

## 4. Test project layout

The test tree mirrors the source tree; a production type `X` has its tests in `XTests`.

```
src/
├── ArturRios.Billing.Polar.sln
└── ArturRios.Billing.Polar.csproj
    ├── Registration/   PolarBillingRegistration, PolarOptions, PolarRegistrationOptions
    ├── Provider/       PolarBillingProvider
    ├── Client/         PolarClient
    └── Webhooks/       PolarWebhookReader, StandardWebhookSignature
tests/
└── ArturRios.Billing.Polar.Tests.csproj
    ├── Registration/   PolarBillingRegistrationTests, PolarOptionsTests
    ├── Provider/       PolarBillingProviderCheckoutTests, …SubscriptionTests, …PortalTests, …PriceTests
    ├── Client/         PolarClientTests, PolarHttpLoggingTests
    ├── Webhooks/       PolarWebhookReaderTests, StandardWebhookSignatureTests
    ├── Conformance/    PolarConformanceTests (derives from the kit)
    └── Support/        PolarStub, PolarPayloads (recorded JSON), PolarSigner
```

## 5. Naming & structure

Every test is named with the **Given-When-Then** pattern:

```
GivenAConfirmedCheckout_WhenItIsCanceled_ThenItIsNotCancelableUntilItExpires
```

Every test carries a category trait and its body follows the Given / When / Then shape:

```csharp
[Trait("Category", "Unit")]
public sealed class PolarBillingProviderCheckoutTests
{
    [Fact]
    public async Task GivenAConfirmedCheckout_WhenItIsCanceled_ThenItIsNotCancelableUntilItExpires()
    {
        // Given: Polar answers the checkout as confirmed, expiring at a known time
        var stub = PolarStub.Answering(PolarPayloads.Checkout("confirmed", expiresAt));
        var provider = PolarTestProvider.Create(stub);

        // When
        var result = await provider.CancelCheckoutAsync("chk_1", CancellationToken.None);

        // Then
        Assert.Equal(BillingOutcomes.Ok, result.Outcome);
        Assert.Equal(CheckoutCancellationStates.NotCancelable, result.Value!.State);
        Assert.Equal(expiresAt, result.Value.ExpiresAt);
        Assert.Empty(stub.Requests.Where(r => r.Method != HttpMethod.Get));
    }
}
```

## 6. Unit testing standard

### 6.1 Scope of a unit test

One test exercises one operation, or one setting rule, for one condition: the request the system sends
to the stub, and the result or reading it returns. A test never reaches the network, a real Polar
organization, or the system clock.

### 6.2 Test doubles

- **Polar** is `PolarStub`, built on the conformance kit's programmable `HttpMessageHandler`. It
  answers recorded JSON, status codes, timeouts and network failures, and records every request so a
  test can assert what was sent — and that nothing was sent for a refusal before any call.
- **Logs** are captured with the kit's log capture, which fails a test when a token, secret, body,
  reference or real id appears.
- **Time** is the `now` passed to `ReadWebhook`; webhooks are signed by `PolarSigner` at a chosen time.
- No mocking library is introduced.

### 6.3 Coverage per unit

For each operation or setting rule, walk:

- [ ] The happy path: the exact request sent (path, method, body fields, headers) and the result.
- [ ] Each library refusal before any call (`billing.` codes), asserting the stub received nothing.
- [ ] A 4xx answer with Polar's `error` code, a 422 without one, and a 404.
- [ ] A 429, a 5xx, a timeout and a network failure.
- [ ] A 2xx answer that is not what was asked.
- [ ] Every documented status the operation maps, one case each, and an undocumented one.
- [ ] For webhooks: valid signature, wrong signature, missing header, malformed header, timestamp just
      inside and just outside the tolerance on both sides, several signatures, unreadable body, valid
      and invalid reference proof, unmapped product id.
- [ ] For settings: every missing setting, every malformed one, a repeated code and id, and that the
      message names the setting and never its value.

## 7. Conformance testing standard

### 7.1 Scope

`PolarConformanceTests` derives from the kit's suite and supplies the provider fixture, `PolarStub`
behind the kit's stub interface, `PolarSigner` as the webhook signer, and the capability declaration:
hosted and embedded styles; no checkout cancellation; Polar's nine subscription statuses and five
checkout statuses with their neutral states; a 5-minute webhook tolerance; no idempotency keys taken
(BR-23), so the kit checks that a bad key is refused and expects no key at the stub. Every inherited
test must pass.

### 7.2 External dependencies

None. The kit programs `PolarStub` in neutral terms; no test calls Polar. Manual checks against Polar's
sandbox are made when a use case is implemented, with sandbox tokens only, and are not part of the
suite.

### 7.3 Coverage per entry point

The kit covers every contract operation's outcomes, the declared statuses, the reference proof,
settings and logging. A kit failure is fixed in the package, never by changing the declaration to
match a defect.

## 8. Per-use-case workflow

Apply this every time:

1. Read the use case's main flow and alternative flows, and the `FR-xx` it cites.
2. Record or update the Polar payloads the flows need in `Support/PolarPayloads`.
3. Write a failing test for the main flow, then make it pass.
4. Write a test for each `AF-xx`, and for each status the use case maps.
5. Run the conformance tests touching the operation.
6. Run the full suite and fix until it is green.

## 9. Running the suites

```bash
dotnet test src/ArturRios.Billing.Polar.sln
```

| Suite | Command |
| --- | --- |
| Unit (everything, conformance included) | `dotnet test src/ArturRios.Billing.Polar.sln --filter "Category=Unit"` |
| With coverage, as CI runs it | `ci/coverage.sh` |

Every test carries `[Trait("Category", "Unit")]`; the package has no host, so it has no `Functional`
tests. CI's `test` check fails on a test with no category, and its `coverage` check fails when any
test is skipped: every test must run. No coverage threshold is set.
