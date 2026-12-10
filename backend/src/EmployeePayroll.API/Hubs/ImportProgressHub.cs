using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EmployeePayroll.API.Hubs;

[Authorize(Roles = "HR,PayrollClerk")]
public sealed class ImportProgressHub : Hub
{
}

public sealed class SignalRImportProgressNotifier(IHubContext<ImportProgressHub> hubContext)
    : IImportProgressNotifier
{
    public async Task NotifyProgressAsync(
        ImportProgressNotification notification,
        CancellationToken cancellationToken = default)
    {
        await hubContext.Clients.All.SendAsync("ImportProgress", notification, cancellationToken);
    }

    public async Task NotifyCompletedAsync(
        ImportProgressNotification notification,
        CancellationToken cancellationToken = default)
    {
        await hubContext.Clients.All.SendAsync("ImportCompleted", notification, cancellationToken);
    }
}

