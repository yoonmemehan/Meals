using System.Security.Claims;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "EMPLOYEE,CUSTOMER")]
public sealed class RecommendationController(AppDbContext db) : ControllerBase
{
    [HttpGet("menu/{menuId:int}")]
    public async Task<IActionResult> GetMenuRecommendations(int menuId)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var menu = await db.TblDailyMenus
            .Include(m => m.TblDailyMenuItems)
                .ThenInclude(i => i.Food)
                .ThenInclude(f => f.TblFoodAllergens)
                .ThenInclude(fa => fa.Preference)
            .FirstOrDefaultAsync(m => m.MenuId == menuId && m.IsPublished);

        if (menu is null) return NotFound(new { message = "Published menu not found." });

        var userPrefs = await db.TblUserPreferences
            .Where(up => up.UserId == userId)
            .Include(up => up.Preference)
            .Select(up => up.Preference)
            .ToListAsync();

        var userCodes = userPrefs.Select(p => p.Code).ToHashSet();

        var evaluated = menu.TblDailyMenuItems.Select(item =>
        {
            var f = item.Food;
            var reasons = new List<string>();
            var hasAllergy = false;
            var hasCaution = false;

            foreach (var allergen in f.TblFoodAllergens)
            {
                if (userCodes.Contains(allergen.Preference.Code))
                {
                    hasAllergy = true;
                    reasons.Add($"Allergy warning: contains {allergen.Preference.Name}");
                }
            }

            if (userCodes.Contains("NO_BEEF") && f.MeatType == "BEEF") { hasCaution = true; reasons.Add("Contains Beef"); }
            if (userCodes.Contains("NO_PORK") && f.MeatType == "PORK") { hasCaution = true; reasons.Add("Contains Pork"); }
            if (userCodes.Contains("VEGETARIAN") && !f.IsVegetarian) { hasCaution = true; reasons.Add("Not Vegetarian"); }
            if (userCodes.Contains("HALAL") && !f.IsHalal) { hasCaution = true; reasons.Add("Not Halal"); }

            if (userCodes.Contains("LOW_SUGAR") && f.SugarLevel == "HIGH") { hasCaution = true; reasons.Add("High Sugar"); }
            if (userCodes.Contains("LOW_SALT") && f.SaltLevel == "HIGH") { hasCaution = true; reasons.Add("High Salt"); }
            if (userCodes.Contains("LOW_OIL") && f.OilLevel == "HIGH") { hasCaution = true; reasons.Add("High Oil"); }
            if (userCodes.Contains("LOW_SPICE") && f.SpiceLevel == "HIGH") { hasCaution = true; reasons.Add("High Spice"); }

            var badge = hasAllergy ? "RED" : hasCaution ? "YELLOW" : "GREEN";

            return new
            {
                item.MenuItemId,
                item.DishRole,
                f.FoodId,
                f.Name,
                f.ImageUrl,
                f.Ingredients,
                f.ExternalPrice,
                Badge = badge,
                Reasons = reasons
            };
        }).ToList();

        var greenSubstitutes = evaluated
            .Where(x => x.DishRole == "SUBSTITUTE" && x.Badge == "GREEN")
            .Select(x => new { x.FoodId, x.Name, x.ExternalPrice })
            .ToList();

        return Ok(new
        {
            menu.MenuId,
            menu.MenuDate,
            menu.MealType,
            menu.CutoffTime,
            IsOrderingOpen = DateTime.Now <= menu.CutoffTime,
            Items = evaluated,
            RecommendedSubstitutes = greenSubstitutes
        });
    }
}
