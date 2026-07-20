using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "System Admin,Audit")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    /// <summary>#9 แสดงประวัติการกระทำในระบบทั้งหมด</summary>
    [HttpGet]
    public IActionResult GetAuditLogs([FromQuery] string? entityType, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var q = _db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(a => a.EntityType == entityType);
        if (from.HasValue) q = q.Where(a => a.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(a => a.CreatedAt <= to.Value);
        return Ok(q.OrderByDescending(a => a.CreatedAt).Take(500).ToList());
    }
}
