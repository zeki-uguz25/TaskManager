using TaskManager.Domain.Entities;

namespace TaskManager.Domain.Interfaces;

public interface IPermissionRepository
{
    Task<Permission?> GetByCodeAsync(string code);
    Task<IEnumerable<string>> GetPermissionCodesForRoleAsync(Guid roleId);
    Task<IEnumerable<string>> GetPermissionCodesForRolesAsync(IEnumerable<string> roleCodes);
    Task AddAsync(Permission permission);
    Task AddRolePermissionAsync(RolePermission rolePermission);
    void RemoveRolePermission(RolePermission rolePermission);
    Task<RolePermission?> GetRolePermissionAsync(Guid roleId, Guid permissionId);
    Task<IEnumerable<RolePermission>> GetRolePermissionsAsync(Guid roleId);
}
