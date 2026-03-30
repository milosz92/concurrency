using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CqrsAuditExample.Models;
using CqrsAuditExample.Commands;
using CqrsAuditExample.Queries;
using MediatR;

namespace CqrsAuditExample.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(
        IMediator mediator,
        ILogger<ProductsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all products
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Product>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var products = await _mediator.Send(new GetAllProductsQuery());
        return Ok(products);
    }

    /// <summary>
    /// Create a new product (DB call + async audit via MediatR notification)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "Unknown";
        
        var command = new CreateProductCommand(
            request.Name,
            request.Description,
            request.Price,
            request.Stock,
            userId
        );

        // Send command - handler will save to DB and publish audit event
        var productId = await _mediator.Send(command);

        _logger.LogInformation("Product {ProductId} created by user {UserId}", productId, userId);

        return CreatedAtAction(nameof(GetAll), null, new { id = productId });
    }
}

public record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int Stock
);
