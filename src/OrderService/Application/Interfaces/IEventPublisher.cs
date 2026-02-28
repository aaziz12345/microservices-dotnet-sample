namespace OrderService.Application.Interfaces;

public interface IEventPublisher
{
    Task PublishAsync<T>(T payload, CancellationToken cancellationToken);
}
