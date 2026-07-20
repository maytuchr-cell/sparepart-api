using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/part-units")]
[Authorize(Roles = "System Admin,Staff")]
public class PartUnitController : ControllerBase
{
    private readonly AppDbContext _db;
    public PartUnitController(AppDbContext db) => _db = db;

    /// <summary>#24 แสดงรายการหน่วยอะไหล่แบบ serial</summary>
    [HttpGet]
    public IActionResult GetAll([FromQuery] long? partId, [FromQuery] string? status, [FromQuery] long? locationId) =>
        Ok(_db.PartUnits
            .Where(u => partId == null || u.PartId == partId)
            .Where(u => status == null || u.Status == status)
            .Where(u => locationId == null || u.CurrentLocationId == locationId)
            .ToList());

    /// <summary>#25 ดึงรายละเอียดหน่วยอะไหล่</summary>
    [HttpGet("{id}")]
    public IActionResult GetById(long id)
    {
        var unit = _db.PartUnits.Find(id);
        return unit is null ? NotFound() : Ok(unit);
    }
}
