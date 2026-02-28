namespace Contracts;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    string CustomerName,
    decimal Amount,
    DateTime CreatedAtUtc
);
