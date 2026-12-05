using ClassPilot.Api.Common.Exceptions;
using FluentValidation;

namespace ClassPilot.Api.Common.Validation;

public static class ValidationExtensions
{
    public static async Task ValidateWithCustomExceptionAsync<T>(
        this IValidator<T> validator,
        T model,
        CancellationToken cancellationToken = default)
    {
        var result = await validator.ValidateAsync(model, cancellationToken);
        if (result.IsValid)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(error => ToCamelCase(error.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

        throw new RequestValidationException(errors);
    }

    private static string ToCamelCase(string value) => string.IsNullOrWhiteSpace(value)
        ? value
        : char.ToLowerInvariant(value[0]) + value[1..];
}
