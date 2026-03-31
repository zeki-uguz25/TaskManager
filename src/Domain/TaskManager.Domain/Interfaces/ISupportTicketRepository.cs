using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Interfaces;

public interface ISupportTicketRepository
{
    Task<SupportTicket?> GetByIdAsync(Guid id);
    Task<List<SupportTicket>> GetByUserIdAsync(Guid userId);
    Task<List<SupportTicket>> GetAllAsync(TicketStatus? status = null);
    Task AddAsync(SupportTicket ticket);
    void Update(SupportTicket ticket);
}
