using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class PermanentBanRequestRepository : IPermanentBanRequestRepository
{
    private readonly AppDbContext _context;

    public PermanentBanRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PermanentBanRequest?> GetByIdAsync(Guid id)
    {
        return await _context.PermanentBanRequests
            .Include(r => r.TargetUser)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<PermanentBanRequest?> GetPendingByTargetUserIdAsync(Guid targetUserId)
    {
        return await _context.PermanentBanRequests
            .FirstOrDefaultAsync(r => r.TargetUserId == targetUserId && r.Status == PermanentBanRequestStatus.Pending);
    }

    public async Task<IEnumerable<PermanentBanRequest>> GetAllPendingAsync()
    {
        return await _context.PermanentBanRequests
            .Include(r => r.TargetUser)
            .Where(r => r.Status == PermanentBanRequestStatus.Pending)
            .ToListAsync();
    }

    public async Task AddAsync(PermanentBanRequest request)
    {
        await _context.PermanentBanRequests.AddAsync(request);
    }

    public void Update(PermanentBanRequest request)
    {
        _context.PermanentBanRequests.Update(request);
    }
}
