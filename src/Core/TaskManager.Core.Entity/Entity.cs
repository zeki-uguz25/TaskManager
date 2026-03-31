namespace TaskManager.Core.Entity;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
}
