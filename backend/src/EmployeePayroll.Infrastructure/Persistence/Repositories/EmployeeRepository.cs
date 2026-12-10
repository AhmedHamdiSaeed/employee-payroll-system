using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence.Repositories;

public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _dbContext;

    public EmployeeRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<Employee>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? department,
        EmployeeStatus? status,
        CancellationToken cancellationToken = default)
    {
        var (page, size) = PaginationExtensions.Normalize(pageNumber, pageSize);

        var baseQuery = _dbContext.Employees
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(department))
        {
            var dept = department.Trim();
            baseQuery = baseQuery.Where(e => e.Department == dept);
        }

        if (status.HasValue)
        {
            baseQuery = baseQuery.Where(e => e.Status == status.Value);
        }

        var normalizedSearch = SearchNormalizer.NormalizeWhitespace(searchTerm);
        if (normalizedSearch.Length == 0)
        {
            var totalUnfiltered = await baseQuery.CountAsync(cancellationToken);
            var unfilteredItems = await WithDetails(baseQuery)
                .OrderBy(e => e.FullName)
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync(cancellationToken);

            return new PagedResult<Employee>(unfilteredItems, page, size, totalUnfiltered);
        }

        // Layer 1 & 2: Indexed substring, consonant skeleton ("ahmd" -> "hmd"), and phonetic Soundex / DIFFERENCE matching
        var tokens = normalizedSearch
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(5)
            .ToArray();

        var filteredQuery = baseQuery;

        foreach (var rawToken in tokens)
        {
            var tok = rawToken;
            var skel = SearchNormalizer.ToConsonantSkeleton(tok);
            var soundex = SearchNormalizer.ToSoundex(tok);

            var subPattern = $"%{tok}%";
            var skelPattern = skel.Length >= 2 ? $"%{skel}%" : string.Empty;
            var soundexPattern = soundex.Length == 4 ? $"%|{soundex}|%" : string.Empty;

            filteredQuery = filteredQuery.Where(e =>
                EF.Functions.Like(e.FullName, subPattern) ||
                EF.Functions.Like(e.Email, subPattern) ||
                EF.Functions.Like(e.JobTitle, subPattern) ||
                EF.Functions.Like(e.Department, subPattern) ||
                EF.Functions.Like(e.NormalizedSearchKey, subPattern) ||
                (skelPattern.Length > 0 && EF.Functions.Like(e.NormalizedSearchKey, skelPattern)) ||
                (soundexPattern.Length > 0 && EF.Functions.Like(e.NormalizedSearchKey, soundexPattern)));
        }

        var matchedCount = await filteredQuery.CountAsync(cancellationToken);
        if (matchedCount > 0)
        {
            if (matchedCount <= 250)
            {
                var candidates = await filteredQuery
                    .Select(e => new { e.Id, e.FullName, e.Email, e.JobTitle, e.Department })
                    .ToListAsync(cancellationToken);

                var rankedIds = candidates
                    .Select(c => new
                    {
                        c.Id,
                        c.FullName,
                        Score = SearchNormalizer.ScoreEmployeeMatch(
                            normalizedSearch, c.FullName, c.Email, c.JobTitle, c.Department)
                    })
                    .OrderByDescending(x => x.Score)
                    .ThenBy(x => x.FullName, StringComparer.OrdinalIgnoreCase)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .Select(x => x.Id)
                    .ToList();

                return await LoadPageByOrderedIdsAsync(rankedIds, page, size, matchedCount, cancellationToken);
            }

            var pageItems = await WithDetails(filteredQuery)
                .OrderBy(e => e.FullName)
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync(cancellationToken);

            return new PagedResult<Employee>(pageItems, page, size, matchedCount);
        }

        // Layer 3: Typo / transposition / trigram + Levenshtein fallback when exact/phonetic layers match zero rows
        var fuzzyPool = await baseQuery
            .Select(e => new { e.Id, e.FullName, e.Email, e.JobTitle, e.Department })
            .Take(2500)
            .ToListAsync(cancellationToken);

        var fuzzyMatches = fuzzyPool
            .Select(c => new
            {
                c.Id,
                c.FullName,
                Score = SearchNormalizer.ScoreEmployeeMatch(
                    normalizedSearch, c.FullName, c.Email, c.JobTitle, c.Department)
            })
            .Where(x => x.Score >= 0.45)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var fuzzyPageIds = fuzzyMatches
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => x.Id)
            .ToList();

        return await LoadPageByOrderedIdsAsync(fuzzyPageIds, page, size, fuzzyMatches.Count, cancellationToken);
    }

    private IQueryable<Employee> WithDetails(IQueryable<Employee> query) =>
        query
            .Include(e => e.Allowances)
            .Include(e => e.OtherDeductions)
            .AsSplitQuery();

    private async Task<PagedResult<Employee>> LoadPageByOrderedIdsAsync(
        IReadOnlyList<Guid> orderedIds,
        int page,
        int size,
        int totalCount,
        CancellationToken cancellationToken)
    {
        if (orderedIds.Count == 0)
        {
            return new PagedResult<Employee>([], page, size, totalCount);
        }

        var loaded = await WithDetails(_dbContext.Employees.AsNoTracking())
            .Where(e => orderedIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var byId = loaded.ToDictionary(e => e.Id);
        var ordered = orderedIds
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .ToList();

        return new PagedResult<Employee>(ordered, page, size, totalCount);
    }

    public async Task<Employee?> GetByIdAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Employees.AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(e => e.Allowances)
                .Include(e => e.OtherDeductions)
                .AsSplitQuery();
        }

        return await query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var query = _dbContext.Employees.Where(e => e.Email == normalized);

        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<Dictionary<string, Guid>> GetEmailIdMapAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Employees
            .AsNoTracking()
            .Select(e => new { e.Email, e.Id })
            .ToListAsync(cancellationToken);

        return items.ToDictionary(x => x.Email.Trim().ToLowerInvariant(), x => x.Id, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetAllActiveWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .Include(e => e.Allowances)
            .Include(e => e.OtherDeductions)
            .AsSplitQuery()
            .OrderBy(e => e.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        await _dbContext.Employees.AddAsync(employee, cancellationToken);
    }

    public void Update(Employee employee)
    {
        if (_dbContext.Entry(employee).State == EntityState.Detached)
        {
            _dbContext.Employees.Update(employee);
        }
    }
}

