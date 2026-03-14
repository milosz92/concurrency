using CqrsAuditExample.Models;

namespace CqrsAuditExample.Data;

public interface IAuditRepository
{
    Task CreateAsync(AuditLog auditLog);
    Task<List<AuditLog>> GetAllAsync();
}
