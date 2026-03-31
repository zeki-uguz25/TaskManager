using TaskManager.Core.Entity;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class Role : Entity //role permission
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public RoleType RoleType { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = [];
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
