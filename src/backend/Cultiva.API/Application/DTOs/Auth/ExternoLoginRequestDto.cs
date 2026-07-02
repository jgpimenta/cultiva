using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Auth
{
    public class ExternoLoginRequestDto
    {
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "A senha é obrigatória.")]
        //[MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres.")]
        //[RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{6,}$",
        //    ErrorMessage = "A senha deve ter 6+ caracteres, incluindo maiúscula, minúscula, número e caractere especial.")]
        public string Password { get; set; }

        [Compare("Password", ErrorMessage = "As senhas não coincidem.")]
        public string ConfirmaPassword { get; set; }

        [StringLength(100, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-ZÀ-ÿ\s'-]+$",
            ErrorMessage = "Nome contém caracteres inválidos.")]
        public string Nome { get; set; } = string.Empty;
    }
}
