using System.Security.Claims;
using System.Text;
using MealPlan.Domain.AppDbContextModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "KITCHEN,ADMIN")]
public sealed class KitchenController(AppDbContext db) : ControllerBase
{
    public sealed record CheckinRequest(string? QrToken, string? OrderCode, string? PaymentMethod);

    [HttpGet("cooking-summary")]
    public async Task<IActionResult> GetCookingSummary([FromQuery] DateOnly date, [FromQuery] string? mealType = null)
    {
        var ordersQuery = db.TblOrders
            .Include(o => o.Menu)
            .Include(o => o.Food)
            .Include(o => o.User)
            .Where(o => o.Menu.MenuDate == date && o.OrderStatus != "CANCELLED" && o.SelectionType != "SKIP");

        if (!string.IsNullOrWhiteSpace(mealType))
            ordersQuery = ordersQuery.Where(o => o.Menu.MealType == mealType);

        var rows = await ordersQuery
            .GroupBy(o => new { o.Menu.MealType, o.FoodId, FoodName = o.Food!.Name, o.SelectionType })
            .Select(g => new
            {
                g.Key.MealType,
                g.Key.FoodId,
                g.Key.FoodName,
                DishRole = g.Key.SelectionType,
                EmployeeQty = g.Where(x => x.User.Role == "EMPLOYEE").Sum(x => x.Quantity),
                ExternalQty = g.Where(x => x.User.Role == "CUSTOMER").Sum(x => x.Quantity),
                TotalQty = g.Sum(x => x.Quantity),
                SubstituteNote = g.Key.SelectionType == "SUBSTITUTE" ? "Prepare as substitute dish" : ""
            })
            .OrderBy(r => r.MealType).ThenBy(r => r.DishRole).ThenBy(r => r.FoodName)
            .ToListAsync();

        return Ok(rows);
    }

    [HttpGet("cooking-summary/export")]
    public async Task<IActionResult> ExportCookingSummaryCsv([FromQuery] DateOnly date, [FromQuery] string? mealType = null)
    {
        var ordersQuery = db.TblOrders
            .Include(o => o.Menu)
            .Include(o => o.Food)
            .Include(o => o.User)
            .Where(o => o.Menu.MenuDate == date && o.OrderStatus != "CANCELLED" && o.SelectionType != "SKIP");

        if (!string.IsNullOrWhiteSpace(mealType))
            ordersQuery = ordersQuery.Where(o => o.Menu.MealType == mealType);

        var rows = await ordersQuery
            .GroupBy(o => new { o.Menu.MealType, FoodName = o.Food!.Name, o.SelectionType })
            .Select(g => new
            {
                g.Key.MealType,
                g.Key.FoodName,
                DishRole = g.Key.SelectionType,
                EmployeeQty = g.Where(x => x.User.Role == "EMPLOYEE").Sum(x => x.Quantity),
                ExternalQty = g.Where(x => x.User.Role == "CUSTOMER").Sum(x => x.Quantity),
                TotalQty = g.Sum(x => x.Quantity)
            })
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Date,MealType,FoodName,DishRole,EmployeeQty,ExternalQty,TotalQty,SubstituteNote");
        foreach (var r in rows)
        {
            var note = r.DishRole == "SUBSTITUTE" ? "Substitute Dish" : "";
            sb.AppendLine($"{date:yyyy-MM-dd},{r.MealType},\"{r.FoodName}\",{r.DishRole},{r.EmployeeQty},{r.ExternalQty},{r.TotalQty},{note}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"CookingSummary_{date:yyyyMMdd}.csv");
    }

    [HttpPost("checkin")]
    public async Task<IActionResult> VerifyAndCheckin([FromBody] CheckinRequest req)
    {
        var scannerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.TblOrders
            .Include(o => o.User)
            .Include(o => o.Food)
            .FirstOrDefaultAsync(o =>
                (!string.IsNullOrWhiteSpace(req.QrToken) && o.QrToken == req.QrToken) ||
                (!string.IsNullOrWhiteSpace(req.OrderCode) && o.OrderCode == req.OrderCode));

        if (order is null)
        {
            await LogScan(null, scannerId, "INVALID");
            return NotFound(new { scanResult = "INVALID", message = "Invalid QR token or order code." });
        }

        if (order.OrderStatus == "CANCELLED")
        {
            await LogScan(order.OrderId, scannerId, "CANCELLED_BLOCKED");
            return BadRequest(new { scanResult = "CANCELLED_BLOCKED", message = "Order was cancelled." });
        }

        if (order.OrderStatus == "PICKED_UP")
        {
            await LogScan(order.OrderId, scannerId, "DUPLICATE");
            return Conflict(new { scanResult = "DUPLICATE", message = "Order already picked up." });
        }

        if (order.PaymentStatus == "UNPAID")
        {
            if (string.IsNullOrWhiteSpace(req.PaymentMethod) || (req.PaymentMethod != "CASH" && req.PaymentMethod != "KPAY"))
            {
                await LogScan(order.OrderId, scannerId, "UNPAID_BLOCKED");
                return BadRequest(new
                {
                    scanResult = "UNPAID_BLOCKED",
                    message = "Unpaid external order. Confirm CASH or KPAY payment before pickup.",
                    order.OrderCode,
                    order.TotalPrice
                });
            }

            order.PaymentStatus = "PAID";
            order.PaymentMethod = req.PaymentMethod;
        }

        order.OrderStatus = "PICKED_UP";
        order.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        await LogScan(order.OrderId, scannerId, "SUCCESS");

        return Ok(new
        {
            scanResult = "SUCCESS",
            order.OrderCode,
            FoodName = order.Food?.Name,
            order.Quantity,
            order.PaymentStatus,
            order.PaymentMethod,
            CustomerRole = order.User.Role,
            ScannedAt = DateTime.Now
        });
    }

    private async Task LogScan(int? orderId, int scannerId, string result)
    {
        db.TblQrCheckinLogs.Add(new TblQrCheckinLog
        {
            OrderId = orderId,
            ScannedBy = scannerId,
            ScanResult = result,
            ScannedAt = DateTime.Now
        });
        await db.SaveChangesAsync();
    }
}
