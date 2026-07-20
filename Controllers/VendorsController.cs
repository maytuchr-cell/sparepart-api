using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/vendors")]
[Authorize]
public class VendorsController : ControllerBase
{
    private readonly AppDbContext _db;
    public VendorsController(AppDbContext db) => _db = db;

    public record CreateVendorRequest(string VendorName, string? ContactInfo);

    /// <summary>#18 แสดงรายการผู้ขาย/ผู้ผลิต</summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_db.Vendors.ToList());

    /// <summary>#19 สร้างผู้ขายใหม่</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin,Staff")]
    public IActionResult Create(CreateVendorRequest req)
    {
        var v = new Vendor { VendorName = req.VendorName, ContactInfo = req.ContactInfo };
        _db.Vendors.Add(v);
        _db.SaveChanges();
        return Ok(v);
    }
}
