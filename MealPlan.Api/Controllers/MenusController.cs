using System.Security.Claims;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MenusController(AppDbContext db) : ControllerBase
{
    public sealed record MenuItemInput(int FoodId, string DishRole);
    public sealed record CreateMenuRequest(DateOnly MenuDate, string MealType, DateTime CutoffTime, bool IsPublished, List<MenuItemInput> Items);

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetMenus([FromQuery] DateOnly? fromDate = null, [FromQuery] bool publishedOnly = false)
    {
        var isAdminOrKitchen = User.IsInRole("ADMIN") || User.IsInRole("KITCHEN");
        var query = db.TblDailyMenus
            .Include(m => m.TblDailyMenuItems).ThenInclude(i => i.Food)
            .AsQueryable();

        if (!isAdminOrKitchen || publishedOnly)
            query = query.Where(m => m.IsPublished);

        if (fromDate.HasValue)
            query = query.Where(m => m.MenuDate >= fromDate.Value);

        var menus = await query
            .OrderBy(m => m.MenuDate).ThenBy(m => m.MealType)
            .Select(m => new
            {
                m.MenuId,
                m.MenuDate,
                m.MealType,
                m.CutoffTime,
                m.IsPublished,
                IsOrderingOpen = m.IsPublished && DateTime.Now <= m.CutoffTime,
                Items = m.TblDailyMenuItems.Select(i => new
                {
                    i.MenuItemId,
                    i.FoodId,
                    i.DishRole,
                    i.Food.Name,
                    i.Food.ImageUrl,
                    i.Food.Ingredients,
                    i.Food.ExternalPrice,
                    i.Food.MeatType,
                    i.Food.IsVegetarian,
                    i.Food.IsHalal,
                    i.Food.SpiceLevel,
                    i.Food.OilLevel,
                    i.Food.SugarLevel,
                    i.Food.SaltLevel
                })
            })
            .ToListAsync();

        return Ok(menus);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> CreateOrUpdateMenu([FromBody] CreateMenuRequest req)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var existing = await db.TblDailyMenus
            .Include(m => m.TblDailyMenuItems)
            .FirstOrDefaultAsync(m => m.MenuDate == req.MenuDate && m.MealType == req.MealType);

        if (existing is null)
        {
            existing = new TblDailyMenu
            {
                MenuDate = req.MenuDate,
                MealType = req.MealType,
                CutoffTime = req.CutoffTime,
                IsPublished = req.IsPublished,
                CreatedBy = adminId,
                CreatedAt = DateTime.Now
            };
            db.TblDailyMenus.Add(existing);
            await db.SaveChangesAsync();
        }
        else
        {
            existing.CutoffTime = req.CutoffTime;
            existing.IsPublished = req.IsPublished;
            db.TblDailyMenuItems.RemoveRange(existing.TblDailyMenuItems);
        }

        foreach (var item in req.Items)
        {
            db.TblDailyMenuItems.Add(new TblDailyMenuItem
            {
                MenuId = existing.MenuId,
                FoodId = item.FoodId,
                DishRole = item.DishRole
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { existing.MenuId, existing.MenuDate, existing.MealType, existing.IsPublished });
    }

    [HttpPatch("{menuId:int}/publish")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Publish(int menuId, [FromQuery] bool isPublished = true)
    {
        var menu = await db.TblDailyMenus.FindAsync(menuId);
        if (menu is null) return NotFound();

        menu.IsPublished = isPublished;
        await db.SaveChangesAsync();
        return Ok(new { menu.MenuId, menu.IsPublished });
    }
}
