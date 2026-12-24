using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace MealPlan.Domain.AppDbContextModels;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<TblDailyMenu> TblDailyMenus { get; set; }

    public virtual DbSet<TblDailyMenuItem> TblDailyMenuItems { get; set; }

    public virtual DbSet<TblFood> TblFoods { get; set; }

    public virtual DbSet<TblFoodAllergen> TblFoodAllergens { get; set; }

    public virtual DbSet<TblMealFeedback> TblMealFeedbacks { get; set; }

    public virtual DbSet<TblOrder> TblOrders { get; set; }

    public virtual DbSet<TblPreference> TblPreferences { get; set; }

    public virtual DbSet<TblQrCheckinLog> TblQrCheckinLogs { get; set; }

    public virtual DbSet<TblUser> TblUsers { get; set; }

    public virtual DbSet<TblUserPreference> TblUserPreferences { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TblDailyMenu>(entity =>
        {
            entity.HasKey(e => e.MenuId).HasName("PK__TblDaily__C99ED230DA33FB0C");

            entity.HasIndex(e => new { e.MenuDate, e.MealType }, "UQ_TblDailyMenus").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.MealType).HasMaxLength(20);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.TblDailyMenus)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblDailyMenus_Users");
        });

        modelBuilder.Entity<TblDailyMenuItem>(entity =>
        {
            entity.HasKey(e => e.MenuItemId).HasName("PK__TblDaily__8943F722F34154DA");

            entity.HasIndex(e => new { e.MenuId, e.FoodId }, "UQ_TblDailyMenuItems").IsUnique();

            entity.Property(e => e.DishRole).HasMaxLength(20);

            entity.HasOne(d => d.Food).WithMany(p => p.TblDailyMenuItems)
                .HasForeignKey(d => d.FoodId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblDailyMenuItems_Foods");

            entity.HasOne(d => d.Menu).WithMany(p => p.TblDailyMenuItems)
                .HasForeignKey(d => d.MenuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblDailyMenuItems_Menus");
        });

        modelBuilder.Entity<TblFood>(entity =>
        {
            entity.HasKey(e => e.FoodId).HasName("PK__TblFoods__856DB3EB4D1B1EE6");

            entity.Property(e => e.Category).HasMaxLength(20);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.ExternalPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.ImageUrl).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsHalal).HasDefaultValue(true);
            entity.Property(e => e.MeatType)
                .HasMaxLength(20)
                .HasDefaultValue("NONE");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.OilLevel)
                .HasMaxLength(10)
                .HasDefaultValue("MEDIUM");
            entity.Property(e => e.SaltLevel)
                .HasMaxLength(10)
                .HasDefaultValue("MEDIUM");
            entity.Property(e => e.SpiceLevel)
                .HasMaxLength(10)
                .HasDefaultValue("LOW");
            entity.Property(e => e.SugarLevel)
                .HasMaxLength(10)
                .HasDefaultValue("LOW");
        });

        modelBuilder.Entity<TblFoodAllergen>(entity =>
        {
            entity.HasKey(e => e.FoodAllergenId).HasName("PK__TblFoodA__236A770152C463C3");

            entity.HasIndex(e => new { e.FoodId, e.PreferenceId }, "UQ_TblFoodAllergens").IsUnique();

            entity.HasOne(d => d.Food).WithMany(p => p.TblFoodAllergens)
                .HasForeignKey(d => d.FoodId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblFoodAllergens_Foods");

            entity.HasOne(d => d.Preference).WithMany(p => p.TblFoodAllergens)
                .HasForeignKey(d => d.PreferenceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblFoodAllergens_Preferences");
        });

        modelBuilder.Entity<TblMealFeedback>(entity =>
        {
            entity.HasKey(e => e.FeedbackId).HasName("PK__TblMealF__6A4BEDD61DEEAC8A");

            entity.HasIndex(e => e.OrderId, "UQ__TblMealF__C3905BCEB8C56AC3").IsUnique();

            entity.Property(e => e.Comment).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Food).WithMany(p => p.TblMealFeedbacks)
                .HasForeignKey(d => d.FoodId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblMealFeedbacks_Foods");

            entity.HasOne(d => d.Order).WithOne(p => p.TblMealFeedback)
                .HasForeignKey<TblMealFeedback>(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblMealFeedbacks_Orders");

            entity.HasOne(d => d.User).WithMany(p => p.TblMealFeedbacks)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblMealFeedbacks_Users");
        });

        modelBuilder.Entity<TblOrder>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__TblOrder__C3905BCF7781C62C");

            entity.HasIndex(e => e.QrToken, "UQ__TblOrder__517D24C56595EAFC").IsUnique();

            entity.HasIndex(e => e.OrderCode, "UQ__TblOrder__999B5229CA180E4F").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.OrderCode).HasMaxLength(20);
            entity.Property(e => e.OrderStatus)
                .HasMaxLength(20)
                .HasDefaultValue("CONFIRMED");
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(20)
                .HasDefaultValue("NONE");
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(20)
                .HasDefaultValue("COMPANY_COVERED");
            entity.Property(e => e.QrToken)
                .HasMaxLength(100)
                .HasDefaultValueSql("(CONVERT([nvarchar](100),newid()))");
            entity.Property(e => e.Quantity).HasDefaultValue(1);
            entity.Property(e => e.SelectionType).HasMaxLength(20);
            entity.Property(e => e.TotalPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Food).WithMany(p => p.TblOrders)
                .HasForeignKey(d => d.FoodId)
                .HasConstraintName("FK_TblOrders_Foods");

            entity.HasOne(d => d.Menu).WithMany(p => p.TblOrders)
                .HasForeignKey(d => d.MenuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblOrders_Menus");

            entity.HasOne(d => d.User).WithMany(p => p.TblOrders)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblOrders_Users");
        });

        modelBuilder.Entity<TblPreference>(entity =>
        {
            entity.HasKey(e => e.PreferenceId).HasName("PK__TblPrefe__E228496F53418D0D");

            entity.HasIndex(e => e.Code, "UQ__TblPrefe__A25C5AA7F864E308").IsUnique();

            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Priority).HasDefaultValue((byte)2);
            entity.Property(e => e.Type).HasMaxLength(20);
        });

        modelBuilder.Entity<TblQrCheckinLog>(entity =>
        {
            entity.HasKey(e => e.CheckinId).HasName("PK__TblQrChe__F3C85D71499AA550");

            entity.Property(e => e.ScanResult).HasMaxLength(30);
            entity.Property(e => e.ScannedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Order).WithMany(p => p.TblQrCheckinLogs)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_TblQrCheckinLogs_Orders");

            entity.HasOne(d => d.ScannedByNavigation).WithMany(p => p.TblQrCheckinLogs)
                .HasForeignKey(d => d.ScannedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblQrCheckinLogs_Users");
        });

        modelBuilder.Entity<TblUser>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__TblUsers__1788CC4C63D71109");

            entity.HasIndex(e => e.Email, "UQ__TblUsers__A9D105341D34A517").IsUnique();

            entity.HasIndex(e => e.EmployeeId, "UX_TblUsers_EmployeeId")
                .IsUnique()
                .HasFilter("([EmployeeId] IS NOT NULL)");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.EmployeeId).HasMaxLength(50);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<TblUserPreference>(entity =>
        {
            entity.HasKey(e => e.UserPreferenceId).HasName("PK__TblUserP__25771DD8FBE733E1");

            entity.HasIndex(e => new { e.UserId, e.PreferenceId }, "UQ_TblUserPreferences").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Preference).WithMany(p => p.TblUserPreferences)
                .HasForeignKey(d => d.PreferenceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblUserPreferences_Preferences");

            entity.HasOne(d => d.User).WithMany(p => p.TblUserPreferences)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TblUserPreferences_Users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
