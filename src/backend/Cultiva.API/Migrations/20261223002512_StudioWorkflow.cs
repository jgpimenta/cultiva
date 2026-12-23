using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class StudioWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Studio antigo (edição): as tabelas saem e a fila do agente começa limpa.
            // StudioConfiguracao fica: guarda o token do agente que transcreve.
            migrationBuilder.Sql("DELETE FROM [StudioTarefa];");

            migrationBuilder.DropTable(
                name: "StudioSequenciaBroll");

            migrationBuilder.DropTable(
                name: "StudioTrecho");

            migrationBuilder.DropTable(
                name: "StudioSequenciaItem");

            migrationBuilder.DropTable(
                name: "StudioClipe");

            migrationBuilder.DropTable(
                name: "StudioVideo");

            migrationBuilder.DropTable(
                name: "StudioGravacao");

            migrationBuilder.DropTable(
                name: "StudioIdeia");

            migrationBuilder.DropColumn(
                name: "LimiarSilencio",
                table: "StudioConfiguracao");

            migrationBuilder.DropColumn(
                name: "Respiro",
                table: "StudioConfiguracao");

            migrationBuilder.DropColumn(
                name: "ResumirSemFala",
                table: "StudioConfiguracao");

            migrationBuilder.AddColumn<string>(
                name: "RodapeDescricao",
                table: "StudioConfiguracao",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudioEtapaModelo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Fase = table.Column<int>(type: "int", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Dica = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Instrucoes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Checklist = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FerramentaNome = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FerramentaUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Ligada = table.Column<bool>(type: "bit", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioEtapaModelo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioEtapaModelo_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioProducao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Local = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Prioridade = table.Column<byte>(type: "tinyint", nullable: false),
                    PrazoPublicacao = table.Column<DateOnly>(type: "date", nullable: true),
                    Arquivada = table.Column<bool>(type: "bit", nullable: false),
                    UrlYoutube = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    YtTitulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    YtDescricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    YtCapitulos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    YtTags = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    YtHashtags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    YtComentarioFixado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioProducao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioProducao_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioPrompt",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModeloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioPrompt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioPrompt_StudioEtapaModelo_ModeloId",
                        column: x => x.ModeloId,
                        principalTable: "StudioEtapaModelo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioPrompt_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioEtapa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProducaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModeloId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Fase = table.Column<int>(type: "int", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Instrucoes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Conteudo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChecklistJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtConclusao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioEtapa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioEtapa_StudioEtapaModelo_ModeloId",
                        column: x => x.ModeloId,
                        principalTable: "StudioEtapaModelo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioEtapa_StudioProducao_ProducaoId",
                        column: x => x.ProducaoId,
                        principalTable: "StudioProducao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioTranscricao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProducaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Caminho = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Arquivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DuracaoSeg = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    SegmentosJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtTranscricao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioTranscricao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioTranscricao_StudioProducao_ProducaoId",
                        column: x => x.ProducaoId,
                        principalTable: "StudioProducao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudioEtapa_ModeloId",
                table: "StudioEtapa",
                column: "ModeloId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioEtapa_ProducaoId_Ordem",
                table: "StudioEtapa",
                columns: new[] { "ProducaoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioEtapaModelo_UsuarioId_Ordem",
                table: "StudioEtapaModelo",
                columns: new[] { "UsuarioId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioProducao_UsuarioId_Arquivada",
                table: "StudioProducao",
                columns: new[] { "UsuarioId", "Arquivada" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioPrompt_ModeloId",
                table: "StudioPrompt",
                column: "ModeloId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioPrompt_UsuarioId_ModeloId_Ordem",
                table: "StudioPrompt",
                columns: new[] { "UsuarioId", "ModeloId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioTranscricao_ProducaoId",
                table: "StudioTranscricao",
                column: "ProducaoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudioEtapa");

            migrationBuilder.DropTable(
                name: "StudioPrompt");

            migrationBuilder.DropTable(
                name: "StudioTranscricao");

            migrationBuilder.DropTable(
                name: "StudioEtapaModelo");

            migrationBuilder.DropTable(
                name: "StudioProducao");

            migrationBuilder.DropColumn(
                name: "RodapeDescricao",
                table: "StudioConfiguracao");

            migrationBuilder.AddColumn<decimal>(
                name: "LimiarSilencio",
                table: "StudioConfiguracao",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Respiro",
                table: "StudioConfiguracao",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "ResumirSemFala",
                table: "StudioConfiguracao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "StudioIdeia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Formato = table.Column<int>(type: "int", nullable: false),
                    Local = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Prioridade = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioIdeia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioIdeia_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioGravacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdeiaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CaminhoPasta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DuracaoTotalSeg = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TotalClipes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioGravacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioGravacao_StudioIdeia_IdeiaId",
                        column: x => x.IdeiaId,
                        principalTable: "StudioIdeia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdeiaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoOrigemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataGravacao = table.Column<DateOnly>(type: "date", nullable: true),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NormalizarVolume = table.Column<bool>(type: "bit", nullable: false),
                    Proporcao = table.Column<int>(type: "int", nullable: false),
                    RoteiroCta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroDesenvolvimento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroFinalizacao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroGeradoPorIa = table.Column<bool>(type: "bit", nullable: false),
                    RoteiroHook = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroInstrucoes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RoteiroNotas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioVideo_StudioIdeia_IdeiaId",
                        column: x => x.IdeiaId,
                        principalTable: "StudioIdeia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioVideo_StudioVideo_VideoOrigemId",
                        column: x => x.VideoOrigemId,
                        principalTable: "StudioVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioClipe",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GravacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Altura = table.Column<int>(type: "int", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CaminhoRelativo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Classificacao = table.Column<int>(type: "int", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtGravacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DuracaoSeg = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Etiquetas = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Fps = table.Column<decimal>(type: "decimal(7,3)", precision: 7, scale: 3, nullable: false),
                    Largura = table.Column<int>(type: "int", nullable: false),
                    NomeArquivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    Nota = table.Column<byte>(type: "tinyint", nullable: true),
                    Observacao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    PalavrasJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProporcaoFala = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ResumidoEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResumoVisual = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Transcrito = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioClipe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioClipe_StudioGravacao_GravacaoId",
                        column: x => x.GravacaoId,
                        principalTable: "StudioGravacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioSequenciaItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Anotacao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    CortesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EnquadramentoX = table.Column<decimal>(type: "decimal(4,3)", precision: 4, scale: 3, nullable: true),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Papel = table.Column<int>(type: "int", nullable: false),
                    Rotulo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioSequenciaItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaItem_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaItem_StudioVideo_VideoId",
                        column: x => x.VideoId,
                        principalTable: "StudioVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioTrecho",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    GrupoRepeticao = table.Column<int>(type: "int", nullable: true),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    MelhorDoGrupo = table.Column<bool>(type: "bit", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioTrecho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioTrecho_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioSequenciaBroll",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SequenciaItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ancora = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: true),
                    AncoraTexto = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Anotacao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioSequenciaBroll", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaBroll_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaBroll_StudioSequenciaItem_SequenciaItemId",
                        column: x => x.SequenciaItemId,
                        principalTable: "StudioSequenciaItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudioClipe_GravacaoId_Ordem",
                table: "StudioClipe",
                columns: new[] { "GravacaoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioGravacao_IdeiaId",
                table: "StudioGravacao",
                column: "IdeiaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioIdeia_UsuarioId_Status",
                table: "StudioIdeia",
                columns: new[] { "UsuarioId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaBroll_ClipeId",
                table: "StudioSequenciaBroll",
                column: "ClipeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaBroll_SequenciaItemId_Ordem",
                table: "StudioSequenciaBroll",
                columns: new[] { "SequenciaItemId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaItem_ClipeId",
                table: "StudioSequenciaItem",
                column: "ClipeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaItem_VideoId_Ordem",
                table: "StudioSequenciaItem",
                columns: new[] { "VideoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioTrecho_ClipeId_Ordem",
                table: "StudioTrecho",
                columns: new[] { "ClipeId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioVideo_IdeiaId",
                table: "StudioVideo",
                column: "IdeiaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioVideo_VideoOrigemId",
                table: "StudioVideo",
                column: "VideoOrigemId");
        }
    }
}
