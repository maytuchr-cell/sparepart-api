using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    public record CreateCategoryRequest(string CategoryName);

    /// <summary>#14 แสดงรายการหมวดหมู่</summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_db.Categories.ToList());

    /// <summary>#15 สร้างหมวดหมู่ใหม่</summary>
    [HttpPost]
    [Authorize(Roles = "System Admin")]
    public IActionResult Create(CreateCategoryRequest req)
    {
        if (_db.Categories.Any(c => c.CategoryName == req.CategoryName))
            return Conflict(new { message = "CategoryName already exists." });
        var cat = new Category { CategoryName = req.CategoryName };
        _db.Categories.Add(cat);
        _db.SaveChanges();
        return Ok(cat);
    }
}
