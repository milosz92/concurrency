using MediatR;
using CqrsAuditExample.Events;
using CqrsAuditExample.Data;
using CqrsAuditExample.Models;

namespace CqrsAuditExample.Handlers;

public class AuditLogHandler : INotificationHandler<ProductCreatedEvent>
{
    private readonly IAuditRepository _auditRepository;
    private readonly ILogger<AuditLogHandler> _logger;

    public AuditLogHandler(
        IAuditRepository auditRepository,
        ILogger<AuditLogHandler> logger)
    {
        _auditRepository = auditRepository;
        _logger = logger;
    }

    public async Task Handle(ProductCreatedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Audit handler triggered for product {ProductId}", notification.ProductId);

        var auditLog = new AuditLog
        {
            EntityId = notification.ProductId,
            EntityType = "Product",
            Action = "Created",
            PerformedBy = notification.PerformedBy,
            NewValue = $"{notification.Name} - ${notification.Price}"
        };

        await _auditRepository.CreateAsync(auditLog);

        _logger.LogInformation("Audit log saved for product {ProductId}", notification.ProductId);
    }
}
