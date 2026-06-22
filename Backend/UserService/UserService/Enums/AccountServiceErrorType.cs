namespace UserService.Enums;

public enum AccountServiceErrorType
{
    UserAlreadyExists,
    ServiceUnavailable,
    NotFound,
    AuthFailure,
    LockoutFailure,
}