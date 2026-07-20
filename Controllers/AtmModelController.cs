using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/atm-models")]
[Authorize]
public class AtmModelController : ControllerBase
{
    private readonly AppDbContext _db;
    public AtmModelController(AppDbContext db) => _db = db;

    public record CreateAtmModelRequest(string ModelCode, string ModelName);
    public record LinkPartRequest(long PartId);

    /// <summary>#20 แสดงรายการรุ่น ATM</summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_db.AtmModels.ToList());

    /// <summary>#21 สร้างรุ่น ATM ใหม่</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin")]
    public IActionResult Create(CreateAtmModelRequest req)
    {
        if (_db.AtmModels.Any(m => m.ModelCode == req.ModelCode))
            return Conflict(new { message = "ModelCode already exists." });
        var m = new AtmModel { ModelCode = req.ModelCode, ModelName = req.ModelName };
        _db.AtmModels.Add(m);
        _db.SaveChanges();
        return Ok(m);
    }

    /// <summary>#22 แสดงอะไหล่ที่ใช้ได้กับรุ่นนี้</summary>
    [HttpGet("{id}/parts")]
    public IActionResult GetParts(long id)
    {
        if (!_db.AtmModels.Any(m => m.AtmModelId == id)) return NotFound();
        var parts = _db.AtmModelParts.Where(x => x.AtmModelId == id)
            .Include(x => x.Part).Select(x => x.Part).ToList();
        return Ok(parts);
    }

    /// <summary>#23 เชื่อมอะไหล่กับรุ่น ATM</summary>
    [HttpPost("{id}/parts")]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult LinkPart(long id, LinkPartRequest req)
    {
        if (!_db.AtmModels.Any(m => m.AtmModelId == id)) return NotFound(new { message = "AtmModel not found." });
        if (!_db.Parts.Any(p => p.PartId == req.PartId)) return NotFound(new { message = "Part not found." });
        if (_db.AtmModelParts.Any(x => x.AtmModelId == id && x.PartId == req.PartId))
            return Conflict(new { message = "Mapping already exists." });

        _db.AtmModelParts.Add(new AtmModelPart { AtmModelId = id, PartId = req.PartId });
        _db.SaveChanges();
        return Ok(new { message = "Linked." });
    }
}
