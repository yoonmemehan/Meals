using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblOrder
{
    public int OrderId { get; set; }

    public string OrderCode { get; set; } = null!;

    public string QrToken { get; set; } = null!;

    public int UserId { get; set; }

    public int MenuId { get; set; }

    public int? FoodId { get; set; }

    public string SelectionType { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }

    public string OrderStatus { get; set; } = null!;

    public string PaymentStatus { get; set; } = null!;

    public string PaymentMethod { get; set; } = null!;

    public bool OverrideWarning { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual TblFood? Food { get; set; }

    public virtual TblDailyMenu Menu { get; set; } = null!;

    public virtual TblMealFeedback? TblMealFeedback { get; set; }

    public virtual ICollection<TblQrCheckinLog> TblQrCheckinLogs { get; set; } = new List<TblQrCheckinLog>();

    public virtual TblUser User { get; set; } = null!;
}
