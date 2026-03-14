using MediatR;
using CqrsAuditExample.Models;

namespace CqrsAuditExample.Queries;

public record GetAllProductsQuery() : IRequest<List<Product>>;
