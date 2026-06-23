using FluentResults;
using UserService.Models.Request;
using UserService.Models.Response;

namespace UserService.Interfaces.Services;

public interface IAccountService
{
    public Task<Result> CreateUser(CreateUserRequest request, Guid idempotencyKey,bool isAdministrator = false);
    public Task<Result<LoginResponse>> Login(LoginRequest request);
    public Task<Result> DeactivateAccount(DeactivateAccountRequest request, string email);
}