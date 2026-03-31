using Microsoft.EntityFrameworkCore;
using TaskManager.App.Db;

namespace TaskManager.Service.Teams.Services;

public class UserLookupService : IUserLookupService
{
    private readonly AppDbContext _context;

    public UserLookupService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserInfo?> GetUserInfoAsync(Guid userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;
        return new UserInfo(user.Id, user.FullName, user.Email);
    }

    public async Task<bool> UserExistsAsync(Guid userId)
    {
        return await _context.Users.AnyAsync(u => u.Id == userId);
    }
}
