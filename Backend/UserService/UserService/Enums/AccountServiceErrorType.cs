namespace UserService.Enums;

public enum AccountServiceErrorType
{
    Conflict,
    ServiceUnavailable,
    NotFound,
    AuthFailure,
    LockoutFailure,
}