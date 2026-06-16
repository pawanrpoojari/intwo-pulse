using FluentValidation;
using FluentValidation.Results;

namespace IntwoPulse.Api.Extensions;

public static class ValidationExtensions
{
    public static IResult? ToValidationProblem(this ValidationResult result)
    {
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.ErrorMessage).ToArray());

        return Results.ValidationProblem(errors);
    }

    public static async Task<IResult?> ValidateAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        return result.ToValidationProblem();
    }
}
