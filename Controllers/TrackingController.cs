using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/tracking")]
[Authorize(Roles = "System Admin,Staff,Audit")]
public class TrackingController : ControllerBase
{
    private readonly AppDbContext _db;
    public TrackingController(AppDbContext db) => _db = db;

    /// <summary>#62 ติดตามสถานะใบงาน/พัสดุ</summary>
    [HttpGet("{ticketId}")]
    public IActionResult TrackTicket(long ticketId)
    {
        var ticket = _db.Tickets.Find(ticketId);
        if (ticket == null) return NotFound();

        var moves = _db.PartMovements.Where(m => m.RefType == "Ticket" && m.RefId == ticketId.ToString())
            .OrderBy(m => m.CreatedAt).ToList();
        var returns = _db.ReturnRequests.Where(r => r.TicketId == ticketId).ToList();

        return Ok(new { ticket, movements = moves, returns });
    }

    /// <summary>#63 ค้นหาประวัติเต็มของ Serial No (รับเข้า → เบิกจ่าย → คืน/ทำลาย)</summary>
    [HttpGet("serial/{serialNo}")]
    public IActionResult TrackSerial(string serialNo)
    {
        var unit = _db.PartUnits.FirstOrDefault(u => u.SerialNo == serialNo);
        if (unit == null) return NotFound();
        var moves = _db.PartMovements.Where(m => m.PartUnitId == unit.PartUnitId).OrderBy(m => m.CreatedAt).ToList();
        return Ok(new { unit, movements = moves });
    }
}
