using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/locations")]
[Authorize]
public class LocationsController : ControllerBase
{
    private readonly AppDbContext _db;
    public LocationsController(AppDbContext db) => _db = db;

    public record CreateLocationRequest(string LocationName, string LocationType, long? TechnicianId);

    /// <summary>#16 แสดงรายการสถานที่ (FR-MD-02)</summary>
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? locationType) =>
        Ok(_db.Locations.Where(l => locationType == null || l.LocationType == locationType).ToList());

    /// <summary>#17 สร้างสถานที่ใหม่</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin")]
    public IActionResult Create(CreateLocationRequest req)
    {
        var loc = new Location { LocationName = req.LocationName, LocationType = req.LocationType, TechnicianId = req.TechnicianId };
        _db.Locations.Add(loc);
        _db.SaveChanges();
        return Ok(loc);
    }
}
