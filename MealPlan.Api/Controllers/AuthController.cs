using System.Security.Claims;
using MealPlan.Api.Auth;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(AppDbContext db, TokenService tokens) : ControllerBase
{
    public sealed record LoginRequest(string Email, string Password);
    public sealed record RegisterCustomerRequest(string FullName, string Email, string Password, string? Phone);
    public sealed record UpdateProfileRequest(string FullName, string? Phone);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var hash = TokenService.HashPassword(req.Password);
        var user = await db.TblUsers
            .FirstOrDefaultAsync(u => u.Email == req.Email && u.PasswordHash == hash);

        if (user is null) return Unauthorized(new { message = "Invalid email or password." });
        if (!user.IsActive) return Forbid();

        var token = tokens.CreateToken(user.UserId, user.Email, user.Role, user.FullName);
        return Ok(new
        {
            token,
            user = new { user.UserId, user.FullName, user.Email, user.Role, user.EmployeeId, user.Department }
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> RegisterCustomer([FromBody] RegisterCustomerRequest req)
    {
        if (await db.TblUsers.AnyAsync(u => u.Email == req.Email))
            return Conflict(new { message = "Email already registered." });

        var user = new TblUser
        {
            FullName = req.FullName,
            Email = req.Email,
            PasswordHash = TokenService.HashPassword(req.Password),
            Phone = req.Phone,
            Role = "CUSTOMER",
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        db.TblUsers.Add(user);
        await db.SaveChangesAsync();

        var token = tokens.CreateToken(user.UserId, user.Email, user.Role, user.FullName);
        return Ok(new
        {
            token,
            user = new { user.UserId, user.FullName, user.Email, user.Role }
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout() => Ok(new { message = "Logged out. Discard token on client." });

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.TblUsers
            .Where(u => u.UserId == userId)
            .Select(u => new { u.UserId, u.FullName, u.Email, u.Phone, u.Role, u.EmployeeId, u.Department, u.IsActive, u.CreatedAt })
            .FirstOrDefaultAsync();

        return user is null ? NotFound() : Ok(user);
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.TblUsers.FindAsync(userId);
        if (user is null) return NotFound();

        user.FullName = req.FullName;
        user.Phone = req.Phone;
        await db.SaveChangesAsync();
        return Ok(new { user.UserId, user.FullName, user.Email, user.Phone, user.Role });
    }
}
