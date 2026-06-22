using FluentResults;
using Microsoft.AspNetCore.Http.HttpResults;
using UserService.Enums;
using UserService.Errors;

namespace UserService.Extensions;

public static class ResultExtension
{
    public static IResult ToResults(Result results)
    {
        if (results.IsSuccess) return TypedResults.Ok();
        var error = results.Errors.OfType<AccountServiceError>().FirstOrDefault();
        if (error is not null)
        {
            switch (error.ErrorType)
            {
                case AccountServiceErrorType.UserAlreadyExists:
                    return TypedResults.Conflict(error.Message);
                case AccountServiceErrorType.ServiceUnavailable:
                    return TypedResults.StatusCode(503);
                case AccountServiceErrorType.NotFound:
                    return TypedResults.NotFound();
                case AccountServiceErrorType.AuthFailure:
                    return TypedResults.Unauthorized();
                case AccountServiceErrorType.LockoutFailure:
                    return TypedResults.StatusCode(423);
            }
        }

        return TypedResults.BadRequest();
    }
    
    public static Results<Ok<T>, ProblemHttpResult> ToResults<T>(Result<T> results)
    {
        if (results.IsSuccess) return TypedResults.Ok(results.Value);
    
        var error = results.Errors.OfType<AccountServiceError>().FirstOrDefault();
        if (error is not null)
        {
            switch (error.ErrorType)
            {
                case AccountServiceErrorType.UserAlreadyExists:
                    return TypedResults.Problem(statusCode:409);
                case AccountServiceErrorType.ServiceUnavailable:
                    return TypedResults.Problem(statusCode:503);
                case AccountServiceErrorType.NotFound:
                    return TypedResults.Problem(statusCode:404);
                case AccountServiceErrorType.AuthFailure:
                    return TypedResults.Problem(statusCode:401);
                case AccountServiceErrorType.LockoutFailure:
                    return TypedResults.Problem(statusCode:423);
            }
        }

        return TypedResults.Problem(statusCode: 500);
    }
}