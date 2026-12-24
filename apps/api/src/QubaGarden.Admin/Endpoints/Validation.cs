using FluentValidation;

namespace QubaGarden.Admin.Endpoints;

internal static class Validation
{
    /// <summary>Sorğunun gövdəsini use case-dən əvvəl yoxlayır.</summary>
    public static RouteHandlerBuilder Validate<T>(this RouteHandlerBuilder builder, IValidator<T> validator) =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            var result = await validator
                .ValidateAsync(context.Arguments.OfType<T>().Single(), context.HttpContext.RequestAborted)
                .ConfigureAwait(false);

            return result.IsValid
                ? await next(context).ConfigureAwait(false)
                : Results.Problem(result.Errors[0].ErrorMessage, statusCode: StatusCodes.Status400BadRequest);
        });
}
