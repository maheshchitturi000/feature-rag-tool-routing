namespace Authentication.Application;

public interface ITokenIssuer
{
    AuthResponse Issue(Authentication.Domain.User user);
}
