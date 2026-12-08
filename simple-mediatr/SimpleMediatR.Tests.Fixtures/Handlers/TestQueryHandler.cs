using SimpleMediatR.Tests.Fixtures.Requests;

namespace SimpleMediatR.Tests.Fixtures.Handlers;

public sealed class TestQueryHandler
    : IRequestHandler<TestQuery, string>
{
    public Task<string> Handle(
        TestQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult("Test response");
}
