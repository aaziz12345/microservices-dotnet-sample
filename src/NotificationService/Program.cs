using HealthChecks.RabbitMQ;
using NotificationService.Infrastructure.Configuration;
using NotificationService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddHostedService<OrderCreatedConsumerWorker>();

var rabbitMqConnectionString =
    builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()?.ConnectionString
    ?? "amqp://guest:guest@localhost:5672/";

builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy())
    .AddRabbitMQ(rabbitMqConnectionString, name: "rabbitmq");

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new { service = "NotificationService", status = "running" }));

app.Run();
