using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskManager.Core.Entity;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Enums.Attributes;
using TaskManager.Domain.Helpers;

namespace TaskManager.App.Db;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

   
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamJoinRequest> TeamJoinRequests => Set<TeamJoinRequest>();
    public DbSet<ManagerVote> ManagerVotes => Set<ManagerVote>();
    public DbSet<Vote> Votes => Set<Vote>();

    
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<TaskAssignment> TaskAssignments => Set<TaskAssignment>();
    public DbSet<TaskApplication> TaskApplications => Set<TaskApplication>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();

    
    public DbSet<ChatChannel> ChatChannels => Set<ChatChannel>();
    public DbSet<ChatChannelParticipant> ChatChannelParticipants => Set<ChatChannelParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageReceiver> MessageReceivers => Set<MessageReceiver>();

    
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PermanentBanRequest> PermanentBanRequests => Set<PermanentBanRequest>();
    public DbSet<UserTeamPerformance> UserTeamPerformances => Set<UserTeamPerformance>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        
        modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        modelBuilder.Entity<TaskItem>().HasQueryFilter(t => !t.IsDeleted);
        modelBuilder.Entity<TaskAttachment>().HasQueryFilter(a => !a.IsDeleted);

        // Seed Roles - enum'dan otomatik
        var roles = new List<Role>();
        foreach (var item in EnumHelper.GetValuesWithDescription<Roles>())
        {
            var field = typeof(Roles).GetField(item.Key)!;
            var roleType = field.GetCustomAttribute<RoleTypeAttribute>()!.RoleType;
            var name = JsonSerializer.Deserialize<Dictionary<string, string>>(item.Description)?
                               .GetValueOrDefault("Tr") ?? item.Key;

            roles.Add(new Role
            {
                Id = new Guid($"00000000-0000-0000-0000-{item.Value:D12}"),
                Code = item.Key,
                Name = name,
                RoleType = roleType,
            });
        }
        modelBuilder.Entity<Role>().HasData(roles);

        // Seed Permissions
        var allPermissions = new Dictionary<string, Guid>
        {
            ["User.ViewUser"]    = new Guid("00000000-0000-0000-0001-000000000001"),
            ["User.ListUsers"]   = new Guid("00000000-0000-0000-0001-000000000002"),
            ["User.UpdateUser"]  = new Guid("00000000-0000-0000-0001-000000000003"),
            ["User.DeleteUser"]  = new Guid("00000000-0000-0000-0001-000000000004"),
            ["User.BanUser"]     = new Guid("00000000-0000-0000-0001-000000000005"),
            ["User.UnbanUser"]   = new Guid("00000000-0000-0000-0001-000000000006"),
            ["Teams.Create"]              = new Guid("00000000-0000-0000-0002-000000000001"),
            ["Teams.View"]                = new Guid("00000000-0000-0000-0002-000000000002"),
            ["Teams.Update"]              = new Guid("00000000-0000-0000-0002-000000000003"),
            ["Teams.Join"]                = new Guid("00000000-0000-0000-0002-000000000004"),
            ["Teams.Leave"]               = new Guid("00000000-0000-0000-0002-000000000005"),
            ["Teams.Kick"]                = new Guid("00000000-0000-0000-0002-000000000006"),
            ["Teams.ChangeRole"]          = new Guid("00000000-0000-0000-0002-000000000007"),
            ["Teams.ViewJoinRequests"]    = new Guid("00000000-0000-0000-0002-000000000008"),
            ["Teams.ApproveJoinRequest"]  = new Guid("00000000-0000-0000-0002-000000000009"),
            ["Teams.RejectJoinRequest"]   = new Guid("00000000-0000-0000-0002-000000000010"),
            ["Teams.InitiateVote"]        = new Guid("00000000-0000-0000-0002-000000000011"),
            ["Teams.CastVote"]            = new Guid("00000000-0000-0000-0002-000000000012"),
            ["Tasks.Create"]              = new Guid("00000000-0000-0000-0003-000000000001"),
            ["Tasks.View"]                = new Guid("00000000-0000-0000-0003-000000000002"),
            ["Tasks.Update"]              = new Guid("00000000-0000-0000-0003-000000000003"),
            ["Tasks.Delete"]              = new Guid("00000000-0000-0000-0003-000000000004"),
            ["Tasks.Assign"]              = new Guid("00000000-0000-0000-0003-000000000005"),
            ["Tasks.Apply"]               = new Guid("00000000-0000-0000-0003-000000000006"),
            ["Tasks.ApproveApplication"]  = new Guid("00000000-0000-0000-0003-000000000007"),
            ["Tasks.ChangeStatus"]        = new Guid("00000000-0000-0000-0003-000000000008"),
            ["Tasks.ChangeAssignmentStatus"]    = new Guid("00000000-0000-0000-0003-000000000009"),
            ["Messaging.CreateChannel"]         = new Guid("00000000-0000-0000-0004-000000000001"),
            ["Messaging.SendMessage"]           = new Guid("00000000-0000-0000-0004-000000000002"),
            ["Messaging.ViewMessages"]          = new Guid("00000000-0000-0000-0004-000000000003"),
            ["Messaging.MarkAsRead"]            = new Guid("00000000-0000-0000-0004-000000000004"),
            ["Support.CreateTicket"]            = new Guid("00000000-0000-0000-0005-000000000001"),
            ["Support.ViewMyTickets"]           = new Guid("00000000-0000-0000-0005-000000000002"),
            ["Support.ViewAllTickets"]          = new Guid("00000000-0000-0000-0005-000000000003"),
            ["Support.RespondToTicket"]         = new Guid("00000000-0000-0000-0005-000000000004"),
            ["Support.CloseTicket"]             = new Guid("00000000-0000-0000-0005-000000000005"),
            ["Notification.View"]               = new Guid("00000000-0000-0000-0006-000000000001"),
            ["Notification.MarkAsRead"]         = new Guid("00000000-0000-0000-0006-000000000002"),
        };

        modelBuilder.Entity<Permission>().HasData(
            allPermissions.Select(p => new Permission { Id = p.Value, Code = p.Key, Description = p.Key }).ToList()
        );

        // Seed RolePermissions
        var adminRoleId        = new Guid("00000000-0000-0000-0000-000000000001");
        var moderatorRoleId    = new Guid("00000000-0000-0000-0000-000000000002");
        var memberRoleId       = new Guid("00000000-0000-0000-0000-000000000003");

        var adminPermissions = allPermissions.Values.ToList();

        var moderatorPermissions = new[]
        {
            "User.ViewUser", "User.ListUsers", "User.BanUser", "User.UnbanUser",
            "Teams.Create", "Teams.View", "Teams.Join", "Teams.Leave", "Teams.Kick",
            "Teams.ViewJoinRequests", "Teams.ApproveJoinRequest", "Teams.RejectJoinRequest",
            "Teams.InitiateVote", "Teams.CastVote",
            "Tasks.Create", "Tasks.View", "Tasks.Update", "Tasks.Assign",
            "Tasks.Apply", "Tasks.ApproveApplication", "Tasks.ChangeStatus", "Tasks.ChangeAssignmentStatus",
            "Messaging.CreateChannel", "Messaging.SendMessage", "Messaging.ViewMessages", "Messaging.MarkAsRead",
            "Support.CreateTicket", "Support.ViewMyTickets", "Support.ViewAllTickets",
            "Support.RespondToTicket", "Support.CloseTicket",
            "Notification.View", "Notification.MarkAsRead",
        }.Select(c => allPermissions[c]).ToList();

        var memberPermissions = new[]
        {
            "User.ViewUser", "User.UpdateUser", "User.DeleteUser",
            "Teams.Create", "Teams.View", "Teams.Update", "Teams.Join", "Teams.Leave", "Teams.Kick",
            "Teams.ChangeRole", "Teams.ViewJoinRequests", "Teams.ApproveJoinRequest", "Teams.RejectJoinRequest",
            "Teams.InitiateVote", "Teams.CastVote",
            "Tasks.Create", "Tasks.View", "Tasks.Update", "Tasks.Delete",
            "Tasks.Assign", "Tasks.Apply", "Tasks.ApproveApplication", "Tasks.ChangeStatus", "Tasks.ChangeAssignmentStatus",
            "Messaging.CreateChannel", "Messaging.SendMessage", "Messaging.ViewMessages", "Messaging.MarkAsRead",
            "Support.CreateTicket", "Support.ViewMyTickets", "Support.CloseTicket",
            "Notification.View", "Notification.MarkAsRead",
        }.Select(c => allPermissions[c]).ToList();

        var rolePermissionSeed = new List<RolePermission>();
        var rpIndex = 1;

        void AddRolePermissions(Guid roleId, IEnumerable<Guid> permissionIds)
        {
            foreach (var permId in permissionIds)
                rolePermissionSeed.Add(new RolePermission
                {
                    Id = new Guid($"00000000-0000-0000-0003-{rpIndex++:D12}"),
                    RoleId = roleId,
                    PermissionId = permId,
                });
        }

        AddRolePermissions(adminRoleId, adminPermissions);
        AddRolePermissions(moderatorRoleId, moderatorPermissions);
        AddRolePermissions(memberRoleId, memberPermissions);

        modelBuilder.Entity<RolePermission>().HasData(rolePermissionSeed);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = now;

            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdatedAt = now;
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
