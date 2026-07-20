using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/stock-counts")]
[Authorize(Roles = "System Admin,Staff")]
public class StockCountController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public StockCountController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateStockCountRequest(string CountType, string Period, int SampleSize = 20);
    public record SubmitLineRequest(long PartId, long LocationId, int PhysicalQty);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#49 แสดงรายการรอบตรวจนับสต็อก (FR-SC-01)</summary>
    [HttpGet]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetAll() => Ok(_db.StockCounts.ToList());

    /// <summary>#50 สร้างรอบตรวจนับใหม่ (Cycle/Annual) — สุ่มเลือกรายการ + Freeze ระบบถ้าเป็น Annual (FR-SC-02)</summary>
    [HttpPost]
    public IActionResult Create(CreateStockCountRequest req)
    {
        if (req.CountType != "Cycle" && req.CountType != "Annual")
            return BadRequest(new { message = "CountType must be Cycle or Annual." });

        var count = new StockCount { CountType = req.CountType, Period = req.Period };
        _db.StockCounts.Add(count);
        _db.SaveChanges();

        var balances = _db.PartStockBalances.OrderBy(_ => Guid.NewGuid()).Take(req.SampleSize).ToList();
        foreach (var b in balances)
        {
            _db.StockCountLines.Add(new StockCountLine
            {
                StockCountId = count.StockCountId, PartId = b.PartId, LocationId = b.LocationId, SystemQty = b.GoodQty,
            });
        }

        if (req.CountType == "Annual")
        {
            count.IsSystemFrozen = true;
            var settings = _db.SystemSettings.FirstOrDefault() ?? new SystemSettings();
            settings.IsFrozen = true;
            settings.FrozenAt = DateTime.UtcNow;
            if (settings.SystemSettingsId == 0) _db.SystemSettings.Add(settings);
        }
        _db.SaveChanges();
        return Ok(count);
    }

    /// <summary>#51 แสดงรายการนับต่อ Part x Location (FR-SC-03)</summary>
    [HttpGet("{id}/lines")]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetLines(long id)
    {
        if (!_db.StockCounts.Any(c => c.StockCountId == id)) return NotFound();
        return Ok(_db.StockCountLines.Where(l => l.StockCountId == id).ToList());
    }

    /// <summary>#52 บันทึกจำนวนที่นับได้จริง ระบบคำนวณ Variance อัตโนมัติ</summary>
    [HttpPost("{id}/lines")]
    public IActionResult SubmitLine(long id, SubmitLineRequest req)
    {
        var line = _db.StockCountLines.FirstOrDefault(l => l.StockCountId == id && l.PartId == req.PartId && l.LocationId == req.LocationId);
        if (line == null) return NotFound(new { message = "Count line not found." });
        line.PhysicalQty = req.PhysicalQty;
        line.Variance = req.PhysicalQty - line.SystemQty;
        _db.SaveChanges();
        return Ok(line);
    }

    /// <summary>#53 ปิดรอบตรวจนับ — ปรับยอด PartStockBalance ตามผลต่างที่อนุมัติ แล้วปลด Freeze</summary>
    [HttpPut("{id}/complete")]
    public IActionResult Complete(long id)
    {
        var count = _db.StockCounts.Find(id);
        if (count == null) return NotFound();
        if (count.Status == "Completed") return BadRequest(new { message = "Already completed." });

        var lines = _db.StockCountLines.Where(l => l.StockCountId == id && l.PhysicalQty.HasValue && l.Variance != 0).ToList();
        foreach (var line in lines)
        {
            if (line.Variance > 0)
                _stock.AdjustBulk(line.PartId, null, line.LocationId, line.Variance, "Good", "ADJUST", "StockCount", id.ToString(), CurrentUserId(), remark: "Reconciliation adjust (+)");
            else if (line.Variance < 0)
                _stock.AdjustBulk(line.PartId, line.LocationId, null, -line.Variance, "Good", "ADJUST", "StockCount", id.ToString(), CurrentUserId(), remark: "Reconciliation adjust (-)");
            line.AdjustApproved = true;
        }

        count.Status = "Completed";
        if (count.IsSystemFrozen)
        {
            var settings = _db.SystemSettings.FirstOrDefault();
            if (settings != null) { settings.IsFrozen = false; settings.FrozenAt = null; }
        }
        _db.SaveChanges();
        return Ok(count);
    }
}
