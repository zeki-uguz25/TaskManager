using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskManager.App.Db;
using Testcontainers.PostgreSql;

namespace TaskManager.Tests.Integration;

// IAsyncLifetime → xUnit'e "bu sınıf başlamadan önce InitializeAsync, bittikten sonra DisposeAsync çalıştır" diyor
// Tüm integration test sınıfları bu sınıftan türeyecek
public class IntegrationTestBase : IAsyncLifetime
{
    // Docker'da ayağa kalkacak PostgreSQL container'ının yapılandırması
    // Bu satırlar henüz container'ı başlatmıyor, sadece nasıl başlatılacağını tanımlıyor
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")            // Docker Hub'dan hangi PostgreSQL versiyonu çekilsin
        .WithDatabase("taskmanager_test")    // container içinde oluşturulacak DB adı
        .WithUsername("test")               // DB kullanıcı adı
        .WithPassword("test")               // DB şifresi
        .Build();

    // Test sınıflarının DB'ye erişmesi için — protected çünkü sadece türeyen sınıflar kullanacak
    // null! → şu an null ama InitializeAsync'te doldurulacak, null olmayacağını garanti ediyoruz
    protected AppDbContext DbContext { get; private set; } = null!;

    // xUnit her test sınıfı BAŞLAMADAN ÖNCE bu metodu otomatik çalıştırır
    public async Task InitializeAsync()
    {
        // Docker container'ı başlat — postgres:16 image'ı ayağa kalkar
        await _postgres.StartAsync();

        // Container'ın bağlantı bilgilerini al ve DbContext'i oluştur
        // GetConnectionString() → "Host=localhost;Port=xxxxx;Database=taskmanager_test;..." döndürür
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        DbContext = new AppDbContext(options);

        // Projedeki tüm migration'ları çalıştır → tablolar oluşur
        // Bu sayede üretim ortamıyla birebir aynı şema üzerinde test yaparız
        await DbContext.Database.MigrateAsync();
    }

    // xUnit her test sınıfı BİTTİKTEN SONRA bu metodu otomatik çalıştırır
    public async Task DisposeAsync()
    {
        // DbContext'i kapat — DB bağlantısı serbest bırakılır
        await DbContext.DisposeAsync();

        // Docker container'ı durdur ve sil — hiç iz kalmaz
        await _postgres.DisposeAsync();
    }

    // Her testten sonra çağrılır — testler birbirini etkilemesin diye tabloları temizler
    // Örnek: Test 1 bir kullanıcı eklediyse, Test 2 onu görmemeli
    protected async Task ResetDatabaseAsync()
    {
        // EF Core'un bellekteki takibini temizle — eski nesneler karışmasın
        DbContext.ChangeTracker.Clear();

        // TRUNCATE → tablodaki tüm satırları sil (DELETE'den çok daha hızlı)
        // CASCADE → ilişkili tablolar da temizlenir (foreign key sırası önemli değil)
        // RESTART IDENTITY → otomatik artan ID'ler sıfırlanır
        // Seed verileri (Roller, İzinler) bu tablolarda olmadığı için silinmez
        await DbContext.Database.ExecuteSqlRawAsync(@"
            TRUNCATE TABLE
                ""TaskAttachments"",
                ""TaskAssignments"",
                ""TaskApplications"",
                ""Tasks"",
                ""TeamJoinRequests"",
                ""ManagerVotes"",
                ""Votes"",
                ""TeamMembers"",
                ""Teams"",
                ""MessageReceivers"",
                ""Messages"",
                ""ChatChannelParticipants"",
                ""ChatChannels"",
                ""SupportTickets"",
                ""Notifications"",
                ""PermanentBanRequests"",
                ""RefreshTokens"",
                ""UserRoles"",
                ""Users""
            RESTART IDENTITY CASCADE;
        ");
    }
}
