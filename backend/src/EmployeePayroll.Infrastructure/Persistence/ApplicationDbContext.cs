using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext, IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Allowance> Allowances => Set<Allowance>();
    public DbSet<OtherDeduction> OtherDeductions => Set<OtherDeduction>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<PayrollAdjustment> PayrollAdjustments => Set<PayrollAdjustment>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayslipSnapshot> PayslipSnapshots => Set<PayslipSnapshot>();
    public DbSet<PayrollConfiguration> PayrollConfigurations => Set<PayrollConfiguration>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<PublicHoliday> PublicHolidays => Set<PublicHoliday>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<DepartmentEntity> Departments => Set<DepartmentEntity>();
    public DbSet<JobTitleEntity> JobTitles => Set<JobTitleEntity>();
    public DbSet<EmployeeLoan> EmployeeLoans => Set<EmployeeLoan>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
    public DbSet<CompanyAsset> CompanyAssets => Set<CompanyAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var empEntry in ChangeTracker.Entries<Employee>())
        {
            if (empEntry.State is EntityState.Added or EntityState.Modified)
            {
                empEntry.Entity.NormalizedSearchKey = SearchNormalizer.BuildEmployeeSearchKey(
                    empEntry.Entity.FullName,
                    empEntry.Entity.Email,
                    empEntry.Entity.JobTitle,
                    empEntry.Entity.Department);
            }
        }

        foreach (var entry in ChangeTracker.Entries<IConcurrencyAware>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.ConcurrencyStamp == Guid.Empty)
                {
                    entry.Entity.ConcurrencyStamp = Guid.NewGuid();
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.OriginalValues[nameof(IConcurrencyAware.ConcurrencyStamp)] = entry.Entity.ConcurrencyStamp;
                entry.Entity.ConcurrencyStamp = Guid.NewGuid();
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
