using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "System Admin,Audit")]
public class ReportController : ControllerBase
{
    private readonly AppDbContext _db;
    public ReportController(AppDbContext db) => _db = db;

    /// <summary>#59 รายงานรับ/จ่าย/โอน/คืน/ปรับปรุง (FR-RP-01)</summary>
    [HttpGet("audit-checklist")]
    public IActionResult AuditChecklist([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? movementType)
    {
        var q = _db.PartMovements.AsQueryable();
        if (from.HasValue) q = q.Where(m => m.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(m => m.CreatedAt <= to.Value);
        if (!string.IsNullOrWhiteSpace(movementType)) q = q.Where(m => m.MovementType == movementType);
        return Ok(q.OrderByDescending(m => m.CreatedAt).ToList());
    }

    /// <summary>#60 สรุปยอดอะไหล่รายตัวสำหรับ Lifecycle Report (FR-RP-02)</summary>
    [HttpGet("part-lifecycle/{partId}")]
    public IActionResult PartLifecycle(long partId)
    {
        var part = _db.Parts.Find(partId);
        if (part == null) return NotFound();

        var moves = _db.PartMovements.Where(m => m.PartId == partId).ToList();
        var summary = moves.GroupBy(m => m.MovementType)
            .Select(g => new { movementType = g.Key, totalQuantity = g.Sum(x => x.Quantity) }).ToList();
        var currentTotal = _db.PartStockBalances.Where(s => s.PartId == partId).Sum(s => s.GoodQty + s.DefectiveQty);

        return Ok(new { part.PartId, part.PartNo, part.PartName, movementSummary = summary, currentStock = currentTotal });
    }

    /// <summary>#61 ตรวจสอบยอด PartStockBalance เทียบกับผลรวม PartMovement (FR-RP-02 Validation and Reconciliation)</summary>
    [HttpGet("reconciliation")]
    public IActionResult Reconciliation()
    {
        var parts = _db.Parts.Where(p => p.TrackingType == "BULK").ToList();
        var results = parts.Select(p =>
        {
            var balanceTotal = _db.PartStockBalances.Where(s => s.PartId == p.PartId).Sum(s => s.GoodQty + s.DefectiveQty);
            var moves = _db.PartMovements.Where(m => m.PartId == p.PartId).ToList();
            var received = moves.Where(m => m.MovementType is "RECEIVE" or "RETURN" or "ADJUST" && m.ToLocationId != null).Sum(m => m.Quantity);
            var issued = moves.Where(m => m.MovementType is "ISSUE" or "DISPOSE" or "ADJUST" && m.FromLocationId != null).Sum(m => m.Quantity);
            var expected = received - issued;
            return new { p.PartId, p.PartNo, balanceTotal, expectedFromMovements = expected, matches = balanceTotal == expected };
        }).Where(r => !r.matches).ToList();

        return Ok(new { mismatchCount = results.Count, mismatches = results });
    }
}
