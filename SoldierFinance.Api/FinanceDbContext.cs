using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SoldierFinance.Shared;

namespace SoldierFinance.Api;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<SoldierRecord> Soldiers => Set<SoldierRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var soldier = modelBuilder.Entity<SoldierRecord>();
        soldier.ToTable("Soldiers", "dbo");
        soldier.HasKey(x => x.Id);
        soldier.Property(x => x.Id).UseIdentityColumn();
        soldier.HasIndex(x => x.ServiceNumber).IsUnique();
        soldier.Property(x => x.MonthlyPay).HasPrecision(12, 2);
        soldier.Property(x => x.MonthlyDeductions).HasPrecision(12, 2);
        soldier.Property(x => x.PayrollProfile).HasColumnName("PayrollProfile")
            .HasConversion(value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                value => JsonSerializer.Deserialize<PayrollProfile>(value, JsonSerializerOptions.Default));
        soldier.Ignore(x => x.Payroll);
        soldier.Ignore(x => x.PayGrade);
        soldier.Ignore(x => x.NetMonthlyPay);
    }
}
