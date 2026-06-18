using FluentResults;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using UserService.Entities;
using UserService.Interfaces.Repository;
using UserService.Interfaces.Services;
using UserService.Messaging.Events;
using UserService.Models.Request;
using UserService.Models.Response;

namespace UserService.Services;

public class AccountService : IAccountService
{
    private const string AuthFailureMessage = "Invalid username or password";
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<UserEntity> _hasher;
    private readonly ITokenService _tokenService;
    private readonly IPublishEndpoint _publishEndpoint;

    public AccountService(IUserRepository userRepository, IPasswordHasher<UserEntity> hasher,
        ITokenService tokenService, IPublishEndpoint publishEndpoint)
    {
        _userRepository = userRepository;
        _hasher = hasher;
        _tokenService = tokenService;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result> CreateUser(CreateUserRequest request, bool isAdministrator = false)
    {
        var userId = await _userRepository.GetUserIdByEmail(request.Email);
        if (userId is not null)
            return Result.Fail(new Error("User already exists"));
        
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
            return Result.Fail(new Error(AuthFailureMessage));

        if (user.LockedOut)
        {
            return Result.Fail(new Error("User locked out"));
        }

        var isCorrectPassword = _hasher.VerifyHashedPassword(user: user, user.Password!, request.Password);

        if (isCorrectPassword == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            await _userRepository.UpdateLoginAttempts(user);
            var message = AuthFailureMessage;
            if (user.FailedLoginAttempts >= 3)
            {
                await _userRepository.LockAccount(user);
                message = "User locked out";
            }

            return Result.Fail(new Error(message));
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

    public async Task<Result> DeactivateAccount(DeactivateAccountRequest request)
    {

        var user = await _userRepository.GetUserLoginDetailsByUsername(request.Username);
        
        if (user is null)
            return Result.Fail(new Error(AuthFailureMessage));

        var isCorrectPassword = _hasher.VerifyHashedPassword(user: user, user.Password!, request.Password);

        if (isCorrectPassword == PasswordVerificationResult.Failed)
            return Result.Fail(new Error(AuthFailureMessage));

        await _userRepository.DeactivateAccount(user);

        return Result.Ok();
    }
}