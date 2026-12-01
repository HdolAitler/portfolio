using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// The sign-in form of the editor side. Only a password: there is one editor (me).
public class LoginForm
{
    [Required(ErrorMessage = "Enter the editor password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
