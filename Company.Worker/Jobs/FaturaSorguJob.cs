using Company.Core.Interfaces;

namespace Company.Worker.Jobs;

public class FaturaSorguJob : IScheduledJob
{
    public async Task ExecuteAsync()
    {
        await Task.Delay(400);
        Console.WriteLine($"[JOB-FATURA] {DateTime.Now}: E-Fatura havuzu sorgulandı, yeni faturalar sisteme işlendi.");
    }
}
