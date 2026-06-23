using FluentResults;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using UserService.Entities;
using UserService.Enums;
using UserService.Errors;
using UserService.Interfaces.Repository;
using UserService.Interfaces.Services;
using UserService.Messaging.Events;
using UserService.Models.Request;
using UserService.Models.Response;

namespace UserService.Services;

public class AccountService : IAccountService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<UserEntity> _hasher;
    private readonly ITokenService _tokenService;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IIdempotencyKeyRepository _idempotencyKeyRepository;
    private const int LockOutThreshold = 3;
    private const string AuthFailureMessage = "Incorrect username or password";

    public AccountService(IUserRepository userRepository, IPasswordHasher<UserEntity> hasher,
        ITokenService tokenService, IPublishEndpoint publishEndpoint, IIdempotencyKeyRepository idempotencyKeyRepository)
    {
        _userRepository = userRepository;
        _hasher = hasher;
        _tokenService = tokenService;
        _publishEndpoint = publishEndpoint;
        _idempotencyKeyRepository = idempotencyKeyRepository;
    }

    public async Task<Result> CreateUser(CreateUserRequest request, Guid idempotencyKey,bool isAdministrator = false)
    {
        bool isDuplicateRequest = await _idempotencyKeyRepository.IsDuplicateRequest(key: idempotencyKey);
        
        if(isDuplicateRequest)
            return Result.Fail(new AccountServiceError(
                "CreateUser error: Duplicate Request",
                AccountServiceErrorType.Conflict));
        
        var userId = await _userRepository.GetUserIdByEmail(request.Email);
        if (userId is not null)
            return Result.Fail(new AccountServiceError(
                "CreateUser error: Account already exists",
                AccountServiceErrorType.Conflict));

        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Administrator = isAdministrator,
            CreatedAt = DateTime.UtcNow,
        };

        user.Password = _hasher.HashPassword(user, request.Password);
        await _userRepository.CreateUser(user: user);

        await _publishEndpoint.Publish(new SendWelcomeEmailEvent
        {
            Email = user.Email,
            FirstName = user.FirstName,
            UserId = user.Id
        });

        return Result.Ok();
    }

    public async Task<Result<LoginResponse>> Login(LoginRequest request)
    {
        var user = await _userRepository.GetUserLoginDetailsByUsername(request.Username);

        if (user is null)
            return Result.Fail(new AccountServiceError(AuthFailureMessage,
                AccountServiceErrorType.AuthFailure));

        if (user.LockedOut)
        {
            return Result.Fail(new AccountServiceError("User locked out",
                AccountServiceErrorType.LockoutFailure));
        }

        var isCorrectPassword = _hasher.VerifyHashedPassword(user: user, user.Password!, request.Password);

        if (isCorrectPassword == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            await _userRepository.UpdateLoginAttempts(user);
            
            if (user.FailedLoginAttempts >= LockOutThreshold)
            {
                if (!user.LockedOut)
                    await _userRepository.LockAccount(user);
            
                return Result.Fail(new AccountServiceError("User locked out", AccountServiceErrorType.LockoutFailure));
            }

            return Result.Fail(new AccountServiceError(AuthFailureMessage, AccountServiceErrorType.AuthFailure));
        }

        var response = new LoginResponse
        {
            Token = _tokenService.GenerateToken(user.Id, user.Email, user.Administrator)
        };

        var loginSession = new LoginSessionEntity
        {
            LoginSessionId = Guid.NewGuid(),
            UserId = user.Id,
            LoginTime = DateTime.UtcNow,
            LogoutTime = _tokenService.GetSessionExpiryTime(),
        };

        await _userRepository.RegisterLogin(loginSession);
        if (user.FailedLoginAttempts != 0)
        {
            user.FailedLoginAttempts = 0;
            await _userRepository.UpdateLoginAttempts(user);
        }

        return Result.Ok(response);
    }

    public async Task<Result> DeactivateAccount(DeactivateAccountRequest request, string email)
    {
        var user = await _userRepository.GetUserLoginDetailsByUsername(request.Username);
            
        if (user is null ||user.Email != email)
            return Result.Fail(new AccountServiceError(AuthFailureMessage,
                AccountServiceErrorType.AuthFailure));
        
        if (user.LockedOut)
            return Result.Fail(new AccountServiceError("User locked out",
                AccountServiceErrorType.LockoutFailure));

        var isCorrectPassword = _hasher.VerifyHashedPassword(user: user, user.Password!, request.Password);

        if (isCorrectPassword == PasswordVerificationResult.Failed)
            return Result.Fail(new AccountServiceError(AuthFailureMessage,
                AccountServiceErrorType.AuthFailure));

        await _userRepository.DeactivateAccount(user);

        return Result.Ok();
    }
}