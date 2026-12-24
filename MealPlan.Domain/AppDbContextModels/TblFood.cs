using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblFood
{
    public int FoodId { get; set; }

    public string Name { get; set; } = null!;

    public string Category { get; set; } = null!;

    public string? ImageUrl { get; set; }

    public string? Ingredients { get; set; }

    public string MeatType { get; set; } = null!;

    public bool IsVegetarian { get; set; }

    public bool IsHalal { get; set; }

    public string SpiceLevel { get; set; } = null!;

    public string OilLevel { get; set; } = null!;

    public string SugarLevel { get; set; } = null!;

    public string SaltLevel { get; set; } = null!;

    public decimal ExternalPrice { get; set; }

    public bool IsSubstituteDefault { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TblDailyMenuItem> TblDailyMenuItems { get; set; } = new List<TblDailyMenuItem>();

    public virtual ICollection<TblFoodAllergen> TblFoodAllergens { get; set; } = new List<TblFoodAllergen>();

    public virtual ICollection<TblMealFeedback> TblMealFeedbacks { get; set; } = new List<TblMealFeedback>();

    public virtual ICollection<TblOrder> TblOrders { get; set; } = new List<TblOrder>();
}
