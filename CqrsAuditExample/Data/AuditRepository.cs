using CqrsAuditExample.Models;
using CqrsAuditExample.Services;
using Microsoft.EntityFrameworkCore;

namespace CqrsAuditExample.Data;

public class AuditRepository : IAuditRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantService _tenantService;

    public AuditRepository(ApplicationDbContext context, ITenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task CreateAsync(AuditLog auditLog)
    {
        auditLog.TenantId = _tenantService.GetTenantId();
        auditLog.Id = Guid.NewGuid();
        auditLog.Timestamp = DateTime.UtcNow;
        
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }

    public async Task<List<AuditLog>> GetAllAsync()
    {
        var tenantId = _tenantService.GetTenantId();
        return await _context.AuditLogs
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();
    }
}
