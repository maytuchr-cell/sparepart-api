using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

// Backed by the dbFinal3 EquivalentPart pair table (bidirectional 2-part pairs), not a separate
// EquivalentGroup entity — resolves the EquivalentGroup-vs-EquivalentPart conflict flagged earlier
// in favor of dbFinal3 (source of truth for DB). Routes kept as /api/equivalent-groups for API continuity;
// a "group" here means the set of parts transitively linked by pair rows.
[ApiController]
[Route("api/equivalent-groups")]
[Authorize]
public class EquivalentGroupController : ControllerBase
{
    private readonly AppDbContext _db;
    public EquivalentGroupController(AppDbContext db) => _db = db;

    public record CreatePairRequest(long PartId, long EquivalentPartId);
    public record AddMemberRequest(long PartId);

    /// <summary>#26 แสดงกลุ่มอะไหล่ที่เทียบเคียงกันได้</summary>
    [HttpGet]
    public IActionResult GetAll() =>
        Ok(_db.EquivalentParts.Include(x => x.Part).Include(x => x.EquivalentPartRef)
            .Select(x => new { x.EquivalentPartRowId, x.PartId, x.EquivalentPartId }).ToList());

    /// <summary>#27 สร้างกลุ่มอะไหล่เทียบเคียงใหม่ (สร้างคู่แรก)</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Create(CreatePairRequest req)
    {
        if (req.PartId == req.EquivalentPartId) return BadRequest(new { message = "PartId and EquivalentPartId must differ." });
        var exists = _db.EquivalentParts.Any(x =>
            (x.PartId == req.PartId && x.EquivalentPartId == req.EquivalentPartId) ||
            (x.PartId == req.EquivalentPartId && x.EquivalentPartId == req.PartId));
        if (exists) return Conflict(new { message = "Pair already exists (in either direction)." });

        var row = new EquivalentPart { PartId = req.PartId, EquivalentPartId = req.EquivalentPartId };
        _db.EquivalentParts.Add(row);
        _db.SaveChanges();
        return Ok(row);
    }

    /// <summary>#28 เพิ่มอะไหล่เข้ากลุ่มเทียบเคียง — ผูก PartId ใหม่กับทุกชิ้นที่อยู่ในกลุ่มเดิมของแถวนี้</summary>
    [HttpPost("{id}/members")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult AddMember(long id, AddMemberRequest req)
    {
        var seed = _db.EquivalentParts.Find(id);
        if (seed == null) return NotFound(new { message = "Equivalent pair not found." });

        var groupPartIds = new HashSet<long> { seed.PartId, seed.EquivalentPartId };
        bool changed = true;
        while (changed)
        {
            changed = false;
            var more = _db.EquivalentParts
                .Where(x => groupPartIds.Contains(x.PartId) || groupPartIds.Contains(x.EquivalentPartId))
                .ToList();
            foreach (var r in more)
            {
                if (groupPartIds.Add(r.PartId)) changed = true;
                if (groupPartIds.Add(r.EquivalentPartId)) changed = true;
            }
        }

        if (groupPartIds.Contains(req.PartId)) return Conflict(new { message = "Part already in this group." });

        var added = new List<EquivalentPart>();
        foreach (var pid in groupPartIds)
        {
            var row = new EquivalentPart { PartId = pid, EquivalentPartId = req.PartId };
            _db.EquivalentParts.Add(row);
            added.Add(row);
        }
        _db.SaveChanges();
        return Ok(added);
    }
}
