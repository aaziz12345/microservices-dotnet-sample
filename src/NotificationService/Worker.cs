using System.Text;
using System.Text.Json;
using Contracts;
using Microsoft.Extensions.Options;
using NotificationService.Infrastructure.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Workers;

public sealed class OrderCreatedConsumerWorker : BackgroundService
{
    private readonly RabbitMqOptions _rabbitMqOptions;
    private readonly ILogger<OrderCreatedConsumerWorker> _logger;

    public OrderCreatedConsumerWorker(
        IOptions<RabbitMqOptions> rabbitMqOptions,
        ILogger<OrderCreatedConsumerWorker> logger)
    {
        _rabbitMqOptions = rabbitMqOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Reconnect loop: if the broker is temporarily unavailable, retry after delay.
                await ConsumeMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("OrderCreated consumer stopping because cancellation was requested.");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "RabbitMQ consumer failed. Retrying in {RetryDelaySeconds} seconds.", 5);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeMessagesAsync(CancellationToken cancellationToken)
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

        channel.ExchangeDeclare(_rabbitMqOptions.ExchangeName, ExchangeType.Direct, durable: true);
        channel.QueueDeclare(
            queue: _rabbitMqOptions.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);
        channel.QueueBind(
            queue: _rabbitMqOptions.QueueName,
            exchange: _rabbitMqOptions.ExchangeName,
            routingKey: _rabbitMqOptions.RoutingKey);

        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, eventArgs) =>
        {
            var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

            try
            {
                var orderCreatedEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(message);
                if (orderCreatedEvent is null)
                {
                    throw new InvalidOperationException("Message payload did not contain a valid OrderCreatedEvent.");
                }

                _logger.LogInformation(
                    "OrderCreated event consumed. OrderId: {OrderId}, CustomerName: {CustomerName}, Amount: {Amount}",
                    orderCreatedEvent.OrderId,
                    orderCreatedEvent.CustomerName,
                    orderCreatedEvent.Amount);

                _logger.LogInformation(
                    "Notification sent for order {OrderId} to customer {CustomerName}.",
                    orderCreatedEvent.OrderId,
                    orderCreatedEvent.CustomerName);

                channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to process OrderCreated event payload: {Payload}", message);

                // First failure is requeued; repeated failure is dead-lettered by rejecting.
                if (eventArgs.Redelivered)
                {
                    channel.BasicReject(eventArgs.DeliveryTag, requeue: false);
                }
                else
                {
                    channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
                }
            }

            await Task.CompletedTask;
        };

        _logger.LogInformation(
            "Subscribed to RabbitMQ queue {QueueName} on {HostName}:{Port}.",
            _rabbitMqOptions.QueueName,
            _rabbitMqOptions.HostName,
            _rabbitMqOptions.Port);

        var consumerTag = channel.BasicConsume(
            queue: _rabbitMqOptions.QueueName,
            autoAck: false,
            consumer: consumer);

        await WaitForCancellationAsync(cancellationToken);

        channel.BasicCancel(consumerTag);
    }

    private static Task WaitForCancellationAsync(CancellationToken cancellationToken)
    {
        var completionSource = new TaskCompletionSource();
        cancellationToken.Register(() => completionSource.SetResult());
        return completionSource.Task;
    }
}
