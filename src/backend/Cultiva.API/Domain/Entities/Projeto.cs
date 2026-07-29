using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Projeto : BaseEntity
{
    public string? Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? NumeroSalic { get; set; }
    public string? Resumo { get; set; }
    public string? Modalidades { get; set; }
    public string? Objetivo { get; set; }
    public string? Justificativa { get; set; }
    public string? Metodologia { get; set; }
    public TipoSegmento? Segmento { get; set; } = TipoSegmento.Outro;
    public ProjetoStatus? Status { get; set; } = ProjetoStatus.Incluido;
    public TarefaPrioridade? Prioridade { get; set; } = TarefaPrioridade.Media;
    public DateTime? DtPrevistaInicio { get; set; }
    public DateTime? DtPrevistaFim { get; set; }
    public DateTime? DtAprovacao { get; set; }
    public int? PublicoEstimado { get; set; }
    public string? ResumoIA { get; set; } // resumo gerado pela IA
    public Guid EmpresaId { get; set; }
    public Guid UsuarioId { get; set; }

    // Navegação
    public Empresa Empresa { get; set; } = null!;
    public Usuario Proprietario { get; set; } = null!;
    public ICollection<ProjetoUsuario> UsuariosDoProjeto { get; set; } = new List<ProjetoUsuario>();
    public ICollection<ProjetoAtividade> AtividadesDoProjeto { get; set; } = new List<ProjetoAtividade>();
    public ICollection<ProjetoDocumento> Documentos { get; set; } = new List<ProjetoDocumento>();
    public ICollection<ProjetoEvento> Eventos { get; set; } = new List<ProjetoEvento>();
    public ICollection<ProjetoHistoricoStatus> HistoricoDoStatus { get; set; } = new List<ProjetoHistoricoStatus>();

    //Métodos de Negócios
    /// <summary>
    /// Altera o status do projeto e registra a mudança no histórico.
    /// </summary>
    /// <param name="novoStatus">O novo status a ser atribuído ao projeto.</param>
    /// <param name="usuarioResponsavelId">O ID do usuário que realizou a mudança de status.</param>
    /// <param name="observacao">Uma observação opcional sobre a mudança de status.</param>
    public void AlterarStatus(ProjetoStatus novoStatus, Guid usuarioResponsavelId, string? observacao = null)
    {
        if (Status != novoStatus)
        {
            var historico = new ProjetoHistoricoStatus
            {
                ProjetoId = Id,
                DoStatus = Status,
                ParaStatus = novoStatus,
                DtAlteracao = DateTime.UtcNow,
                UsuarioId = usuarioResponsavelId,
                Observacoes = observacao
            };

            HistoricoDoStatus.Add(historico);
            Status = novoStatus;
        }
    }

    /// <summary>
    /// Adiciona um usuário à equipe do projeto.
    /// </summary>
    /// <param name="usuarioId">O ID do usuário a ser adicionado.</param>
    /// <param name="funcao">A função do usuário no projeto.</param>
    public void AdicionarUsuario(Guid usuarioId, FuncaoNoProjeto funcao)
    {
        if (!UsuariosDoProjeto.Any(pu => pu.UsuarioId == usuarioId))
        {
            var projetoUsuario = new ProjetoUsuario
            {
                ProjetoId = Id,
                UsuarioId = usuarioId,
                Role = funcao,
                DtAssociacao = DateTime.UtcNow
            };
            UsuariosDoProjeto.Add(projetoUsuario);
        }
    }

    /// <summary>
    /// Remove um usuário da equipe do projeto.
    /// </summary>
    /// <param name="usuarioId">O ID do usuário a ser removido.</param>
    public void RemoverUsuario(Guid usuarioId)
    {
        var usuarioParaRemover = UsuariosDoProjeto.FirstOrDefault(pu => pu.UsuarioId == usuarioId);
        if (usuarioParaRemover != null)
        {
            UsuariosDoProjeto.Remove(usuarioParaRemover);
        }
    }

    /// <summary>
    /// Adiciona um novo documento ao projeto.
    /// </summary>
    /// <param name="nomeArquivo">O nome do arquivo do documento.</param>
    /// <param name="urlArquivo">A URL de armazenamento do documento.</param>
    /// <param name="tipoDocumento">O tipo do documento (e.g., "Contrato", "Relatório").</param>
    public void AdicionarDocumento(string nomeArquivo, string urlArquivo, TipoDocumento tipoDocumento)
    {
        var documento = new ProjetoDocumento
        {
            ProjetoId = Id,
            FileName = nomeArquivo,
            BlobUrl = urlArquivo,
            Tipo = tipoDocumento,
        };
        Documentos.Add(documento);
    }

    public bool PodeSerEditado()
    {
        // Exemplo: projetos em status "Concluido" ou "Cancelado" não podem ser editados.
        return Status != ProjetoStatus.Concluido && Status != ProjetoStatus.Cancelado;
    }

    public void AprovarProjeto(DateTime dataAprovacao)
    {
        if (Status != ProjetoStatus.Aprovado)
        {
            DtAprovacao = dataAprovacao;
            Status = ProjetoStatus.Aprovado;
        }
    }
}
