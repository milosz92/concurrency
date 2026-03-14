using CqrsAuditExample.Models;
using System.Collections.Concurrent;

namespace CqrsAuditExample.Data;

public class InMemoryAuditRepository : IAuditRepository
{
    private readonly ConcurrentBag<AuditLog> _auditLogs = new();

    public Task CreateAsync(AuditLog auditLog)
    {
        // Simulate database write
        Thread.Sleep(300);
        
        _auditLogs.Add(auditLog);
        return Task.CompletedTask;
    }

    public Task<List<AuditLog>> GetAllAsync()
    {
        return Task.FromResult(_auditLogs.OrderByDescending(a => a.Timestamp).ToList());
    }
}
