using System;
using System.Collections.Generic;

namespace MealPlan.Domain.AppDbContextModels;

public partial class TblQrCheckinLog
{
    public int CheckinId { get; set; }

    public int? OrderId { get; set; }

    public int ScannedBy { get; set; }

    public string ScanResult { get; set; } = null!;

    public DateTime ScannedAt { get; set; }

    public virtual TblOrder? Order { get; set; }

    public virtual TblUser ScannedByNavigation { get; set; } = null!;
}
