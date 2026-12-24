using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/admin/analytics")]
[Authorize(Roles = "ADMIN")]
public sealed class AdminAnalyticsController(AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var todayOrders = await db.TblOrders.CountAsync(o => o.Menu.MenuDate == today && o.OrderStatus != "CANCELLED");
        var monthlyOrders = await db.TblOrders.CountAsync(o => o.Menu.MenuDate >= monthStart && o.OrderStatus != "CANCELLED");
        var skippedCount = await db.TblOrders.CountAsync(o => o.Menu.MenuDate >= monthStart && o.OrderStatus == "SKIPPED");

        var paidOrders = await db.TblOrders
            .Where(o => o.PaymentStatus == "PAID" && o.Menu.MenuDate >= monthStart)
            .Select(o => new { o.PaymentMethod, o.TotalPrice })
            .ToListAsync();

        var cashRevenue = paidOrders.Where(p => p.PaymentMethod == "CASH").Sum(p => p.TotalPrice);
        var kpayRevenue = paidOrders.Where(p => p.PaymentMethod == "KPAY").Sum(p => p.TotalPrice);

        var avgRating = await db.TblMealFeedbacks.AnyAsync()
            ? await db.TblMealFeedbacks.AverageAsync(f => (double)f.Rating)
            : 0.0;

        var dailyTrend = await db.TblOrders
            .Where(o => o.Menu.MenuDate >= today.AddDays(-13) && o.OrderStatus != "CANCELLED")
            .GroupBy(o => o.Menu.MenuDate)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var topRatedFoods = await db.TblMealFeedbacks
            .Include(f => f.Food)
            .GroupBy(f => new { f.FoodId, f.Food.Name })
            .Select(g => new { g.Key.FoodId, g.Key.Name, AvgRating = g.Average(x => (double)x.Rating), Count = g.Count() })
            .OrderByDescending(x => x.AvgRating)
            .Take(5)
            .ToListAsync();

        var recentFeedbacks = await db.TblMealFeedbacks
            .Include(f => f.Food)
            .OrderByDescending(f => f.CreatedAt)
            .Take(20)
            .Select(f => new { f.FeedbackId, FoodName = f.Food.Name, f.Rating, f.Comment, f.CreatedAt })
            .ToListAsync();

        return Ok(new
        {
            todayOrders,
            monthlyOrders,
            externalSalesRevenue = cashRevenue + kpayRevenue,
            cashRevenue,
            kpayRevenue,
            skippedCount,
            averageFoodRating = Math.Round(avgRating, 2),
            dailyTrend,
            topRatedFoods,
            recentFeedbacks
        });
    }
}
