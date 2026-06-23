using System.Security.Claims;
using FluentResults;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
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

    private static async Task<IResult> CreateUser(CreateUserRequest request, [FromHeader] Guid idempotencyKey,
        IAccountService accountService)
    {
        var result = await accountService.CreateUser(request, idempotencyKey);
        return ResultExtension.ToResults(result);
    }

    private static async Task<IResult> CreateAdministratorUser(
        CreateUserRequest request, [FromHeader] Guid idempotencyKey, IAccountService accountService)
    {
        var result = await accountService.CreateUser(request: request, idempotencyKey, isAdministrator: true);
        return ResultExtension.ToResults(result);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> Login(LoginRequest request,
        IAccountService accountService)
    {
        var result = await accountService.Login(request);
        return ResultExtension.ToResults(result);
    }

    private static async Task<IResult> DeactivateAccount(
        DeactivateAccountRequest request, IAccountService accountService, ClaimsPrincipal user)
    {
        var email = user.FindFirst(ClaimTypes.Email)!.Value;
        var result = await accountService.DeactivateAccount(request, email);
        return ResultExtension.ToResults(result);
    }
}