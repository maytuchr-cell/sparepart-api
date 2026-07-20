using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "System Admin")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    public record CreateUserRequest(string Username, string Email, string Password, long RoleId);
    public record UpdateUserRequest(string? Email, long? RoleId, bool? IsActive);

    /// <summary>#4 แสดงรายการผู้ใช้</summary>
    [HttpGet]
    public IActionResult GetAll() =>
        Ok(_db.Users.Select(u => new { u.UserId, u.Username, u.Email, u.RoleId, u.IsActive }).ToList());

    /// <summary>#5 สร้างผู้ใช้ใหม่</summary>
    [HttpPost]
    public IActionResult Create(CreateUserRequest req)
    {
        if (_db.Users.Any(u => u.Username == req.Username || u.Email == req.Email))
            return Conflict(new { message = "Username or email already exists." });
        if (!_db.Roles.Any(r => r.RoleId == req.RoleId))
            return BadRequest(new { message = "Invalid RoleId." });

        var user = new User
        {
            Username = req.Username,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            RoleId = req.RoleId,
        };
        _db.Users.Add(user);
        _db.SaveChanges();
        return Ok(new { user.UserId, user.Username, user.Email, user.RoleId });
    }

    /// <summary>#6 แก้ไขข้อมูลผู้ใช้</summary>
    [HttpPut("{id}")]
    public IActionResult Update(long id, UpdateUserRequest req)
    {
        var user = _db.Users.Find(id);
        if (user == null) return NotFound();
        if (req.Email != null) user.Email = req.Email;
        if (req.RoleId.HasValue) user.RoleId = req.RoleId.Value;
        if (req.IsActive.HasValue) user.IsActive = req.IsActive.Value;
        _db.SaveChanges();
        return Ok(new { user.UserId, user.Username, user.Email, user.RoleId, user.IsActive });
    }

    /// <summary>#7 ปิดใช้งานผู้ใช้ (soft-delete)</summary>
    [HttpDelete("{id}")]
    public IActionResult Deactivate(long id)
    {
        var user = _db.Users.Find(id);
        if (user == null) return NotFound();
        user.IsActive = false;
        _db.SaveChanges();
        return Ok(new { message = "User deactivated." });
    }
}
