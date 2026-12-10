using EmployeePayroll.Application.Interfaces;
using Hangfire;

namespace EmployeePayroll.API.Services;

public sealed class HangfireImportBackgroundScheduler(IBackgroundJobClient backgroundJobs)
    : IImportBackgroundScheduler
{
    public string EnqueueEmployeeImport(Guid batchId) =>
        backgroundJobs.Enqueue<IImportService>(svc => svc.ProcessBatchAsync(batchId, CancellationToken.None));
}

