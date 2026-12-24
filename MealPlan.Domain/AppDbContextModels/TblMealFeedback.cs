using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblMealFeedback
{
    public int FeedbackId { get; set; }

    public int OrderId { get; set; }

    public int UserId { get; set; }

    public int FoodId { get; set; }

    public byte Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual TblFood Food { get; set; } = null!;

    public virtual TblOrder Order { get; set; } = null!;

    public virtual TblUser User { get; set; } = null!;
}
