using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/returns")]
[Authorize(Roles = "System Admin,Staff")]
public class ReturnController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public ReturnController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateReturnRequest(long TicketId, long PartId, string Condition, string SourceType, long FromLocationId, long ToLocationId, string ReturnedBy, decimal? ReturnLogisticsCost);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#40 แสดงรายการคำขอคืนอะไหล่ (FR-RT-01)</summary>
    [HttpGet]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetAll() => Ok(_db.ReturnRequests.ToList());

    /// <summary>#41 ดึงรายละเอียดการคืนอะไหล่</summary>
    [HttpGet("{id}")]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetById(long id)
    {
        var r = _db.ReturnRequests.Find(id);
        return r is null ? NotFound() : Ok(r);
    }

    /// <summary>#42 บันทึกการคืนอะไหล่ ผูกกับ Ticket ต้นทาง (FR-RT-02 ข้อ 1-2, FR-RT-04)</summary>
    [HttpPost]
    public IActionResult Create(CreateReturnRequest req)
    {
        var ticket = _db.Tickets.Find(req.TicketId);
        if (ticket == null) return NotFound(new { message = "Ticket not found." });

        // FR-RT-02 rule 1: must match the part issued on this ticket, unless it's a registered equivalent (rule 2)
        if (ticket.ApprovedPartId != req.PartId)
        {
            var isEquivalent = _db.EquivalentParts.Any(e =>
                (e.PartId == ticket.ApprovedPartId && e.EquivalentPartId == req.PartId) ||
                (e.PartId == req.PartId && e.EquivalentPartId == ticket.ApprovedPartId));
            if (!isEquivalent)
                return BadRequest(new { message = "Returned part does not match the ticket's issued part or a registered equivalent (FR-RT-02)." });
        }

        var ret = new ReturnRequest
        {
            TicketId = req.TicketId, PartId = req.PartId, Condition = req.Condition, SourceType = req.SourceType,
            FromLocationId = req.FromLocationId, ToLocationId = req.ToLocationId, ReturnedBy = req.ReturnedBy,
            ReturnLogisticsCost = req.ReturnLogisticsCost,
        };
        _db.ReturnRequests.Add(ret);
        _db.SaveChanges();
        return Ok(ret);
    }

    /// <summary>#43 ยืนยันรับคืน — ตัดเข้า PartStockBalance ผ่าน StockService</summary>
    [HttpPut("{id}/confirm")]
    public IActionResult Confirm(long id)
    {
        var ret = _db.ReturnRequests.Find(id);
        if (ret == null) return NotFound();
        if (ret.Status != "Pending") return BadRequest(new { message = "Already confirmed." });

        try
        {
            _stock.AdjustBulk(ret.PartId, null, ret.ToLocationId, 1, ret.Condition,
                "RETURN", "ReturnRequest", id.ToString(), CurrentUserId(),
                remark: $"Returned from {ret.SourceType}", cost: ret.ReturnLogisticsCost);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        ret.Status = "Confirmed";
        _db.SaveChanges();
        return Ok(ret);
    }
}
