using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Queries;

namespace TaskManager.Tests.Unit.User;

public class GetUserByIdQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly GetUserByIdQueryHandler _handler;

    public GetUserByIdQueryHandlerTests()
    {
        _handler = new GetUserByIdQueryHandler(_userRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Domain.Entities.User?)null);

        var act = () => _handler.Handle(new GetUserByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenFound_ReturnsUserDto()
    {
        var user = new Domain.Entities.User { Id = Guid.NewGuid(), FullName = "John", Email = "john@test.com" };
        _userRepo.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var result = await _handler.Handle(new GetUserByIdQuery(user.Id), CancellationToken.None);

        result.User.FullName.Should().Be("John");
        result.User.Email.Should().Be("john@test.com");
    }
}
