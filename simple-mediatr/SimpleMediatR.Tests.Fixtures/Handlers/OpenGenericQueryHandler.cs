using SimpleMediatR.Tests.Fixtures.Requests;

namespace SimpleMediatR.Tests.Fixtures.Handlers;

public sealed class OpenGenericQueryHandler<T>
    : IRequestHandler<TestQuery, string>
{
    public Task<string> Handle(
        TestQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult("Open generic response");
}
