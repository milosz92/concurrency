namespace CqrsAuditExample.Services;

public interface ITenantService
{
    string GetTenantId();
    string GetUserId();
}
