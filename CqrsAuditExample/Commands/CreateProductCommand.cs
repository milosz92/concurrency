using MediatR;

namespace CqrsAuditExample.Commands;

public record CreateProductCommand(
    string Name,
    string Description,
    decimal Price,
    int Stock,
    string PerformedBy
) : IRequest<Guid>;
