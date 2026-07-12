using Company.Core.Interfaces;

namespace Company.Worker.Jobs;

public class StokKontrolJob : IScheduledJob
{
    public async Task ExecuteAsync()
    {
        // Gerçek iş mantığı buraya gelecek
        await Task.Delay(200); // Gerçekçi senaryo simülasyonu
        Console.WriteLine($"[JOB-STOK] {DateTime.Now}: Kritik stok seviyeleri incelendi ve senkronize edildi.");
    }
}
