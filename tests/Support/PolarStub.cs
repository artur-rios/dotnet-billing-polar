using ArturRios.Billing.Testing;

namespace ArturRios.Billing.Polar.Tests.Support;

/// <summary>
///     Polar's REST API, stubbed for the conformance kit: every request the provider under test makes reaches
///     <see cref="Handler" />, which knows nothing of Polar; this class turns the kit's neutral answers into Polar's
///     routes and JSON bodies. Each use case adds the routes of its operations.
/// </summary>
public sealed class PolarStub : IBillingProviderStub
{
    private readonly List<StubCall> _calls = [];

    /// <summary>The handler the provider's typed client sends through; it never opens a connection.</summary>
    public ProgrammableHttpHandler Handler { get; } = new();

    /// <inheritdoc />
    public IReadOnlyList<StubCall> Calls => _calls;

    /// <inheritdoc />
    public void Answer(ProviderOperations operation, StubAnswer answer) =>
        throw new NotSupportedException($"The stub has no route for {operation} yet: its use case adds it.");
}
