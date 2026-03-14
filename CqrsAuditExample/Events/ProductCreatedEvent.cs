using MediatR;

namespace CqrsAuditExample.Events;

public record ProductCreatedEvent(
    Guid ProductId,
    string Name,
    decimal Price,
    string PerformedBy
) : INotification;
