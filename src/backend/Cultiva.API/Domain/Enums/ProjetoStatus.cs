using Ardalis.SmartEnum;

namespace Cultiva.API.Domain.Enums;

public sealed class ProjetoStatus : SmartEnum<ProjetoStatus>
{
    // ─── Definição dos valores ───────────────────────────────────────────────

    public static readonly ProjetoStatus Incluido = new(
        name: "Incluído",
        value: 1,
        podeEditar: true,
        podeExcluir: true,
        podeAvancar: true,
        podeCancelar: true,
        proximosStatus: [2]
    );

    public static readonly ProjetoStatus EmAvaliacao = new(
        name: "Em Avaliação",
        value: 2,
        podeEditar: false,
        podeExcluir: false,
        podeAvancar: true,
        podeCancelar: true,
        proximosStatus: [3, 7]
    );

    public static readonly ProjetoStatus Aprovado = new(
        name: "Aprovado",
        value: 3,
        podeEditar: false,
        podeExcluir: false,
        podeAvancar: true,
        podeCancelar: true,
        proximosStatus: [4]
    );

    public static readonly ProjetoStatus EmAndamento = new(
        name: "Em Andamento",
        value: 4,
        podeEditar: true,
        podeExcluir: false,
        podeAvancar: true,
        podeCancelar: true,
        proximosStatus: [5]
    );

    public static readonly ProjetoStatus PrestacaoContas = new(
        name: "Prestação de Contas",
        value: 5,
        podeEditar: true,
        podeExcluir: false,
        podeAvancar: true,
        podeCancelar: false,
        proximosStatus: [6]
    );

    public static readonly ProjetoStatus Concluido = new(
        name: "Concluído",
        value: 6,
        podeEditar: false,
        podeExcluir: false,
        podeAvancar: false,
        podeCancelar: false,
        proximosStatus: []
    );

    public static readonly ProjetoStatus Cancelado = new(
        name: "Cancelado",
        value: 7,
        podeEditar: false,
        podeExcluir: false,
        podeAvancar: false,
        podeCancelar: false,
        proximosStatus: []
    );

    // ─── Propriedades de comportamento ──────────────────────────────────────

    /// <summary>Indica se o projeto pode ter seus dados editados neste status.</summary>
    public bool PodeEditar { get; }

    /// <summary>Indica se o projeto pode ser excluído neste status.</summary>
    public bool PodeExcluir { get; }

    /// <summary>Indica se o projeto pode avançar para o próximo status.</summary>
    public bool PodeAvancar { get; }

    /// <summary>Indica se o projeto pode ser cancelado neste status.</summary>
    public bool PodeCancelar { get; }

    /// <summary>Lista dos valores inteiros dos status para os quais este pode transitar.</summary>
    private readonly int[] _proximosStatus;

    // ─── Construtor privado ──────────────────────────────────────────────────

    private ProjetoStatus(
        string name,
        int value,
        bool podeEditar,
        bool podeExcluir,
        bool podeAvancar,
        bool podeCancelar,
        int[] proximosStatus) : base(name, value)
    {
        PodeEditar = podeEditar;
        PodeExcluir = podeExcluir;
        PodeAvancar = podeAvancar;
        PodeCancelar = podeCancelar;
        _proximosStatus = proximosStatus;
    }

    // ─── Métodos de comportamento ────────────────────────────────────────────

    /// <summary>
    /// Retorna todos os status para os quais este pode transitar.
    /// </summary>
    public IEnumerable<ProjetoStatus> GetProximosStatus() => _proximosStatus.Select(FromValue);

    /// <summary>
    /// Verifica se a transição para o status informado é permitida.
    /// Lança exceção se a transição for inválida.
    /// </summary>
    public ProjetoStatus TransitarPara(ProjetoStatus novoStatus)
    {
        if (!_proximosStatus.Contains(novoStatus.Value))
            throw new InvalidOperationException($"Transição inválida: '{Name}' não pode avançar para '{novoStatus.Name}'.");

        return novoStatus;
    }

    /// <summary>
    /// Indica se o projeto está em uma fase ativa (em execução).
    /// </summary>
    public bool EstaAtivo()
        => this == EmAndamento || this == PrestacaoContas;

    /// <summary>
    /// Indica se o projeto está em uma fase terminal (não pode mais avançar).
    /// </summary>
    public bool EstaFinalizado()
        => this == Concluido || this == Cancelado;
}