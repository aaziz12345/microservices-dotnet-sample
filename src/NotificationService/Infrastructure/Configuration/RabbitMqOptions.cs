namespace NotificationService.Infrastructure.Configuration;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "orders.exchange";
    public string QueueName { get; set; } = "notifications.order-created";
    public string RoutingKey { get; set; } = "order.created";

    public string ConnectionString =>
        $"amqp://{UserName}:{Password}@{HostName}:{Port}/{VirtualHost.TrimStart('/')}";
}
