using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class InclusaoTabelasViagem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Moeda",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "char(3)", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Simbolo = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Moeda", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TipoTransporte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoTransporte", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ViagemCategoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemCategoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ViagemProjeto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DataInicio = table.Column<DateOnly>(type: "date", nullable: true),
                    DataFim = table.Column<DateOnly>(type: "date", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemProjeto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemProjeto_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CotacaoMoeda",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MoedaId = table.Column<int>(type: "int", nullable: false),
                    Taxa = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DataHoraRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CotacaoMoeda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CotacaoMoeda_Moeda_MoedaId",
                        column: x => x.MoedaId,
                        principalTable: "Moeda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CotacaoMoeda_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViagemCidade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Pais = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Cidade = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DataInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    DataFim = table.Column<DateOnly>(type: "date", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemCidade", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemCidade_ViagemProjeto_ViagemProjetoId",
                        column: x => x.ViagemProjetoId,
                        principalTable: "ViagemProjeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViagemItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemCidadeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ViagemCategoriaId = table.Column<int>(type: "int", nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ValorOriginal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MoedaId = table.Column<int>(type: "int", nullable: false),
                    Comprado = table.Column<bool>(type: "bit", nullable: false),
                    DataCompra = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CotacaoCongeladaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ValorBrlCongelado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Link = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemItem_CotacaoMoeda_CotacaoCongeladaId",
                        column: x => x.CotacaoCongeladaId,
                        principalTable: "CotacaoMoeda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemItem_Moeda_MoedaId",
                        column: x => x.MoedaId,
                        principalTable: "Moeda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemItem_ViagemCategoria_ViagemCategoriaId",
                        column: x => x.ViagemCategoriaId,
                        principalTable: "ViagemCategoria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemItem_ViagemCidade_ViagemCidadeId",
                        column: x => x.ViagemCidadeId,
                        principalTable: "ViagemCidade",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemItem_ViagemProjeto_ViagemProjetoId",
                        column: x => x.ViagemProjetoId,
                        principalTable: "ViagemProjeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViagemItemHospedagem",
                columns: table => new
                {
                    ViagemItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomeLocal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Endereco = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    LinkReserva = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    CheckIn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckOut = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemItemHospedagem", x => x.ViagemItemId);
                    table.ForeignKey(
                        name: "FK_ViagemItemHospedagem_ViagemItem_ViagemItemId",
                        column: x => x.ViagemItemId,
                        principalTable: "ViagemItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViagemItemTransporte",
                columns: table => new
                {
                    ViagemItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoTransporteId = table.Column<int>(type: "int", nullable: false),
                    Origem = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Destino = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DataHoraSaida = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DataHoraChegada = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TempoViagemMinutos = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemItemTransporte", x => x.ViagemItemId);
                    table.ForeignKey(
                        name: "FK_ViagemItemTransporte_TipoTransporte_TipoTransporteId",
                        column: x => x.TipoTransporteId,
                        principalTable: "TipoTransporte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemItemTransporte_ViagemItem_ViagemItemId",
                        column: x => x.ViagemItemId,
                        principalTable: "ViagemItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CotacaoMoeda_MoedaId_DataHoraRegistro",
                table: "CotacaoMoeda",
                columns: new[] { "MoedaId", "DataHoraRegistro" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_CotacaoMoeda_UsuarioId",
                table: "CotacaoMoeda",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Moeda_Codigo",
                table: "Moeda",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoTransporte_Nome",
                table: "TipoTransporte",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCategoria_Nome",
                table: "ViagemCategoria",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCidade_ViagemProjetoId",
                table: "ViagemCidade",
                column: "ViagemProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItem_CotacaoCongeladaId",
                table: "ViagemItem",
                column: "CotacaoCongeladaId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItem_MoedaId",
                table: "ViagemItem",
                column: "MoedaId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItem_ViagemCategoriaId",
                table: "ViagemItem",
                column: "ViagemCategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItem_ViagemCidadeId",
                table: "ViagemItem",
                column: "ViagemCidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItem_ViagemProjetoId",
                table: "ViagemItem",
                column: "ViagemProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemItemTransporte_TipoTransporteId",
                table: "ViagemItemTransporte",
                column: "TipoTransporteId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemProjeto_UsuarioId",
                table: "ViagemProjeto",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ViagemItemHospedagem");

            migrationBuilder.DropTable(
                name: "ViagemItemTransporte");

            migrationBuilder.DropTable(
                name: "TipoTransporte");

            migrationBuilder.DropTable(
                name: "ViagemItem");

            migrationBuilder.DropTable(
                name: "CotacaoMoeda");

            migrationBuilder.DropTable(
                name: "ViagemCategoria");

            migrationBuilder.DropTable(
                name: "ViagemCidade");

            migrationBuilder.DropTable(
                name: "Moeda");

            migrationBuilder.DropTable(
                name: "ViagemProjeto");
        }
    }
}
