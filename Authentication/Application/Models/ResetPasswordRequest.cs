using System.ComponentModel.DataAnnotations;

namespace Authentication.Application;

public sealed record ResetPasswordRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Token,
    [Required, StringLength(128, MinimumLength = 10)] string Password);
