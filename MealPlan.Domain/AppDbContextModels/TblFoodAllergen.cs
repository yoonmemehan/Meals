using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblFoodAllergen
{
    public int FoodAllergenId { get; set; }

    public int FoodId { get; set; }

    public int PreferenceId { get; set; }

    public virtual TblFood Food { get; set; } = null!;

    public virtual TblPreference Preference { get; set; } = null!;
}
