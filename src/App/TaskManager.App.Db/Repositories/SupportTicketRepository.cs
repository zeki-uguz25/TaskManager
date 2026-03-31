using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class SupportTicketRepository : ISupportTicketRepository
{
    private readonly AppDbContext _context;

    public SupportTicketRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SupportTicket?> GetByIdAsync(Guid id)
        => await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);

    public async Task<List<SupportTicket>> GetByUserIdAsync(Guid userId)
        => await _context.SupportTickets
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

    public async Task<List<SupportTicket>> GetAllAsync(TicketStatus? status = null)
    {
        var query = _context.SupportTickets.AsQueryable();
        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);
        return await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task AddAsync(SupportTicket ticket)
        => await _context.SupportTickets.AddAsync(ticket);

    public void Update(SupportTicket ticket)
        => _context.SupportTickets.Update(ticket);
}
