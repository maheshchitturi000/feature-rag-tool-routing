using System.ComponentModel.DataAnnotations;

namespace Authentication.Application;

public sealed record RegisterRequest(
    [Required, StringLength(200, MinimumLength = 1)] string FullName,
    [Required, EmailAddress, StringLength(320)] string Email,
    [Required, StringLength(128, MinimumLength = 10)] string Password);
