using CqrsAuditExample.Models;
using System.Collections.Concurrent;

namespace CqrsAuditExample.Data;

public class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<Guid, Product> _products = new();

    public Task<Product> CreateAsync(Product product)
    {
        // Simulate database write operation with 2-second delay
        Thread.Sleep(2000);
        
        _products[product.Id] = product;
        return Task.FromResult(product);
    }

    public Task<List<Product>> GetAllAsync()
    {
        // Simulate database read
        Thread.Sleep(300);
        
        return Task.FromResult(_products.Values.ToList());
    }
}
