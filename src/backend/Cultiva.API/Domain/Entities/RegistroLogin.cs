namespace Cultiva.API.Domain.Entities
{
    public class RegistroLogin
    {
        public int Id { get; set; }
        public Guid UsuarioId { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public DateTime? DtLogin { get; set; }
        public DateTime? DtLogout { get; set; }
        public string? Observacoes { get; set; }
        public string? UserAgent { get; set; } // Armazena informações do navegador ou dispositivo do usuário

        public Usuario? Usuario { get; set; } = null;
    }
}
