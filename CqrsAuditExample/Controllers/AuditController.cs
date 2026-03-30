using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CqrsAuditExample.Data;

namespace CqrsAuditExample.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditController : ControllerBase
{
    private readonly IAuditRepository _auditRepository;

    public AuditController(IAuditRepository auditRepository)
    {
        _auditRepository = auditRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var auditLogs = await _auditRepository.GetAllAsync();
        return Ok(auditLogs);
    }
}
