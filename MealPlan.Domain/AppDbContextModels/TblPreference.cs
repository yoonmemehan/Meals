using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblPreference
{
    public int PreferenceId { get; set; }

    public string Type { get; set; } = null!;

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public byte Priority { get; set; }

    public virtual ICollection<TblFoodAllergen> TblFoodAllergens { get; set; } = new List<TblFoodAllergen>();

    public virtual ICollection<TblUserPreference> TblUserPreferences { get; set; } = new List<TblUserPreference>();
}
