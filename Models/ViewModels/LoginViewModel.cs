using System.ComponentModel.DataAnnotations;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email obligatorio")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Contraseña obligatoria")]
    [DataType(DataType.Password)]
    public string Password { get; set; }
}