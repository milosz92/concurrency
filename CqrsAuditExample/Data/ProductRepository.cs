using CqrsAuditExample.Models;
using CqrsAuditExample.Services;
using Microsoft.EntityFrameworkCore;

namespace CqrsAuditExample.Data;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantService _tenantService;

    public ProductRepository(ApplicationDbContext context, ITenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<Product> CreateAsync(Product product)
    {
        product.TenantId = _tenantService.GetTenantId();
        product.Id = Guid.NewGuid();
        product.CreatedAt = DateTime.UtcNow;
        
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        
        return product;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        var tenantId = _tenantService.GetTenantId();
        return await _context.Products
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }
}
