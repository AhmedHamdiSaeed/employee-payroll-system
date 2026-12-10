using EmployeePayroll.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeePayroll.Infrastructure.Persistence.Configurations;

public sealed class PayrollAdjustmentConfiguration : IEntityTypeConfiguration<PayrollAdjustment>
{
    public void Configure(EntityTypeBuilder<PayrollAdjustment> builder)
    {
        builder.ToTable("PayrollAdjustments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.PayPeriod)
            .IsRequired()
            .HasMaxLength(7);

        builder.Property(a => a.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(a => a.Description)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(a => new { a.EmployeeId, a.PayPeriod });

        builder.HasOne(a => a.Employee)
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(a => !a.Employee.IsDeleted);
    }
}

public sealed class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("PayrollRuns");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();

        builder.Property(r => r.PayPeriod)
            .IsRequired()
            .HasMaxLength(7);

        builder.HasIndex(r => r.PayPeriod)
            .IsUnique();

        builder.Property(r => r.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(r => r.TotalGross).HasColumnType("decimal(18,2)");
        builder.Property(r => r.TotalIncomeTax).HasColumnType("decimal(18,2)");
        builder.Property(r => r.TotalSocialInsurance).HasColumnType("decimal(18,2)");
        builder.Property(r => r.TotalOtherDeductions).HasColumnType("decimal(18,2)");
        builder.Property(r => r.TotalNet).HasColumnType("decimal(18,2)");

        builder.Property(r => r.CreatedByEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasMany(r => r.Snapshots)
            .WithOne(s => s.PayrollRun)
            .HasForeignKey(s => s.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PayslipSnapshotConfiguration : IEntityTypeConfiguration<PayslipSnapshot>
{
    public void Configure(EntityTypeBuilder<PayslipSnapshot> builder)
    {
        builder.ToTable("PayslipSnapshots");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.EmployeeName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.EmployeeEmail).IsRequired().HasMaxLength(256);
        builder.Property(s => s.Department).IsRequired().HasMaxLength(100);
        builder.Property(s => s.JobTitle).IsRequired().HasMaxLength(100);
        builder.Property(s => s.PayPeriod).IsRequired().HasMaxLength(7);
        builder.Property(s => s.Currency).IsRequired().HasMaxLength(10);

        builder.Property(s => s.BaseMonthlySalary).HasColumnType("decimal(18,2)");
        builder.Property(s => s.ProratedBaseSalary).HasColumnType("decimal(18,2)");
        builder.Property(s => s.TotalAllowances).HasColumnType("decimal(18,2)");
        builder.Property(s => s.TotalAdjustmentEarnings).HasColumnType("decimal(18,2)");
        builder.Property(s => s.GrossSalary).HasColumnType("decimal(18,2)");
        builder.Property(s => s.IncomeTax).HasColumnType("decimal(18,2)");
        builder.Property(s => s.SocialInsurance).HasColumnType("decimal(18,2)");
        builder.Property(s => s.TotalOtherDeductions).HasColumnType("decimal(18,2)");
        builder.Property(s => s.NetSalary).HasColumnType("decimal(18,2)");
        builder.Property(s => s.PayslipJson).IsRequired();

        builder.HasIndex(s => new { s.EmployeeId, s.PayPeriod });
    }
}

public sealed class PayrollConfigurationEntityConfig : IEntityTypeConfiguration<PayrollConfiguration>
{
    public void Configure(EntityTypeBuilder<PayrollConfiguration> builder)
    {
        builder.ToTable("PayrollConfigurations");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Currency).IsRequired().HasMaxLength(10);
        builder.Property(c => c.SocialInsuranceRate).HasColumnType("decimal(9,4)");
        builder.Property(c => c.SocialInsuranceCap).HasColumnType("decimal(18,2)");
        builder.Property(c => c.TaxBracketsJson).IsRequired();
        builder.Property(c => c.UpdatedByEmail).IsRequired().HasMaxLength(256);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.ActorEmail).IsRequired().HasMaxLength(256);
        builder.Property(l => l.Action).IsRequired().HasMaxLength(64);
        builder.Property(l => l.EntityType).IsRequired().HasMaxLength(64);
        builder.Property(l => l.EntityId).IsRequired().HasMaxLength(64);
        builder.Property(l => l.Summary).IsRequired().HasMaxLength(500);

        builder.HasIndex(l => l.OccurredAtUtc);
        builder.HasIndex(l => l.EntityType);
    }
}
