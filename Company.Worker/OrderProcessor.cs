using Company.Core.Interfaces;
using Microsoft.Data.SqlClient;

namespace Company.Worker;

// Gerçek işçi gövdesi artık Core katmanındaki interface'i uyguluyor (implement ediyor)
public class OrderProcessor : IOrderProcessor
{
    private readonly IConfiguration _configuration;

    public OrderProcessor(IConfiguration configuration)
    {
        _configuration = configuration;
    }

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
