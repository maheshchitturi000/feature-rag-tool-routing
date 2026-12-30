using System.ComponentModel.DataAnnotations;

namespace Authentication.Application;

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(320)] string Email,
    [Required, StringLength(128, MinimumLength = 1)] string Password);
