using MealPlan.Api.Auth;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "ADMIN")]
public sealed class AdminAccountsController(AppDbContext db) : ControllerBase
{
    public sealed record CreateEmployeeRequest(string FullName, string Email, string Password, string? Phone, string EmployeeId, string Department);
    public sealed record CreateKitchenRequest(string FullName, string Email, string Password, string? Phone);

    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest req)
    {
        if (await db.TblUsers.AnyAsync(u => u.Email == req.Email || u.EmployeeId == req.EmployeeId))
            return Conflict(new { message = "Email or EmployeeId already exists." });

        var user = new TblUser
        {
            FullName = req.FullName,
            Email = req.Email,
            PasswordHash = TokenService.HashPassword(req.Password),
            Phone = req.Phone,
            Role = "EMPLOYEE",
            EmployeeId = req.EmployeeId,
            Department = req.Department,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        db.TblUsers.Add(user);
        await db.SaveChangesAsync();
        return Ok(new { user.UserId, user.FullName, user.Email, user.Role, user.EmployeeId, user.Department, user.IsActive });
    }

    [HttpPost("kitchen")]
    public async Task<IActionResult> CreateKitchen([FromBody] CreateKitchenRequest req)
    {
        if (await db.TblUsers.AnyAsync(u => u.Email == req.Email))
            return Conflict(new { message = "Email already exists." });

        var user = new TblUser
        {
            FullName = req.FullName,
            Email = req.Email,
            PasswordHash = TokenService.HashPassword(req.Password),
            Phone = req.Phone,
            Role = "KITCHEN",
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        db.TblUsers.Add(user);
        await db.SaveChangesAsync();
        return Ok(new { user.UserId, user.FullName, user.Email, user.Role, user.IsActive });
    }

    [HttpPatch("{userId:int}/status")]
    public async Task<IActionResult> SetActiveStatus(int userId, [FromQuery] bool isActive)
    {
        var user = await db.TblUsers.FindAsync(userId);
        if (user is null) return NotFound();

        user.IsActive = isActive;
        await db.SaveChangesAsync();
        return Ok(new { user.UserId, user.IsActive });
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetExternalCustomers()
    {
        var customers = await db.TblUsers
            .Where(u => u.Role == "CUSTOMER")
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new { u.UserId, u.FullName, u.Email, u.Phone, u.IsActive, u.CreatedAt })
            .ToListAsync();
        return Ok(customers);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAccounts([FromQuery] string? role = null)
    {
        var query = db.TblUsers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.Role == role);

        var users = await query
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(u => new { u.UserId, u.FullName, u.Email, u.Phone, u.Role, u.EmployeeId, u.Department, u.IsActive, u.CreatedAt })
            .ToListAsync();
        return Ok(users);
    }
}
