using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblUserPreference
{
    public int UserPreferenceId { get; set; }

    public int UserId { get; set; }

    public int PreferenceId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual TblPreference Preference { get; set; } = null!;

    public virtual TblUser User { get; set; } = null!;
}
