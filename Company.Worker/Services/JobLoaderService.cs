using Company.Core.Interfaces;
using Hangfire;
using Microsoft.Data.SqlClient;
using System.Reflection;

namespace Company.Worker.Services;

public class JobLoaderService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IRecurringJobManager _recurringJobManager;
    private readonly ILogger<JobLoaderService> _logger;

    public JobLoaderService(IConfiguration configuration, IRecurringJobManager recurringJobManager, ILogger<JobLoaderService> logger)
    {
        _configuration = configuration;
        _recurringJobManager = recurringJobManager;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Dinamik Job Tetikleyici Motoru Başlatıldı.");

        // Worker ayakta kaldığı sürece her 1 dakikada bir DB'deki aktiflik/zaman değişikliklerini kontrol eder
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshDatabaseJobsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dinamik job konfigürasyonları güncellenirken hata oluştu.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task RefreshDatabaseJobsAsync()
    {
        string connString = _configuration.GetConnectionString("DefaultConnection")!;

        // Yoğun sistemlerde kilitlenmeyi önlemek için NOLOCK ile taslak/güncel izin verilerini çekiyoruz
        var dbSettings = new List<JobSettingDto>();
        using (var connection = new SqlConnection(connString))
        {
            await connection.OpenAsync();
            using (var command = new SqlCommand("SELECT JobCode, CronExpression, IsActive FROM BackgroundJobSettings WITH (NOLOCK)", connection))
            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    dbSettings.Add(new JobSettingDto
                    {
                        JobCode = reader.GetString(0),
                        CronExpression = reader.GetString(1),
                        IsActive = reader.GetBoolean(2)
                    });
                }
            }
        }

        // Proje içindeki IScheduledJob interface'inden türeyen somut sınıfları Reflection ile buluyoruz
        var jobTypes = Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => typeof(IScheduledJob).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
            .ToList();

        foreach (var jobType in jobTypes)
        {
            string jobCode = jobType.Name; // Örn: "StokKontrolJob"
            var setting = dbSettings.FirstOrDefault(x => x.JobCode == jobCode);

            // Eğer veritabanında kaydı yoksa veya IsActive = false (KALKMA İZNİ YOKSA)
            if (setting == null || !setting.IsActive)
            {
                // Hangfire hafızasından ve Dashboard ekranından bu işi tamamen KALDIR ve SİL
                _recurringJobManager.RemoveIfExists(jobCode);
                continue;
            }

            // EĞER KALKMA İZNİ VARSA (IsActive = true) Hangfire'a ekle veya süresi değiştiyse güncelle
            // Esir alınmış bağımlılık (Captive Dependency) yaşamamak için her job tetiklendiğinde taze Scope açan Queue mekanizması:
            // AddOrUpdate = scope yaşam döngüsü içinde yeni nesne üretir ve ExecuteAsync() metodunu çağırır. Böylece her tetikleme bağımsızdır.
            // CronExpression değişmişse otomatik olarak güncellenir. (Hangfire kendi içinde kontrol eder) => zamalamada burda veriliyor.
            _recurringJobManager.AddOrUpdate(
                jobCode,
                () => ExecuteWithPerformanceTrackingAsync(jobCode),
                setting.CronExpression
            );
        }
    }

    // Hangfire'ın arka planda asıl tetikleyeceği güvenli sarmalayıcı (Wrapper)
    [Queue("default")]
    public async Task ExecuteWithPerformanceTrackingAsync(string jobCode)
    {
        // Çalışma süresini ölçmek için kronometre  => Kronometre tam bu satırda sıfırdan başlayarak saymaya başlıyor.  = datetime.now dan daha doğru ve güvenilir bir ölçüm sağlar. : işletim sistemi seviyesi.
        var watch = System.Diagnostics.Stopwatch.StartNew();

        // İşin tipini adına göre buluyoruz
        var type = Assembly.GetExecutingAssembly().GetTypes().FirstOrDefault(t => t.Name == jobCode);
        if (type == null) return;

        // Taze nesne üretimi
        var jobInstance = (IScheduledJob)Activator.CreateInstance(type);

        try
        {
            await jobInstance.ExecuteAsync();
            watch.Stop();

            // İş bitince veritabanındaki LastExecutionTimeMs alanını kilitsiz güncelle
            await UpdateExecutionTimeAsync(jobCode, (int)watch.ElapsedMilliseconds);
        }
        catch (Exception)
        {
            watch.Stop();
            throw; // Hangfire hatayı görsün ve otomatik yeniden denesin (Retry) diye throw ediyoruz
        }
    }

    private async Task UpdateExecutionTimeAsync(string jobCode, int durationMs)
    {
        string connString = _configuration.GetConnectionString("DefaultConnection");
        using var connection = new SqlConnection(connString);
        await connection.OpenAsync();
        using var command = new SqlCommand("UPDATE BackgroundJobSettings SET LastExecutionTimeMs = @ms, UpdatedAt = GETDATE() WHERE JobCode = @code", connection);
        command.Parameters.AddWithValue("@ms", durationMs);
        command.Parameters.AddWithValue("@code", jobCode);
        await command.ExecuteNonQueryAsync();
    }

    private class JobSettingDto
    {
        public string JobCode { get; set; }
        public string CronExpression { get; set; }
        public bool IsActive { get; set; }
    }
}
