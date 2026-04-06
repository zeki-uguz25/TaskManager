namespace TaskManager.Service.Performance;

internal static class CacheKeys
{
    public static string TeamPerformance(Guid teamId) => $"performance_team_{teamId}";
}
