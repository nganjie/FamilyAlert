namespace FamilyAlert.Api.Services.Interfaces;

public interface IPasswordPolicy
{
    bool IsAcceptable(string password, string email);
}
