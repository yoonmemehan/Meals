using System.Security.Claims;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "EMPLOYEE,CUSTOMER")]
public sealed class OrdersController(AppDbContext db) : ControllerBase
{
    public sealed record PlaceOrderRequest(int MenuId, int? FoodId, string SelectionType, int Quantity, bool OverrideWarning);
    public sealed record FeedbackRequest(byte Rating, string? Comment);

    [HttpPost]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role)!;

        var menu = await db.TblDailyMenus.FindAsync(req.MenuId);
        if (menu is null || !menu.IsPublished)
            return BadRequest(new { message = "Menu is not available." });

        if (DateTime.Now > menu.CutoffTime)
            return BadRequest(new { message = "Order cutoff time has passed." });

        if (role == "EMPLOYEE")
        {
            var hasActive = await db.TblOrders.AnyAsync(o =>
                o.UserId == userId && o.MenuId == req.MenuId && o.OrderStatus != "CANCELLED");
            if (hasActive)
                return Conflict(new { message = "Employees can only place one meal order per meal type." });
        }

        decimal unitPrice = 0;
        if (req.SelectionType != "SKIP")
        {
            if (!req.FoodId.HasValue)
                return BadRequest(new { message = "FoodId is required." });

            var food = await db.TblFoods.FindAsync(req.FoodId.Value);
            if (food is null || !food.IsActive)
                return BadRequest(new { message = "Selected food is not available." });

            if (role == "CUSTOMER") unitPrice = food.ExternalPrice;
        }

        var qty = req.SelectionType == "SKIP" ? 0 : (role == "EMPLOYEE" ? 1 : Math.Max(1, req.Quantity));
        var order = new TblOrder
        {
            OrderCode = $"ORD-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            QrToken = Guid.NewGuid().ToString("N"),
            UserId = userId,
            MenuId = req.MenuId,
            FoodId = req.SelectionType == "SKIP" ? null : req.FoodId,
            SelectionType = req.SelectionType,
            Quantity = qty,
            UnitPrice = unitPrice,
            TotalPrice = unitPrice * qty,
            OrderStatus = req.SelectionType == "SKIP" ? "SKIPPED" : "CONFIRMED",
            PaymentStatus = role == "EMPLOYEE" || req.SelectionType == "SKIP" ? "COMPANY_COVERED" : "UNPAID",
            PaymentMethod = "NONE",
            OverrideWarning = req.OverrideWarning,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        db.TblOrders.Add(order);
        await db.SaveChangesAsync();

        return Ok(new { order.OrderId, order.OrderCode, order.QrToken, order.OrderStatus, order.PaymentStatus, order.TotalPrice });
    }

    [HttpPut("{orderId:int}")]
    public async Task<IActionResult> UpdateOrder(int orderId, [FromBody] PlaceOrderRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role)!;

        var order = await db.TblOrders.Include(o => o.Menu).FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
        if (order is null) return NotFound();
        if (DateTime.Now > order.Menu.CutoffTime)
            return BadRequest(new { message = "Cannot edit order after cutoff time." });
        if (order.OrderStatus == "CANCELLED" || order.OrderStatus == "PICKED_UP")
            return BadRequest(new { message = "Order cannot be edited." });

        decimal unitPrice = 0;
        if (req.SelectionType != "SKIP" && req.FoodId.HasValue && role == "CUSTOMER")
        {
            var food = await db.TblFoods.FindAsync(req.FoodId.Value);
            if (food is not null) unitPrice = food.ExternalPrice;
        }

        var qty = req.SelectionType == "SKIP" ? 0 : (role == "EMPLOYEE" ? 1 : Math.Max(1, req.Quantity));
        order.FoodId = req.SelectionType == "SKIP" ? null : req.FoodId;
        order.SelectionType = req.SelectionType;
        order.Quantity = qty;
        order.UnitPrice = unitPrice;
        order.TotalPrice = unitPrice * qty;
        order.OrderStatus = req.SelectionType == "SKIP" ? "SKIPPED" : "CONFIRMED";
        order.OverrideWarning = req.OverrideWarning;
        order.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return Ok(new { order.OrderId, order.OrderCode, order.OrderStatus, order.TotalPrice });
    }

    [HttpDelete("{orderId:int}")]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.TblOrders.Include(o => o.Menu).FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
        if (order is null) return NotFound();

        if (DateTime.Now > order.Menu.CutoffTime)
            return BadRequest(new { message = "Cannot cancel order after cutoff time." });

        order.OrderStatus = "CANCELLED";
        order.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return Ok(new { order.OrderId, order.OrderStatus });
    }

    [HttpGet("my-history")]
    public async Task<IActionResult> GetMyHistory()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var orders = await db.TblOrders
            .Where(o => o.UserId == userId)
            .Include(o => o.Menu)
            .Include(o => o.Food)
            .Include(o => o.TblMealFeedback)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.OrderId,
                o.OrderCode,
                o.QrToken,
                o.Menu.MenuDate,
                o.Menu.MealType,
                o.Menu.CutoffTime,
                FoodName = o.Food != null ? o.Food.Name : null,
                o.SelectionType,
                o.Quantity,
                o.TotalPrice,
                o.OrderStatus,
                o.PaymentStatus,
                o.PaymentMethod,
                HasFeedback = o.TblMealFeedback != null
            })
            .ToListAsync();

        return Ok(orders);
    }

    [HttpPost("{orderId:int}/feedback")]
    public async Task<IActionResult> SubmitFeedback(int orderId, [FromBody] FeedbackRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.TblOrders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
        if (order is null) return NotFound();
        if (order.OrderStatus != "PICKED_UP" || !order.FoodId.HasValue)
            return BadRequest(new { message = "Feedback is only allowed for picked-up orders." });

        if (await db.TblMealFeedbacks.AnyAsync(f => f.OrderId == orderId))
            return Conflict(new { message = "Feedback already submitted for this order." });

        db.TblMealFeedbacks.Add(new TblMealFeedback
        {
            OrderId = orderId,
            UserId = userId,
            FoodId = order.FoodId.Value,
            Rating = req.Rating,
            Comment = req.Comment,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        return Ok(new { message = "Thank you for your feedback!" });
    }
}
