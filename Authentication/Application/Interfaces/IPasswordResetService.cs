namespace Authentication.Application;

public interface IPasswordResetService
{
    Task SendLinkAsync(string email, CancellationToken cancellationToken);
    Task<bool> ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}
