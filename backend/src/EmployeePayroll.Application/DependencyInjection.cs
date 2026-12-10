using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Application.Services;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeePayroll.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PayrollSettings>(configuration.GetSection(PayrollSettings.SectionName));
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IPayrollCalculator, PayrollCalculator>();
        services.AddScoped<IPayrollSettingsProvider, PayrollSettingsProvider>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPayrollRunService, PayrollRunService>();
        services.AddScoped<IPayrollAdjustmentService, PayrollAdjustmentService>();
        services.AddScoped<IPayrollConfigurationService, PayrollConfigurationService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<ILeaveAndHolidayService, LeaveAndHolidayService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDocumentAndAssetService, DocumentAndAssetService>();
        services.AddScoped<IEosbService, EosbService>();

        return services;
    }
}
