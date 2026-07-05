using Company.Core.Interfaces;
using Hangfire;
using Hangfire.Logging;
using Microsoft.Data.SqlClient;
using System;

namespace Company.Worker;

// Gerçek işçi gövdesi artık Core katmanındaki interface'i uyguluyor (implement ediyor)
public class OrderProcessor : IOrderProcessor
{
    private readonly IConfiguration _configuration;

    public OrderProcessor(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    // [AutomaticRetry(Attempts = 3)] Bu metoda özel: En fazla 3 kere dene ve denemeler arasında rastgele süreler yerine sabit/akıllı gecikmeyi koru
    // [AutomaticRetry(Attempts = 0)] // Sıfır tekrar, anında fail.

    // Eğer 3 veya 5 deneme bittikten sonra iş tamamen Failed durumuna düşerken arka planda log atmak, Slack'e bildirim geçmek veya DB'de sipariş durumunu Status = 99(Başarısız Sipariş) gibi bir şeye çekmek istersen, attribute içine bunu da söyleyebiliyorsun:
    // [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task SendOrderEmail(int orderId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync();
            var selectQuery = "SELECT CustomerEmail FROM Orders WHERE Id = @Id";
            string customerEmail = "";

            using (var cmd = new SqlCommand(selectQuery, connection))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                customerEmail = (await cmd.ExecuteScalarAsync())?.ToString();
            }

            Console.WriteLine($"[WORKER] {DateTime.Now} -> Order ID: {orderId} | Sending confirmation email to: {customerEmail}");

            var updateQuery = "UPDATE Orders SET Status = 1 WHERE Id = @Id";
            using (var cmd = new SqlCommand(updateQuery, connection))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
