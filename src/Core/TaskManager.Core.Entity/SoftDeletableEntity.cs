namespace TaskManager.Core.Entity;

public abstract class SoftDeletableEntity : AuditableEntity
{
    public bool      IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
