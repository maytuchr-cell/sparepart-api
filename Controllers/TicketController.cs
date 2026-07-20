using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StockService _stock;
    public TicketController(AppDbContext db, StockService stock) { _db = db; _stock = stock; }

    public record CreateTicketRequest(long RequestedByTechnicianId, string TechName, string? TechEmail, string? MachineModel, string? MainCause, long? RequestedPartId);
    public record ApproveRequest(long ApprovedPartId);
    public record RejectRequest(string? Reason);

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    /// <summary>#34 แสดงรายการใบงานเบิก (FR-IW-01)</summary>
    [HttpGet]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetAll([FromQuery] string? status) =>
        Ok(_db.Tickets.Where(t => status == null || t.Status == status).ToList());

    /// <summary>#35 ดึงรายละเอียดใบงานเบิก</summary>
    [HttpGet("{id}")]
    [Authorize(Roles = "System Admin,Staff,Audit")]
    public IActionResult GetById(long id)
    {
        var t = _db.Tickets.Find(id);
        return t is null ? NotFound() : Ok(t);
    }

    /// <summary>#36 สร้างใบงานเบิกใหม่ (Ticket-Based Withdrawal) — เรียกจาก Mobile app ของช่าง</summary>
    [HttpPost]
    public IActionResult Create(CreateTicketRequest req)
    {
        if (!_db.Technicians.Any(t => t.TechnicianId == req.RequestedByTechnicianId))
            return BadRequest(new { message = "Technician not found." });

        var ticket = new Models.Entities.Ticket
        {
            RequestedByTechnicianId = req.RequestedByTechnicianId, TechName = req.TechName, TechEmail = req.TechEmail,
            MachineModel = req.MachineModel, MainCause = req.MainCause, RequestedPartId = req.RequestedPartId,
        };
        _db.Tickets.Add(ticket);
        _db.SaveChanges();
        return Ok(ticket);
    }

    /// <summary>#37 ตรวจสอบยอดคงเหลือแบบ real-time ก่อนอนุมัติ (FR-IW-02)</summary>
    [HttpGet("{id}/stock-check")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult StockCheck(long id)
    {
        var ticket = _db.Tickets.Find(id);
        if (ticket == null) return NotFound();
        if (ticket.RequestedPartId == null) return BadRequest(new { message = "Ticket has no RequestedPartId." });

        var part = _db.Parts.Find(ticket.RequestedPartId.Value);
        if (part == null) return NotFound(new { message = "Part not found." });

        int available;
        if (part.TrackingType == "SERIAL")
            available = _db.PartUnits.Count(u => u.PartId == part.PartId && u.Status == "InStock");
        else
            available = _db.PartStockBalances.Where(s => s.PartId == part.PartId).Sum(s => s.GoodQty);

        return Ok(new { partId = part.PartId, partNo = part.PartNo, available, sufficient = available > 0 });
    }

    /// <summary>#38 อนุมัติใบงานเบิก — ตรวจสอบ MainCause ก่อน (FR-IW-03)</summary>
    [HttpPut("{id}/approve")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Approve(long id, ApproveRequest req)
    {
        var ticket = _db.Tickets.Find(id);
        if (ticket == null) return NotFound();
        if (ticket.Status != "Pending") return BadRequest(new { message = "Ticket is not Pending." });

        var part = _db.Parts.Find(req.ApprovedPartId);
        if (part == null || !part.IsActive) return BadRequest(new { message = "Part unavailable or inactive." });
        if (part.IsUnrepairable || (part.ExpiryDate.HasValue && part.ExpiryDate < DateTime.UtcNow))
            return BadRequest(new { message = $"{part.PartName} is flagged as expired/unrepairable and cannot be issued." });

        // FR-IW-03 rule 1: Main Cause Check — validated against AtmModelPart compatibility as a proxy
        // for "part matches Main Cause", since no separate MainCause->Part lookup table exists yet.
        if (!string.IsNullOrWhiteSpace(ticket.MachineModel))
        {
            var atmModel = _db.AtmModels.FirstOrDefault(m => m.ModelCode == ticket.MachineModel && m.IsActive);
            if (atmModel != null)
            {
                var assignedParts = _db.AtmModelParts.Where(p => p.AtmModelId == atmModel.AtmModelId).Select(p => p.PartId).ToList();
                if (assignedParts.Any() && !assignedParts.Contains(req.ApprovedPartId))
                    return BadRequest(new { message = $"Part '{part.PartName}' is not compatible with {atmModel.ModelName}. Cannot approve." });
            }
        }

        // dbFinal3.xlsx specifies LocationType=MAIN_WAREHOUSE, but the real seeded data only has
        // WAREHOUSE/D1_SHELF/DHL_CENTER/GRG/SCRAP — accept WAREHOUSE as a fallback until the
        // source data or the enum spec is reconciled with the design team.
        var mainWh = _db.Locations.FirstOrDefault(l => l.LocationType == "MAIN_WAREHOUSE")
            ?? _db.Locations.FirstOrDefault(l => l.LocationType == "WAREHOUSE");
        if (mainWh == null) return BadRequest(new { message = "Main warehouse location not configured." });

        try
        {
            var userId = CurrentUserId();
            if (part.TrackingType == "SERIAL")
            {
                var unit = _db.PartUnits.FirstOrDefault(u => u.PartId == part.PartId && u.Status == "InStock" && u.CurrentLocationId == mainWh.LocationId);
                if (unit == null) return BadRequest(new { message = "No available serial unit in stock." });
                _stock.AdjustUnit(unit.PartUnitId, null, "Issued", "ISSUE", "Ticket", id.ToString(), userId, remark: $"Issued for ticket TK-{id:0000}");
            }
            else
            {
                _stock.AdjustBulk(part.PartId, mainWh.LocationId, null, 1, "Good", "ISSUE", "Ticket", id.ToString(), userId, remark: $"Issued for ticket TK-{id:0000}");
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        ticket.ApprovedPartId = req.ApprovedPartId;
        ticket.Status = "Approved";
        ticket.ApprovedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return Ok(ticket);
    }

    /// <summary>#39 ปฏิเสธใบงานเบิก</summary>
    [HttpPut("{id}/reject")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Reject(long id, RejectRequest req)
    {
        var ticket = _db.Tickets.Find(id);
        if (ticket == null) return NotFound();
        if (ticket.Status != "Pending") return BadRequest(new { message = "Ticket is not Pending." });
        ticket.Status = "Rejected";
        _db.SaveChanges();
        return Ok(ticket);
    }
}
