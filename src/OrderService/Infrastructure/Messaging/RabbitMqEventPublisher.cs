using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OrderService.Application.Interfaces;
using OrderService.Infrastructure.Configuration;
using RabbitMQ.Client;

namespace OrderService.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IEventPublisher
{
    private readonly RabbitMqOptions _rabbitMqOptions;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqOptions> rabbitMqOptions,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _rabbitMqOptions = rabbitMqOptions.Value;
        _logger = logger;
    }

    public Task PublishAsync<T>(T payload, CancellationToken cancellationToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _rabbitMqOptions.HostName,
                Port = _rabbitMqOptions.Port,
                UserName = _rabbitMqOptions.UserName,
                Password = _rabbitMqOptions.Password,
                VirtualHost = _rabbitMqOptions.VirtualHost
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            // Declaring the exchange at publish time keeps publisher startup resilient.
            channel.ExchangeDeclare(_rabbitMqOptions.ExchangeName, ExchangeType.Direct, durable: true);

            var message = JsonSerializer.Serialize(payload);
            var body = Encoding.UTF8.GetBytes(message);

            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";

            channel.BasicPublish(
                exchange: _rabbitMqOptions.ExchangeName,
                routingKey: _rabbitMqOptions.RoutingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation(
                "Event published to RabbitMQ exchange {ExchangeName} using routing key {RoutingKey}.",
                _rabbitMqOptions.ExchangeName,
                _rabbitMqOptions.RoutingKey);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to publish message to RabbitMQ.");
            throw;
        }

        return Task.CompletedTask;
    }
}
