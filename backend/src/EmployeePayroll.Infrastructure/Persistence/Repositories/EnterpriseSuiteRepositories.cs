using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence.Repositories;

public sealed class ImportBatchRepository(ApplicationDbContext db) : IImportBatchRepository
{
    public async Task<IReadOnlyList<ImportBatch>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await db.ImportBatches
            .AsNoTracking()
            .Select(x => new ImportBatch
            {
                Id = x.Id,
                EntityType = x.EntityType,
                FileName = x.FileName,
                Status = x.Status,
                HangfireJobId = x.HangfireJobId,
                ErrorMessage = x.ErrorMessage,
                TotalRows = x.TotalRows,
                SucceededRows = x.SucceededRows,
                FailedRows = x.FailedRows,
                UploadedByEmail = x.UploadedByEmail,
                CreatedAtUtc = x.CreatedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc
            })
            .ToListAsync(cancellationToken);
        return list.OrderByDescending(x => x.CreatedAtUtc).ToList();
    }

    public async Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.ImportBatches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<ImportBatch?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.ImportBatches.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AddAsync(ImportBatch batch, CancellationToken cancellationToken = default) =>
        await db.ImportBatches.AddAsync(batch, cancellationToken);

    public void Update(ImportBatch batch)
    {
        if (db.Entry(batch).State == EntityState.Detached) db.ImportBatches.Update(batch);
    }
}

public sealed class HolidayRepository(ApplicationDbContext db) : IHolidayRepository
{
    public async Task<IReadOnlyList<PublicHoliday>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.PublicHolidays.AsNoTracking().OrderBy(h => h.Date).ToListAsync(cancellationToken);

    public async Task<PublicHoliday?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.PublicHolidays.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

    public async Task AddAsync(PublicHoliday holiday, CancellationToken cancellationToken = default) =>
        await db.PublicHolidays.AddAsync(holiday, cancellationToken);

    public void Remove(PublicHoliday holiday) => db.PublicHolidays.Remove(holiday);
}

public sealed class LeaveRequestRepository(ApplicationDbContext db) : ILeaveRequestRepository
{
    public async Task<IReadOnlyList<LeaveRequest>> GetAllAsync(
        Guid? employeeId = null,
        LeaveStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.LeaveRequests.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (employeeId.HasValue) query = query.Where(l => l.EmployeeId == employeeId.Value);
        if (status.HasValue) query = query.Where(l => l.Status == status.Value);

        var items = await query.ToListAsync(cancellationToken);
        return items.OrderByDescending(l => l.CreatedAtUtc).ToList();
    }

    public async Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.LeaveRequests.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task AddAsync(LeaveRequest request, CancellationToken cancellationToken = default) =>
        await db.LeaveRequests.AddAsync(request, cancellationToken);

    public void Update(LeaveRequest request)
    {
        if (db.Entry(request).State == EntityState.Detached) db.LeaveRequests.Update(request);
    }
}

public sealed class OrganizationRepository(ApplicationDbContext db) : IOrganizationRepository
{
    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken cancellationToken = default) =>
        await db.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(cancellationToken);

    public async Task<bool> ExistsBranchCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await db.Branches.AnyAsync(b => b.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    public async Task AddBranchAsync(Branch branch, CancellationToken cancellationToken = default) =>
        await db.Branches.AddAsync(branch, cancellationToken);

    public async Task<Branch?> GetBranchByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Branches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public void RemoveBranch(Branch branch) => db.Branches.Remove(branch);

    public async Task<IReadOnlyList<DepartmentEntity>> GetDepartmentsAsync(CancellationToken cancellationToken = default) =>
        await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(cancellationToken);

    public async Task<bool> ExistsDepartmentCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await db.Departments.AnyAsync(d => d.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    public async Task AddDepartmentAsync(DepartmentEntity department, CancellationToken cancellationToken = default) =>
        await db.Departments.AddAsync(department, cancellationToken);

    public async Task<DepartmentEntity?> GetDepartmentByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public void RemoveDepartment(DepartmentEntity department) => db.Departments.Remove(department);

    public async Task<IReadOnlyList<JobTitleEntity>> GetJobTitlesAsync(CancellationToken cancellationToken = default) =>
        await db.JobTitles.AsNoTracking().OrderBy(j => j.Title).ToListAsync(cancellationToken);

    public async Task<bool> ExistsJobTitleCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await db.JobTitles.AnyAsync(j => j.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    public async Task AddJobTitleAsync(JobTitleEntity jobTitle, CancellationToken cancellationToken = default) =>
        await db.JobTitles.AddAsync(jobTitle, cancellationToken);

    public async Task<JobTitleEntity?> GetJobTitleByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.JobTitles.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public void RemoveJobTitle(JobTitleEntity jobTitle) => db.JobTitles.Remove(jobTitle);
}

public sealed class LoanRepository(ApplicationDbContext db) : ILoanRepository
{
    public async Task<IReadOnlyList<EmployeeLoan>> GetAllAsync(Guid? employeeId = null, CancellationToken cancellationToken = default)
    {
        var query = db.EmployeeLoans.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (employeeId.HasValue) query = query.Where(l => l.EmployeeId == employeeId.Value);
        var items = await query.ToListAsync(cancellationToken);
        return items.OrderByDescending(l => l.CreatedAtUtc).ToList();
    }

    public async Task<IReadOnlyList<EmployeeLoan>> GetActiveForPeriodAsync(Guid? employeeId, string payPeriod, CancellationToken cancellationToken = default)
    {
        var query = db.EmployeeLoans
            .Where(l => l.Status == LoanStatus.Active && l.RemainingBalance > 0m);
        if (employeeId.HasValue) query = query.Where(l => l.EmployeeId == employeeId.Value);

        var items = await query.ToListAsync(cancellationToken);
        return items.Where(l => string.CompareOrdinal(l.StartPayPeriod, payPeriod) <= 0).ToList();
    }

    public async Task<EmployeeLoan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.EmployeeLoans.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task AddAsync(EmployeeLoan loan, CancellationToken cancellationToken = default) =>
        await db.EmployeeLoans.AddAsync(loan, cancellationToken);

    public void Update(EmployeeLoan loan)
    {
        if (db.Entry(loan).State == EntityState.Detached) db.EmployeeLoans.Update(loan);
    }
}

public sealed class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public async Task<IReadOnlyList<NotificationLog>> GetRecentAsync(Guid? employeeId = null, CancellationToken cancellationToken = default)
    {
        var query = db.NotificationLogs.AsNoTracking().AsQueryable();
        if (employeeId.HasValue) query = query.Where(n => n.EmployeeId == employeeId.Value);
        var list = await query.ToListAsync(cancellationToken);
        return list.OrderByDescending(n => n.CreatedAtUtc).Take(50).ToList();
    }

    public async Task AddRangeAsync(IEnumerable<NotificationLog> notifications, CancellationToken cancellationToken = default) =>
        await db.NotificationLogs.AddRangeAsync(notifications, cancellationToken);
}

public sealed class DocumentRepository(ApplicationDbContext db) : IDocumentRepository
{
    public async Task<IReadOnlyList<EmployeeDocument>> GetForEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var list = await db.EmployeeDocuments.AsNoTracking().Where(d => d.EmployeeId == employeeId).ToListAsync(cancellationToken);
        return list.OrderByDescending(d => d.UploadedAtUtc).ToList();
    }

    public async Task<EmployeeDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.EmployeeDocuments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task AddAsync(EmployeeDocument document, CancellationToken cancellationToken = default) =>
        await db.EmployeeDocuments.AddAsync(document, cancellationToken);

    public void Remove(EmployeeDocument document) => db.EmployeeDocuments.Remove(document);
}

public sealed class AssetRepository(ApplicationDbContext db) : IAssetRepository
{
    public async Task<IReadOnlyList<CompanyAsset>> GetAllAsync(Guid? employeeId = null, CancellationToken cancellationToken = default)
    {
        var query = db.CompanyAssets.Include(a => a.AssignedEmployee).AsQueryable();
        if (employeeId.HasValue) query = query.Where(a => a.AssignedEmployeeId == employeeId.Value);
        return await query.OrderBy(a => a.AssetTag).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByTagAsync(string assetTag, CancellationToken cancellationToken = default) =>
        await db.CompanyAssets.AnyAsync(a => a.AssetTag == assetTag.Trim().ToUpperInvariant(), cancellationToken);

    public async Task<CompanyAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.CompanyAssets.Include(a => a.AssignedEmployee).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task AddAsync(CompanyAsset asset, CancellationToken cancellationToken = default) =>
        await db.CompanyAssets.AddAsync(asset, cancellationToken);

    public void Update(CompanyAsset asset)
    {
        if (db.Entry(asset).State == EntityState.Detached) db.CompanyAssets.Update(asset);
    }
}

