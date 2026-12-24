using System.Security.Claims;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "EMPLOYEE,CUSTOMER")]
public sealed class PreferencesController(AppDbContext db) : ControllerBase
{
    public sealed record UpdateUserPreferencesRequest(List<int> PreferenceIds);

    [HttpGet("master")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMasterPreferences()
    {
        var list = await db.TblPreferences
            .OrderBy(p => p.Priority).ThenBy(p => p.Type).ThenBy(p => p.Name)
            .Select(p => new { p.PreferenceId, p.Type, p.Code, p.Name, p.Priority })
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyPreferences()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var prefs = await db.TblUserPreferences
            .Where(up => up.UserId == userId)
            .Include(up => up.Preference)
            .Select(up => new { up.PreferenceId, up.Preference.Type, up.Preference.Code, up.Preference.Name, up.Preference.Priority })
            .ToListAsync();

        return Ok(new
        {
            medicalDisclaimer = "Dietary & allergy recommendations are advisory only. Always verify ingredients if you have severe allergies.",
            preferences = prefs
        });
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyPreferences([FromBody] UpdateUserPreferencesRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var existing = await db.TblUserPreferences.Where(up => up.UserId == userId).ToListAsync();
        db.TblUserPreferences.RemoveRange(existing);

        foreach (var prefId in req.PreferenceIds.Distinct())
        {
            db.TblUserPreferences.Add(new TblUserPreference
            {
                UserId = userId,
                PreferenceId = prefId,
                CreatedAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Dietary profile updated." });
    }
}
