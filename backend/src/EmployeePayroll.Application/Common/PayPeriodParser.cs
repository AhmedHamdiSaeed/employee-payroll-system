using System.Globalization;
using FluentValidation;
using FluentValidation.Results;

namespace EmployeePayroll.Application.Common;

public static class PayPeriodParser
{
    public static DateOnly ParseRequiredMonth(string? month, string parameterName = "month")
    {
        var trimmed = month?.Trim();
        if (!DateOnly.TryParseExact(
                $"{trimmed}-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure(parameterName, "Month must be provided in 'yyyy-MM' format (e.g., 2026-03).")
            });
        }

        return parsed;
    }

    public static bool IsValidFormat(string? month)
    {
        if (string.IsNullOrWhiteSpace(month) || month.Trim().Length != 7)
        {
            return false;
        }

        return DateOnly.TryParseExact(
            $"{month.Trim()}-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);
    }
}
