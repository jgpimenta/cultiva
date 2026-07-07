using Cultiva.API.Application.Validators;
using Cultiva.API.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Auth
{
    public class UsuarioRequestDTO
    {
        public Guid Id { get; set; }

        //[Required(ErrorMessage = "O nome é obrigatório.")]
        //[StringLength(100, ErrorMessage = "O nome não pode exceder 100 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        //[StringLength(100, ErrorMessage = "O nome social não pode exceder 100 caracteres.")]
        public string NomeSocial { get; set; } = string.Empty;

        //[Required(ErrorMessage = "O CPF é obrigatório.")]
        //[StringLength(11, MinimumLength = 11, ErrorMessage = "O CPF deve ter 11 caracteres.")]
        [CpfValidation(ErrorMessage = "O CPF informado é inválido.")]
        public string CPF { get; set; } = string.Empty;

        //[Required(ErrorMessage = "O email é obrigatório.")]
        //[EmailAddress(ErrorMessage = "Formato de email inválido.")]
        //[StringLength(150, ErrorMessage = "O email não pode exceder 150 caracteres.")]
        public string Email { get; set; } = string.Empty;

        public string? Password { get; set; }

        public string? Departamento { get; set; }

        public string? Cargo { get; set; }

        public string? RG { get; set; }

        public string? OrgaoEmissor { get; set; }

        //[Phone(ErrorMessage = "Formato de celular inválido.")]
        public string? Celular { get; set; }

        //[Phone(ErrorMessage = "Formato de Whatsapp inválido.")]
        public string? Whatsapp { get; set; }

        public string? Instagram { get; set; }

        public string? Facebook { get; set; }

        public string? Linkedin { get; set; }

        //[Url(ErrorMessage = "Formato de URL de avatar inválido.")]
        public string? AvatarUrl { get; set; }

        //[Required(ErrorMessage = "O tipo de usuário é obrigatório.")]
        public TipoUsuario? TipoUsuario { get; set; }

        //[Required(ErrorMessage = "O gênero é obrigatório.")]
        public Genero? Genero { get; set; }

        public Guid? EmpresaId { get; set; }
    }

    public class UsuarioResponseDTO
    {
        public Guid? Id { get; set; }
        public string? Nome { get; set; } 
        public string? NomeSocial { get; set; } 
        public string? CPF { get; set; } 
        public string? Email { get; set; }
        public bool? IsLoginExterno { get; set; }
        public string? Departamento { get; set; }
        public string? Cargo { get; set; }
        public string? RG { get; set; }
        public string? OrgaoEmissor { get; set; }
        public string? Celular { get; set; }
        public string? Whatsapp { get; set; }
        public string? Instagram { get; set; }
        public string? Facebook { get; set; }
        public string? Linkedin { get; set; }
        public string? AvatarUrl { get; set; }
        public TipoUsuario? TipoUsuario { get; set; }
        public Genero? Genero { get; set; }
        public Guid? EmpresaId { get; set; }
        public DateTime DtCriacao { get; set; }
        public DateTime? DtAtualizacao { get; set; }
    }
}