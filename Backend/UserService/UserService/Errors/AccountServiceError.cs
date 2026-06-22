using FluentResults;
using UserService.Enums;

namespace UserService.Errors;

public class AccountServiceError : Error
{
    public AccountServiceErrorType ErrorType { get; set; }
    public object? Data { get; set; }
    public AccountServiceError(string message, AccountServiceErrorType errorType, object? data = null) : base(message)
    {
        ErrorType = errorType;
        Data = data;
    }
}