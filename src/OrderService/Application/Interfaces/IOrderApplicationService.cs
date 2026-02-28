using OrderService.Application.Contracts;
using OrderService.Domain.Entities;

namespace OrderService.Application.Interfaces;

public interface IOrderApplicationService
{
    Task<Order> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken);
}
