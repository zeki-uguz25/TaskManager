namespace TaskManager.Service.Teams.Services;

public interface IUserLookupService
{
    Task<UserInfo?> GetUserInfoAsync(Guid userId);
    Task<bool> UserExistsAsync(Guid userId);
}

public record UserInfo(Guid Id, string FullName, string Email);
