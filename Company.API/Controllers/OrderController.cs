using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Company.Core.Interfaces;
using Microsoft.Data.SqlClient;

namespace Company.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public OrderController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpPost("create")]
    public IActionResult CreateOrder([FromQuery] string customerEmail, [FromQuery] decimal amount)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        using (var connection = new SqlConnection(connectionString))
        {
            connection.Open();
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    var insertQuery = "INSERT INTO Orders (CustomerEmail, Amount, Status) OUTPUT INSERTED.Id VALUES (@Email, @Amount, 0)";

                    using (var command = new SqlCommand(insertQuery, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Email", customerEmail);
                        command.Parameters.AddWithValue("@Amount", amount);

                        int newOrderId = (int)command.ExecuteScalar();

                        transaction.Commit();

                        // Core katmanındaki interface üzerinden Hangfire'a emri veriyoruz
                        BackgroundJob.Enqueue<IOrderProcessor>(processor => processor.SendOrderEmail(newOrderId));

                        return Ok(new { Message = "Order created, email queued!", OrderId = newOrderId });
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return BadRequest("Order creation failed: " + ex.Message);
                }
            }
        }
    }
}



