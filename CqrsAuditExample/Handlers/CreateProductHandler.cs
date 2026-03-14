using MediatR;
using CqrsAuditExample.Commands;
using CqrsAuditExample.Events;
using CqrsAuditExample.Data;
using CqrsAuditExample.Models;

namespace CqrsAuditExample.Handlers;

public class CreateProductHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly IProductRepository _productRepository;
    private readonly IMediator _mediator;
    private readonly ILogger<CreateProductHandler> _logger;

    public CreateProductHandler(
        IProductRepository productRepository,
        IMediator mediator,
        ILogger<CreateProductHandler> logger)
    {
        _productRepository = productRepository;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Stock = request.Stock,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _logger.LogInformation("Saving product {ProductId} to database...", product.Id);

        // THIS IS THE KEY: DB call with 2-second delay
        await _productRepository.CreateAsync(product);

        _logger.LogInformation("Product {ProductId} saved. Publishing audit event...", product.Id);

        // Publish event - this is fire-and-forget, doesn't block the response
        await _mediator.Publish(new ProductCreatedEvent(
            product.Id,
            product.Name,
            product.Price,
            request.PerformedBy
        ), cancellationToken);

        return product.Id;
    }
}
