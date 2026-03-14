using CqrsAuditExample.Models;

namespace CqrsAuditExample.Data;

public interface IProductRepository
{
    Task<Product> CreateAsync(Product product);
    Task<List<Product>> GetAllAsync();
}
