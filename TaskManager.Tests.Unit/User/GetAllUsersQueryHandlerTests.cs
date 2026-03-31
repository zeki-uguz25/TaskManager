using FluentAssertions;
using Moq;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Queries;

namespace TaskManager.Tests.Unit.User;

public class GetAllUsersQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly GetAllUsersQueryHandler _handler;

    public GetAllUsersQueryHandlerTests()
    {
        _handler = new GetAllUsersQueryHandler(_userRepo.Object);
    }

    [Fact]
    public async Task Handle_ReturnsAllUsers()
    {
        _userRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Domain.Entities.User>
        {
            new() { Id = Guid.NewGuid(), FullName = "A", Email = "a@t.com" },
            new() { Id = Guid.NewGuid(), FullName = "B", Email = "b@t.com" }
        });

        var result = await _handler.Handle(new GetAllUsersQuery(), CancellationToken.None);

        result.Users.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WhenNoUsers_ReturnsEmptyList()
    {
        _userRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Domain.Entities.User>());

        var result = await _handler.Handle(new GetAllUsersQuery(), CancellationToken.None);

        result.Users.Should().BeEmpty();
    }
}
