using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblUser
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string? Phone { get; set; }

    public string Role { get; set; } = null!;

    public string? EmployeeId { get; set; }

    public string? Department { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TblDailyMenu> TblDailyMenus { get; set; } = new List<TblDailyMenu>();

    public virtual ICollection<TblMealFeedback> TblMealFeedbacks { get; set; } = new List<TblMealFeedback>();

    public virtual ICollection<TblOrder> TblOrders { get; set; } = new List<TblOrder>();

    public virtual ICollection<TblQrCheckinLog> TblQrCheckinLogs { get; set; } = new List<TblQrCheckinLog>();

    public virtual ICollection<TblUserPreference> TblUserPreferences { get; set; } = new List<TblUserPreference>();
}
