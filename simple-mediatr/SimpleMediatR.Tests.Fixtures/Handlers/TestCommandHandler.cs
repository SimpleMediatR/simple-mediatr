using SimpleMediatR.Tests.Fixtures.Requests;

namespace SimpleMediatR.Tests.Fixtures.Handlers;

public sealed class TestCommandHandler
    : IRequestHandler<TestCommand>
{
    public Task Handle(
        TestCommand request,
        CancellationToken cancellationToken)
        => Task.CompletedTask;
}
