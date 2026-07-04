using Cultiva.API.Application.Validators;
using Cultiva.API.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Auth
{
    public class AutenticacaoDTO
    {
        public class AutenticaoUsuarioRequestDTO
        {
            [StringLength(100, MinimumLength = 3)]
            [RegularExpression(@"^[a-zA-ZÀ-ÿ\s'-]+$",
                ErrorMessage = "Nome contém caracteres inválidos.")]
            public string Nome { get; set; } = string.Empty;

            [Required(ErrorMessage = "O e-mail é obrigatório.")]
            [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
            public string Email { get; set; } = string.Empty;

            [CpfValidation(ErrorMessage = "O CPF informado é inválido.")]
            [Required(ErrorMessage = "O CPF é obrigatório.")]
            public string CPF { get; set; } = string.Empty;

            [RegularExpression(@"^\d{2}\d{5}\d{4}$", ErrorMessage = "O número de telefone deve estar no formato 11989281999.")]
            [Required(ErrorMessage = "O celular é obrigatório.")]
            public string Celular { get; set; } = string.Empty;

            [Required(ErrorMessage = "A senha é obrigatória.")]
            //[MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres.")]
            [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{6,}$",
                ErrorMessage = "A senha deve ter 6+ caracteres, incluindo maiúscula, minúscula, número e caractere especial.")]
            public string Password { get; set; } = string.Empty;

            [Compare("Password", ErrorMessage = "As senhas não coincidem.")]
            public string ConfirmaPassword { get; set; } = string.Empty;
        }
    }
}
