using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "System Admin,Staff")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    public DashboardController(AppDbContext db) => _db = db;

    /// <summary>#57 สรุปยอดสำหรับ Dashboard แยกตามคลัง (FR-MC-02)</summary>
    [HttpGet("summary")]
    public IActionResult Summary()
    {
        var byLocation = _db.PartStockBalances
            .GroupBy(s => s.LocationId)
            .Select(g => new { locationId = g.Key, goodQty = g.Sum(x => x.GoodQty), defectiveQty = g.Sum(x => x.DefectiveQty) })
            .ToList();
        return Ok(new
        {
            totalParts = _db.Parts.Count(p => p.IsActive),
            pendingTickets = _db.Tickets.Count(t => t.Status == "Pending"),
            pendingTransfers = _db.StockTransfers.Count(t => t.Status == "Pending"),
            pendingDisposals = _db.DisposalRequests.Count(d => d.Status == "Pending"),
            stockByLocation = byLocation,
        });
    }

    /// <summary>#58 แจ้งเตือนอะไหล่ต่ำกว่า MinStock/ReorderPoint หรือสูงกว่า MaxStock (FR-MC-01)</summary>
    /// <remarks>
    /// Gap flagged in apiNineModules.xlsx: spec also requires Email delivery of this alert.
    /// This endpoint currently returns on-screen data only — no SMTP integration is configured yet.
    /// </remarks>
    [HttpGet("alerts")]
    public IActionResult Alerts()
    {
        var totals = _db.PartStockBalances.GroupBy(s => s.PartId).Select(g => new { PartId = g.Key, Qty = g.Sum(x => x.GoodQty) }).ToList();
        var parts = _db.Parts.Where(p => p.IsActive).ToList();
        var alerts = parts.Select(p =>
        {
            var qty = totals.FirstOrDefault(t => t.PartId == p.PartId)?.Qty ?? 0;
            string? alertType = qty <= p.MinStock ? "Below Min" : qty <= p.ReorderPoint ? "Reorder" : qty > p.MaxStock ? "Over Max" : null;
            return new { p.PartId, p.PartNo, p.PartName, StockQuantity = qty, p.MinStock, p.MaxStock, p.ReorderPoint, alertType };
        }).Where(a => a.alertType != null).ToList();
        return Ok(alerts);
    }
}
