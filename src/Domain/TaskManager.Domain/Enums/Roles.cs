using System.ComponentModel;
using TaskManager.Domain.Enums.Attributes;

namespace TaskManager.Domain.Enums;

public enum Roles
{
    // ── Sistem Rolleri ────────────────────────────────────────────────────────

    [Description("{\"En\":\"Admin\",\"Tr\":\"Sistem Yöneticisi\"}")]
    [RoleType(RoleType = RoleType.System)]
    Admin = 1,

    [Description("{\"En\":\"System Moderator\",\"Tr\":\"Sistem Moderatörü\"}")]
    [RoleType(RoleType = RoleType.System)]
    SystemModerator = 2,

    [Description("{\"En\":\"Member\",\"Tr\":\"Üye\"}")]
    [RoleType(RoleType = RoleType.System)]
    Member = 3,

    // ── Ekip Rolleri ──────────────────────────────────────────────────────────

    [Description("{\"En\":\"Team Manager\",\"Tr\":\"Ekip Yöneticisi\"}")]
    [RoleType(RoleType = RoleType.Team)]
    TeamManager = 10,

    [Description("{\"En\":\"Team Moderator\",\"Tr\":\"Ekip Moderatörü\"}")]
    [RoleType(RoleType = RoleType.Team)]
    TeamModerator = 11,

    [Description("{\"En\":\"Team Member\",\"Tr\":\"Ekip Üyesi\"}")]
    [RoleType(RoleType = RoleType.Team)]
    TeamMember = 12,
}
