using TaskManager.Core.Entity;

namespace TaskManager.Domain.Entities;

public class Permission : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
