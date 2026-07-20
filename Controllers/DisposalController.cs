using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/disposals")]
[Authorize(Roles = "System Admin,Staff")]
public class DisposalController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public DisposalController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateDisposalRequest(long PartId, long? PartUnitId, int Quantity, long LocationId, string ReasonCode, string RequestedBy);
    public record ApproveDisposalRequest(string ApprovedBy);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#54 แสดงรายการคำขอทำลายอะไหล่</summary>
    [HttpGet]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetAll([FromQuery] string? status) =>
        Ok(_db.DisposalRequests.Where(d => status == null || d.Status == status).ToList());

    /// <summary>#55 สร้างคำขอทำลายพร้อม ReasonCode (FR-DP-03)</summary>
    [HttpPost]
    public IActionResult Create(CreateDisposalRequest req)
    {
        if (!_db.Parts.Any(p => p.PartId == req.PartId)) return NotFound(new { message = "Part not found." });
        var disposal = new DisposalRequest
        {
            PartId = req.PartId, PartUnitId = req.PartUnitId, Quantity = req.Quantity,
            LocationId = req.LocationId, ReasonCode = req.ReasonCode, RequestedBy = req.RequestedBy,
        };
        _db.DisposalRequests.Add(disposal);
        _db.SaveChanges();
        return Ok(disposal);
    }

    /// <summary>#56 อนุมัติคำขอทำลาย — ย้ายไป Location 'Scrap' อัตโนมัติ + ตัดสต็อกถาวร (FR-DP-02, FR-DP-04)</summary>
    [HttpPut("{id}/approve")]
    public IActionResult Approve(long id, ApproveDisposalRequest req)
    {
        var d = _db.DisposalRequests.Find(id);
        if (d == null) return NotFound();
        if (d.Status != "Pending") return BadRequest(new { message = "Disposal request is not Pending." });

        var scrap = _db.Locations.FirstOrDefault(l => l.LocationType == "SCRAP" || l.LocationName == "Scrap");
        if (scrap == null) return BadRequest(new { message = "Scrap location not configured." });

        var userId = CurrentUserId();
        if (d.PartUnitId.HasValue)
        {
            _stock.AdjustUnit(d.PartUnitId.Value, scrap.LocationId, "Disposed", "DISPOSE", "DisposalRequest", id.ToString(), userId, remark: d.ReasonCode);
        }
        else
        {
            try
            {
                _stock.AdjustBulk(d.PartId, d.LocationId, null, d.Quantity, "Good", "DISPOSE", "DisposalRequest", id.ToString(), userId, remark: d.ReasonCode);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        d.Status = "Disposed";
        d.ApprovedBy = req.ApprovedBy;
        d.DisposedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return Ok(d);
    }
}
