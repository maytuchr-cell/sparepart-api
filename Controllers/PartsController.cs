using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/parts")]
[Authorize]
public class PartsController : ControllerBase
{
    private readonly AppDbContext _db;
    public PartsController(AppDbContext db) => _db = db;

    public record CreatePartRequest(string PartNo, string PartName, string TrackingType, bool IsConsumable, string? Unit, int MinStock = 1, int MaxStock = 100, int ReorderPoint = 3);
    public record UpdatePartRequest(string? PartName, bool? IsActive, string? Unit, int? MinStock, int? MaxStock, int? ReorderPoint, bool? IsUnrepairable, DateTime? ExpiryDate);

    /// <summary>#10 แสดงรายการอะไหล่</summary>
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? search, [FromQuery] string? trackingType) =>
        Ok(_db.Parts
            .Where(p => search == null || p.PartNo.Contains(search) || p.PartName.Contains(search))
            .Where(p => trackingType == null || p.TrackingType == trackingType)
            .ToList());

    /// <summary>#11 ดึงรายละเอียดอะไหล่</summary>
    [HttpGet("{id}")]
    public IActionResult GetById(long id)
    {
        var part = _db.Parts.Find(id);
        return part is null ? NotFound() : Ok(part);
    }

    /// <summary>#12 สร้างอะไหล่ใหม่</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Create(CreatePartRequest req)
    {
        if (_db.Parts.Any(p => p.PartNo == req.PartNo))
            return Conflict(new { message = "PartNo already exists." });
        if (req.TrackingType != "SERIAL" && req.TrackingType != "BULK")
            return BadRequest(new { message = "TrackingType must be SERIAL or BULK." });

        var part = new Part
        {
            PartNo = req.PartNo, PartName = req.PartName, TrackingType = req.TrackingType,
            IsConsumable = req.IsConsumable, Unit = req.Unit,
            MinStock = req.MinStock, MaxStock = req.MaxStock, ReorderPoint = req.ReorderPoint,
        };
        _db.Parts.Add(part);
        _db.SaveChanges();
        return Ok(part);
    }

    /// <summary>#13 แก้ไขอะไหล่</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Update(long id, UpdatePartRequest req)
    {
        var part = _db.Parts.Find(id);
        if (part == null) return NotFound();
        if (req.PartName != null) part.PartName = req.PartName;
        if (req.IsActive.HasValue) part.IsActive = req.IsActive.Value;
        if (req.Unit != null) part.Unit = req.Unit;
        if (req.MinStock.HasValue) part.MinStock = req.MinStock.Value;
        if (req.MaxStock.HasValue) part.MaxStock = req.MaxStock.Value;
        if (req.ReorderPoint.HasValue) part.ReorderPoint = req.ReorderPoint.Value;
        if (req.IsUnrepairable.HasValue) part.IsUnrepairable = req.IsUnrepairable.Value;
        if (req.ExpiryDate.HasValue) part.ExpiryDate = req.ExpiryDate.Value;
        part.UpdatedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return Ok(part);
    }

    /// <summary>Auto-flagged parts (Expired/Unrepairable) — used by DP module (FR-DP-01)</summary>
    [HttpGet("flagged")]
    public IActionResult GetFlagged() =>
        Ok(_db.Parts.Where(p => p.IsActive && (p.IsUnrepairable || (p.ExpiryDate != null && p.ExpiryDate < DateTime.UtcNow))).ToList());
}
