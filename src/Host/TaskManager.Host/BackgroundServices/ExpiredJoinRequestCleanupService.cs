using Microsoft.EntityFrameworkCore;
using TaskManager.App.Db;
using TaskManager.App.Db.Repositories;

namespace TaskManager.Host.BackgroundServices;

// IHostedService — uygulama başlayınca otomatik çalışır, kapanınca durur
public class ExpiredJoinRequestCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredJoinRequestCleanupService> _logger;

    // Her kaç saatte bir çalışsın
    private readonly TimeSpan _interval = TimeSpan.FromHours(1);

    public ExpiredJoinRequestCleanupService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpiredJoinRequestCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Uygulama çalıştığı sürece döngü devam eder
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredRequestsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Süresi dolan katılım başvuruları temizlenirken hata oluştu.");
            }

            // Bir sonraki çalışmaya kadar bekle
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task CleanupExpiredRequestsAsync()
    {
        // BackgroundService Scoped servislere doğrudan erişemez
        // Bu yüzden her çalışmada yeni bir scope açıyoruz
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var joinRequestRepo = new TeamJoinRequestRepository(dbContext);

        await joinRequestRepo.DeleteExpiredAsync();
        await dbContext.SaveChangesAsync();

        _logger.LogInformation("Süresi dolan katılım başvuruları temizlendi. Zaman: {Time}", DateTime.UtcNow);
    }
}
