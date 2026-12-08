using SimpleMediatR.Tests.Fixtures.Requests;

namespace SimpleMediatR.Tests.Fixtures.Handlers;

public sealed class PrivateConstructorQueryHandler
    : IRequestHandler<TestQuery, string>
{
    private PrivateConstructorQueryHandler()
    {
    }

    public Task<string> Handle(
        TestQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult("Private constructor response");
}
