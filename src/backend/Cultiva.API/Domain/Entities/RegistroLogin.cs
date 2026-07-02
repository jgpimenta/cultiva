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
        public string? Observacoes2 { get; set; }

        public Usuario? Usuario { get; set; } = null;
    }
}
