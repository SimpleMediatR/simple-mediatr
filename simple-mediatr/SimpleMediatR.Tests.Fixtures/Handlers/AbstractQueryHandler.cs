using SimpleMediatR.Tests.Fixtures.Requests;

namespace SimpleMediatR.Tests.Fixtures.Handlers;

public abstract class AbstractQueryHandler
    : IRequestHandler<TestQuery, string>
{
    public abstract Task<string> Handle(
        TestQuery request,
        CancellationToken cancellationToken);
}
