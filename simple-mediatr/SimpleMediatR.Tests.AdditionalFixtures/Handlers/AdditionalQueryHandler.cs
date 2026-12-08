using SimpleMediatR.Tests.AdditionalFixtures.Requests;

namespace SimpleMediatR.Tests.AdditionalFixtures.Handlers;

public sealed class AdditionalQueryHandler
    : IRequestHandler<AdditionalQuery, int>
{
    public Task<int> Handle(
        AdditionalQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult(42);
}
