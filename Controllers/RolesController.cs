using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Roles = "System Admin")]
public class RolesController : ControllerBase
{
    private readonly AppDbContext _db;
    public RolesController(AppDbContext db) => _db = db;

    /// <summary>#8 แสดงรายการบทบาท</summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_db.Roles.ToList());
}
