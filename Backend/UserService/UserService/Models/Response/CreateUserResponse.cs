using FluentValidation.Results;

namespace UserService.Models.Response;

public class CreateUserResponse
{
    public bool IsAccountCreated { get; set; }
    public bool IsAdministratorAccount { get; set; }
}