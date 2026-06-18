using FluentResults;
using Microsoft.AspNetCore.Http.HttpResults;
using UserService.Extensions;
using UserService.Interfaces.Services;
using UserService.Models.Request;
using UserService.Models.Response;

namespace UserService.Endpoints;

public static class UserEndpoints
{
    public static void AddUserEndpoints(this WebApplication app)
    {
        app.MapPost("/CreateUser", CreateUser).AddRequestValidation<CreateUserRequest>();
        app.MapPost("/CreateUser/Administrator", CreateAdministratorUser).RequireAuthorization("Admin")
            .AddRequestValidation<CreateUserRequest>();
        app.MapPost("/Login", Login).AddRequestValidation<LoginRequest>();
        app.MapPatch("/DeactivateAccount", DeactivateAccount).RequireAuthorization()
            .AddRequestValidation<DeactivateAccountRequest>();
    }

    private static async Task<Results<Ok, ProblemHttpResult>> CreateUser(CreateUserRequest request,
        IAccountService accountService)
    {
        var response = await accountService.CreateUser(request);
        return ResponseFilter(response);
    }

    private static async Task<Results<Ok, ProblemHttpResult>> CreateAdministratorUser(
        CreateUserRequest request, IAccountService accountService)
    {
        var response = await accountService.CreateUser(request: request, isAdministrator: true);
        return ResponseFilter(response);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> Login(LoginRequest request,
        IAccountService accountService)
    {
        var loginResponse = await accountService.Login(request);
        return ResponseFilter(loginResponse);
    }

    private static async Task<Results<Ok, ProblemHttpResult>> DeactivateAccount(
        DeactivateAccountRequest request, IAccountService accountService)
    {
        var deactivateAccountResponse = await accountService.DeactivateAccount(request);
        return ResponseFilter(deactivateAccountResponse);
    }

    private static Results<Ok<T>, ProblemHttpResult> ResponseFilter<T>(Result<T> result) where T : class
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return TypedResults.Problem(
            detail: result.Errors.FirstOrDefault()!.Message,
            statusCode: StatusCodes.Status400BadRequest
        );
    }
    private static Results<Ok, ProblemHttpResult> ResponseFilter(Result result)
    {
        return result.IsSuccess
            ? TypedResults.Ok()
            : TypedResults.Problem(detail: result.Errors.FirstOrDefault()!.Message,
                statusCode: StatusCodes.Status400BadRequest);
    }
}