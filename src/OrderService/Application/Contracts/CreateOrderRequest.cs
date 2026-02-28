namespace OrderService.Application.Contracts;

public sealed class CreateOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
