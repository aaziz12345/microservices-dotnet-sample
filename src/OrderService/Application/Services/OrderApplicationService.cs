using Contracts;
using OrderService.Application.Contracts;
using OrderService.Application.Interfaces;
using OrderService.Domain.Entities;

namespace OrderService.Application.Services;

public sealed class OrderApplicationService : IOrderApplicationService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<OrderApplicationService> _logger;

    public OrderApplicationService(
        IOrderRepository orderRepository,
        IEventPublisher eventPublisher,
        ILogger<OrderApplicationService> logger)
    {
        _orderRepository = orderRepository;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerName = request.CustomerName.Trim(),
            Amount = request.Amount,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _orderRepository.AddAsync(order, cancellationToken);

        _logger.LogInformation(
            "Order created. OrderId: {OrderId}, CustomerName: {CustomerName}, Amount: {Amount}",
            order.Id,
            order.CustomerName,
            order.Amount);

        var orderCreatedEvent = new OrderCreatedEvent(
            order.Id,
            order.CustomerName,
            order.Amount,
            order.CreatedAtUtc);

        await _eventPublisher.PublishAsync(orderCreatedEvent, cancellationToken);

        _logger.LogInformation("OrderCreated event published for OrderId: {OrderId}", order.Id);

        return order;
    }
}
