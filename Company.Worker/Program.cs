using Company.Core.Interfaces;
using Company.Worker;
using Hangfire;

var builder = Host.CreateApplicationBuilder(args);


#region Hangfire

// Hangfire konfigürasyonlarý...
builder.Services.AddHangfire(config => config.UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHangfireServer();

// Sistem "IOrderProcessor" istendiðinde arka planda gerçek iþi yapan "OrderProcessor"ý verecek.
builder.Services.AddTransient<IOrderProcessor, OrderProcessor>();

#endregion


//builder.Services.AddHostedService<Worker>();

var host = builder.Build();

#region Hanfire

// --- ZAMANLANMIÞ (CRON) ÝÞÝ BURAYA GERÝ EKLÝYORUZ ---
using (var scope = host.Services.CreateScope())
{
    var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    // Her 2 dakikada bir konsola yazý basacak Cron görevi
    recurringJobManager.AddOrUpdate(
        "stok-kontrol-görevi",
        () => Console.WriteLine($"[CRON] {DateTime.Now}: Kritik stok durumlarý kontrol ediliyor..."),
        "*/2 * * * *" // Her 2 dakikada bir çalýþ anlamýna gelen Cron ifadesi
    );
}
// -----------------------------------------------------

#endregion


host.Run();
