using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SparepartApi.Data;
using SparepartApi.Services;
using System.Security.Claims;

namespace SparepartApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;
    public AuthController(AppDbContext db, JwtService jwt) { _db = db; _jwt = jwt; }

    public record LoginRequest(string Username, string Password);

    /// <summary>#1 ยืนยันตัวตนและออก token</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login(LoginRequest req)
    {
        var user = _db.Users.Include(u => u.Role).FirstOrDefault(u => u.Username == req.Username && u.IsActive);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid username or password." });

        var token = _jwt.GenerateToken(user, user.Role.RoleName);
        return Ok(new { success = true, token, id = user.UserId, username = user.Username, roleId = user.RoleId });
    }

    /// <summary>#2 ยกเลิก session ปัจจุบัน (stateless JWT — client discards the token)</summary>
    [HttpPost("logout")]
    public IActionResult Logout() => Ok(new { success = true });

    /// <summary>#3 ดึงโปรไฟล์ผู้ใช้ที่ login อยู่</summary>
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserId == userId);
        if (user == null) return Unauthorized();
        return Ok(new { id = user.UserId, username = user.Username, email = user.Email, roleId = user.RoleId, isActive = user.IsActive });
    }
}
