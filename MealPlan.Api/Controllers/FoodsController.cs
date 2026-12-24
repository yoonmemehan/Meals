using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class FoodsController(AppDbContext db) : ControllerBase
{
    public sealed record FoodRequest(
        string Name,
        string Category,
        string? ImageUrl,
        string? Ingredients,
        string MeatType,
        bool IsVegetarian,
        bool IsHalal,
        string SpiceLevel,
        string OilLevel,
        string SugarLevel,
        string SaltLevel,
        decimal ExternalPrice,
        bool IsSubstituteDefault,
        bool IsActive,
        List<int>? AllergenPreferenceIds);

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false)
    {
        var query = db.TblFoods
            .Include(f => f.TblFoodAllergens).ThenInclude(fa => fa.Preference)
            .AsQueryable();

        if (activeOnly) query = query.Where(f => f.IsActive);

        var foods = await query
            .OrderBy(f => f.Category).ThenBy(f => f.Name)
            .Select(f => new
            {
                f.FoodId,
                f.Name,
                f.Category,
                f.ImageUrl,
                f.Ingredients,
                f.MeatType,
                f.IsVegetarian,
                f.IsHalal,
                f.SpiceLevel,
                f.OilLevel,
                f.SugarLevel,
                f.SaltLevel,
                f.ExternalPrice,
                f.IsSubstituteDefault,
                f.IsActive,
                Allergens = f.TblFoodAllergens.Select(a => new { a.PreferenceId, a.Preference.Code, a.Preference.Name })
            })
            .ToListAsync();

        return Ok(foods);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create([FromBody] FoodRequest req)
    {
        var food = new TblFood
        {
            Name = req.Name,
            Category = req.Category,
            ImageUrl = req.ImageUrl,
            Ingredients = req.Ingredients,
            MeatType = req.MeatType,
            IsVegetarian = req.IsVegetarian,
            IsHalal = req.IsHalal,
            SpiceLevel = req.SpiceLevel,
            OilLevel = req.OilLevel,
            SugarLevel = req.SugarLevel,
            SaltLevel = req.SaltLevel,
            ExternalPrice = req.ExternalPrice,
            IsSubstituteDefault = req.IsSubstituteDefault,
            IsActive = req.IsActive,
            CreatedAt = DateTime.Now
        };

        db.TblFoods.Add(food);
        await db.SaveChangesAsync();

        if (req.AllergenPreferenceIds is { Count: > 0 })
        {
            foreach (var prefId in req.AllergenPreferenceIds.Distinct())
                db.TblFoodAllergens.Add(new TblFoodAllergen { FoodId = food.FoodId, PreferenceId = prefId });
            await db.SaveChangesAsync();
        }

        return Ok(new { food.FoodId, food.Name });
    }

    [HttpPut("{foodId:int}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(int foodId, [FromBody] FoodRequest req)
    {
        var food = await db.TblFoods.Include(f => f.TblFoodAllergens).FirstOrDefaultAsync(f => f.FoodId == foodId);
        if (food is null) return NotFound();

        food.Name = req.Name;
        food.Category = req.Category;
        food.ImageUrl = req.ImageUrl;
        food.Ingredients = req.Ingredients;
        food.MeatType = req.MeatType;
        food.IsVegetarian = req.IsVegetarian;
        food.IsHalal = req.IsHalal;
        food.SpiceLevel = req.SpiceLevel;
        food.OilLevel = req.OilLevel;
        food.SugarLevel = req.SugarLevel;
        food.SaltLevel = req.SaltLevel;
        food.ExternalPrice = req.ExternalPrice;
        food.IsSubstituteDefault = req.IsSubstituteDefault;
        food.IsActive = req.IsActive;

        db.TblFoodAllergens.RemoveRange(food.TblFoodAllergens);
        if (req.AllergenPreferenceIds is { Count: > 0 })
        {
            foreach (var prefId in req.AllergenPreferenceIds.Distinct())
                db.TblFoodAllergens.Add(new TblFoodAllergen { FoodId = food.FoodId, PreferenceId = prefId });
        }

        await db.SaveChangesAsync();
        return Ok(new { food.FoodId, food.Name });
    }

    [HttpPatch("{foodId:int}/status")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> SetStatus(int foodId, [FromQuery] bool isActive)
    {
        var food = await db.TblFoods.FindAsync(foodId);
        if (food is null) return NotFound();

        food.IsActive = isActive;
        await db.SaveChangesAsync();
        return Ok(new { food.FoodId, food.IsActive });
    }

    [HttpDelete("{foodId:int}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(int foodId)
    {
        var food = await db.TblFoods.Include(f => f.TblFoodAllergens).FirstOrDefaultAsync(f => f.FoodId == foodId);
        if (food is null) return NotFound();

        var hasOrders = await db.TblOrders.AnyAsync(o => o.FoodId == foodId);
        if (hasOrders)
        {
            food.IsActive = false;
            await db.SaveChangesAsync();
            return Ok(new { message = "Food has existing orders; deactivated instead." });
        }

        db.TblFoodAllergens.RemoveRange(food.TblFoodAllergens);
        db.TblFoods.Remove(food);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
