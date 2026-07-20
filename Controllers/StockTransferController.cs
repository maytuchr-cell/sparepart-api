using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/stock-transfers")]
[Authorize(Roles = "System Admin,Staff")]
public class StockTransferController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public StockTransferController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateTransferRequest(long PartId, int Quantity, long FromLocationId, long ToLocationId, string RequestedBy);
    public record ApproveTransferRequest(string ApprovedBy);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#44 แสดงรายการคำขอโอนย้ายสต็อก (FR-ST-01)</summary>
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? status) =>
        Ok(_db.StockTransfers.Where(t => status == null || t.Status == status).ToList());

    /// <summary>#45 ดึงรายละเอียดคำขอโอนย้าย</summary>
    [HttpGet("{id}")]
    public IActionResult GetById(long id)
    {
        var t = _db.StockTransfers.Find(id);
        return t is null ? NotFound() : Ok(t);
    }

    /// <summary>#46 สร้างคำขอโอนย้ายสต็อกใหม่ (FR-ST-01)</summary>
    [HttpPost]
    public IActionResult Create(CreateTransferRequest req)
    {
        if (req.FromLocationId == req.ToLocationId) return BadRequest(new { message = "From and To locations must differ." });
        var transfer = new StockTransfer
        {
            PartId = req.PartId, Quantity = req.Quantity, FromLocationId = req.FromLocationId,
            ToLocationId = req.ToLocationId, RequestedBy = req.RequestedBy,
        };
        _db.StockTransfers.Add(transfer);
        _db.SaveChanges();
        return Ok(transfer);
    }

    /// <summary>#47 อนุมัติคำขอโอนย้าย — ลดต้นทาง เปลี่ยนสถานะเป็น InTransit (FR-ST-02)</summary>
    [HttpPut("{id}/approve")]
    public IActionResult Approve(long id, ApproveTransferRequest req)
    {
        var t = _db.StockTransfers.Find(id);
        if (t == null) return NotFound();
        if (t.Status != "Pending") return BadRequest(new { message = "Transfer is not Pending." });

        try
        {
            _stock.AdjustBulk(t.PartId, t.FromLocationId, null, t.Quantity, "Good",
                "TRANSFER", "StockTransfer", id.ToString(), CurrentUserId(), remark: "Transfer approved — source deducted, now in transit");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        t.Status = "InTransit";
        t.ApprovedBy = req.ApprovedBy;
        t.ConfirmedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return Ok(t);
    }

    /// <summary>#48 ยืนยันรับที่ปลายทาง — เพิ่มปลายทางผ่าน StockService</summary>
    [HttpPut("{id}/receive")]
    public IActionResult Receive(long id)
    {
        var t = _db.StockTransfers.Find(id);
        if (t == null) return NotFound();
        if (t.Status != "InTransit") return BadRequest(new { message = "Transfer is not InTransit." });

        _stock.AdjustBulk(t.PartId, null, t.ToLocationId, t.Quantity, "Good",
            "TRANSFER", "StockTransfer", id.ToString(), CurrentUserId(), remark: "Transfer received at destination");

        t.Status = "Received";
        t.ReceivedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return Ok(t);
    }
}
