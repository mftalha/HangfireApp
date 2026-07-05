namespace Company.Core.Interfaces;

public interface IOrderProcessor
{
    Task SendOrderEmail(int orderId);
}
