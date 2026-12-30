using System.ComponentModel.DataAnnotations;

namespace Authentication.Application;

public sealed record ForgotPasswordRequest([Required, EmailAddress, StringLength(320)] string Email);
