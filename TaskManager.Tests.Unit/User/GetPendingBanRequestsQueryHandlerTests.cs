using FluentAssertions;
using Moq;
using TaskManager.Core.Exception;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.User.Queries;

namespace TaskManager.Tests.Unit.User;

public class GetPendingBanRequestsQueryHandlerTests
{
    private readonly Mock<IPermanentBanRequestRepository> _banRequestRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly GetPendingBanRequestsQueryHandler _handler;

    public GetPendingBanRequestsQueryHandlerTests()
    {
        _handler = new GetPendingBanRequestsQueryHandler(_banRequestRepo.Object, _userRoleRepo.Object);
    }

    [Fact]
    public async Task Handle_WhenNotAdmin_ThrowsForbiddenException()
    {
        var adminId = Guid.NewGuid();
        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { "Member" });

        var act = () => _handler.Handle(new GetPendingBanRequestsQuery(adminId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_WhenAdmin_ReturnsPendingRequests()
    {
        var adminId = Guid.NewGuid();
        var targetUser = new Domain.Entities.User { Id = Guid.NewGuid(), FullName = "Target", Email = "t@t.com" };
        var requests = new List<PermanentBanRequest>
        {
            new() { Id = Guid.NewGuid(), TargetUserId = targetUser.Id, TargetUser = targetUser, RequestedByUserId = Guid.NewGuid() }
        };

        _userRoleRepo.Setup(r => r.GetRoleCodesForUserAsync(adminId)).ReturnsAsync(new List<string> { Roles.Admin.ToString() });
        _banRequestRepo.Setup(r => r.GetAllPendingAsync()).ReturnsAsync(requests);

        var result = await _handler.Handle(new GetPendingBanRequestsQuery(adminId), CancellationToken.None);

        result.Requests.Should().HaveCount(1);
    }
}
