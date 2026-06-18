using UserService.Middleware;

namespace UserService.Extensions;

public static class ValidationFilterExtensions
{
    public static RouteHandlerBuilder AddRequestValidation<T>(
        this RouteHandlerBuilder routeBuilder) where T : class
    {
        return routeBuilder
            .AddEndpointFilter<ValidationFilter<T>>()
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
    }
}