using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.App.Db.Repositories;

public class PermissionRepository : IPermissionRepository
{
    private readonly AppDbContext _context;

    public PermissionRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Permission?> GetByCodeAsync(string code)
        => _context.Permissions.FirstOrDefaultAsync(p => p.Code == code);

    public async Task<IEnumerable<string>> GetPermissionCodesForRoleAsync(Guid roleId)
        => await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.Permission.Code)
            .ToListAsync();

    public async Task<IEnumerable<string>> GetPermissionCodesForRolesAsync(IEnumerable<string> roleCodes)
        => await _context.RolePermissions
            .Where(rp => _context.Roles
                .Where(r => roleCodes.Contains(r.Code))
                .Select(r => r.Id)
                .Contains(rp.RoleId))
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToListAsync();

    public async Task AddAsync(Permission permission)
        => await _context.Permissions.AddAsync(permission);

    public async Task AddRolePermissionAsync(RolePermission rolePermission)
        => await _context.RolePermissions.AddAsync(rolePermission);

    public void RemoveRolePermission(RolePermission rolePermission)
        => _context.RolePermissions.Remove(rolePermission);

    public Task<RolePermission?> GetRolePermissionAsync(Guid roleId, Guid permissionId)
        => _context.RolePermissions
            .FirstOrDefaultAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);

    public async Task<IEnumerable<RolePermission>> GetRolePermissionsAsync(Guid roleId)
        => await _context.RolePermissions
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync();
}
