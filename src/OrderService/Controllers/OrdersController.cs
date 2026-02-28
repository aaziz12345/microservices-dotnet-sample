using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Contracts;
using OrderService.Application.Interfaces;

namespace OrderService.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderApplicationService _orderApplicationService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IOrderApplicationService orderApplicationService,
        ILogger<OrdersController> logger)
    {
        _orderApplicationService = orderApplicationService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return BadRequest(new { error = "CustomerName is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { error = "Amount must be greater than zero." });
        }

        var order = await _orderApplicationService.CreateOrderAsync(request, cancellationToken);

        _logger.LogInformation("POST /api/orders completed for OrderId: {OrderId}", order.Id);

        return Created($"/api/orders/{order.Id}", new
        {
            orderId = order.Id,
            order.CustomerName,
            order.Amount,
            order.CreatedAtUtc
        });
    }
}
