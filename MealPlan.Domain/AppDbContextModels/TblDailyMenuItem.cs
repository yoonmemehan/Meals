using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblDailyMenuItem
{
    public int MenuItemId { get; set; }

    public int MenuId { get; set; }

    public int FoodId { get; set; }

    public string DishRole { get; set; } = null!;

    public virtual TblFood Food { get; set; } = null!;

    public virtual TblDailyMenu Menu { get; set; } = null!;
}
