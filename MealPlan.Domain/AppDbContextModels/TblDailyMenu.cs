using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblDailyMenu
{
    public int MenuId { get; set; }

    public DateOnly MenuDate { get; set; }

    public string MealType { get; set; } = null!;

    public DateTime CutoffTime { get; set; }

    public bool IsPublished { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual TblUser CreatedByNavigation { get; set; } = null!;

    public virtual ICollection<TblDailyMenuItem> TblDailyMenuItems { get; set; } = new List<TblDailyMenuItem>();

    public virtual ICollection<TblOrder> TblOrders { get; set; } = new List<TblOrder>();
}
