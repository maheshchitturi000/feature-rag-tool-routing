namespace Authentication.Application;

public interface IPasswordHasher
{
    PasswordHash Hash(string password);
    bool Verify(string password, PasswordHash stored);
    bool NeedsRehash(PasswordHash stored);
}
