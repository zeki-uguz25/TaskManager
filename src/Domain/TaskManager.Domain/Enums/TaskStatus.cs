namespace TaskManager.Domain.Enums;

public enum TaskStatus
{
    Unassigned = 1,
    InProgress = 2,
    AwaitingModeratorApproval = 3,
    AwaitingManagerApproval = 4,
    Completed = 5,
    Rejected = 6,
    Passive = 7
}
