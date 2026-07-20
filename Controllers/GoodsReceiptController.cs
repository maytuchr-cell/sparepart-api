using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Models.Entities;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/goods-receipts")]
[Authorize(Roles = "System Admin,Staff")]
public class GoodsReceiptController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public GoodsReceiptController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateGrRequest(string Source, string? RefDocument, long? VendorId, long TargetLocationId, string ReceivedBy, decimal? HandlingCost);
    public record AddLineRequest(long PartId, int Quantity, string Condition, string? SerialNo, bool IsManualAdjust, string? Remarks);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#29 แสดงรายการใบรับเข้า (FR-GR-01)</summary>
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? source, [FromQuery] long? vendorId) =>
        Ok(_db.GoodsReceipts
            .Where(g => source == null || g.Source == source)
            .Where(g => vendorId == null || g.VendorId == vendorId)
            .Include(g => g.Lines).ToList());

    /// <summary>#30 ดึงรายละเอียดใบรับเข้า</summary>
    [HttpGet("{id}")]
    public IActionResult GetById(long id)
    {
        var gr = _db.GoodsReceipts.Include(g => g.Lines).FirstOrDefault(g => g.GoodsReceiptId == id);
        return gr is null ? NotFound() : Ok(gr);
    }

    /// <summary>#31 สร้างหัวเอกสารรับเข้าใหม่ (FR-GR-04)</summary>
    [HttpPost]
    public IActionResult Create(CreateGrRequest req)
    {
        if (req.Source != "GRG" && req.Source != "LocalVendor")
            return BadRequest(new { message = "Source must be GRG or LocalVendor." });
        if (!_db.Locations.Any(l => l.LocationId == req.TargetLocationId))
            return BadRequest(new { message = "Invalid TargetLocationId." });

        var gr = new GoodsReceipt
        {
            Source = req.Source, RefDocument = req.RefDocument, VendorId = req.VendorId,
            TargetLocationId = req.TargetLocationId, ReceivedBy = req.ReceivedBy, HandlingCost = req.HandlingCost,
        };
        _db.GoodsReceipts.Add(gr);
        _db.SaveChanges();
        return Ok(gr);
    }

    /// <summary>#32 เพิ่มรายการอะไหล่ในใบรับเข้า แยก Good/Defective (FR-GR-03)</summary>
    [HttpPost("{id}/lines")]
    public IActionResult AddLine(long id, AddLineRequest req)
    {
        var gr = _db.GoodsReceipts.Find(id);
        if (gr == null) return NotFound(new { message = "GoodsReceipt not found." });
        if (gr.Status != "Draft") return BadRequest(new { message = "Cannot add lines after confirmation." });
        if (req.Condition != "Good" && req.Condition != "Defective")
            return BadRequest(new { message = "Condition must be Good or Defective." });
        if (req.IsManualAdjust && string.IsNullOrWhiteSpace(req.Remarks))
            return BadRequest(new { message = "Remarks required for manual adjustments (FR-GR-05)." });

        var part = _db.Parts.Find(req.PartId);
        if (part == null) return NotFound(new { message = "Part not found." });
        if (part.TrackingType == "SERIAL" && string.IsNullOrWhiteSpace(req.SerialNo))
            return BadRequest(new { message = "SerialNo required for SERIAL parts." });

        var line = new GoodsReceiptLine
        {
            GoodsReceiptId = id, PartId = req.PartId, Quantity = req.Quantity, Condition = req.Condition,
            SerialNo = req.SerialNo, IsManualAdjust = req.IsManualAdjust, Remarks = req.Remarks,
        };
        _db.GoodsReceiptLines.Add(line);
        _db.SaveChanges();
        return Ok(line);
    }

    /// <summary>#33 ยืนยันรับเข้า — ตัดเข้า PartStockBalance/PartUnit ผ่าน StockService</summary>
    [HttpPut("{id}/confirm")]
    public IActionResult Confirm(long id)
    {
        var gr = _db.GoodsReceipts.Include(g => g.Lines).FirstOrDefault(g => g.GoodsReceiptId == id);
        if (gr == null) return NotFound();
        if (gr.Status != "Draft") return BadRequest(new { message = "Already confirmed." });
        if (!gr.Lines.Any()) return BadRequest(new { message = "No lines to confirm." });

        var userId = CurrentUserId();
        try
        {
            foreach (var line in gr.Lines)
            {
                var part = _db.Parts.Find(line.PartId)!;
                if (part.TrackingType == "SERIAL")
                {
                    var unit = new PartUnit
                    {
                        PartId = line.PartId, SerialNo = line.SerialNo!, Status = "InStock",
                        CurrentLocationId = gr.TargetLocationId, VendorId = gr.VendorId,
                    };
                    _db.PartUnits.Add(unit);
                    _db.SaveChanges();
                    _stock.AdjustUnit(unit.PartUnitId, gr.TargetLocationId, "InStock", "RECEIVE", "GoodsReceipt", id.ToString(), userId);
                }
                else
                {
                    _stock.AdjustBulk(line.PartId, null, gr.TargetLocationId, line.Quantity, line.Condition,
                        "RECEIVE", "GoodsReceipt", id.ToString(), userId, cost: gr.HandlingCost);
                }
            }
            gr.Status = "Confirmed";
            _db.SaveChanges();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        return Ok(gr);
    }
}
