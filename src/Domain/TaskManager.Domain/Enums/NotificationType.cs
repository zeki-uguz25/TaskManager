namespace TaskManager.Domain.Enums;

public enum NotificationType
{
    TeamJoinRequestApproved = 1,
    TeamJoinRequestRejected = 2,
    TaskAssigned            = 3,
    TaskApplicationApproved = 4,
    TaskApplicationRejected = 5,
    TaskStatusChanged       = 6,
    ManagerVoteInitiated    = 7,
    SupportTicketResponded  = 8,
    TaskDeleted             = 9,
    TaskUpdated             = 10,
    TaskRejected            = 11,
    TaskApplicationReceived = 12,
    TeamJoinRequestReceived = 13,
    RoleChanged             = 14,
    CriticalTaskCreated     = 15,
    KickedFromTeam          = 16,
    ManagerVoteStarted      = 17,
    TeamInviteReceived      = 18,
}
