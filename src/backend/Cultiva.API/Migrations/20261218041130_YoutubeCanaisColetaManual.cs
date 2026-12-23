using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class YoutubeCanaisColetaManual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VideoId",
                table: "YoutubeCanalPublicoTopVideo",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "VideosPublicados",
                table: "YoutubeCanalPublicoColeta",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "TotalVideos",
                table: "YoutubeCanalPublicoColeta",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "Manual",
                table: "YoutubeCanalPublicoColeta",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Observacao",
                table: "YoutubeCanalPublicoColeta",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            // Histórico coletado à mão (out-nov/2026) para o usuário dono dos dados.
            // Se o canal já estiver na lista do usuário, as coletas entram nele.
            // EXEC: compila só na execução (no script idempotente as colunas novas ainda não existem na compilação).
            migrationBuilder.Sql(@"EXEC(N'
DECLARE @u UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM Usuario WHERE Email = N''jgpimenta@gmail.com'');
DECLARE @c UNIQUEIDENTIFIER;
IF @u IS NOT NULL
BEGIN
    -- Alan Schencke (@alan.schencke)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCLv1EAFOAWVetWyrzSz1JtA'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''8a7b0dc4-ede4-548c-8e75-866ab90da55c'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCLv1EAFOAWVetWyrzSz1JtA'', N''Alan Schencke'', N''@alan.schencke'', N''https://yt3.googleusercontent.com/d2g1CmSSNRHBV10FkvLgjuEr6-ujXffuM5rov82Wx7Axifkjs5bN1T3dcS864gaZ2aswOpWtEQ=s900-c-k-c0x00ffffff-no-rj'', ''2013-08-25'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''f807e18c-4af7-57f0-b1e8-f158b9373fc1'', @c, ''2026-09-17T15:00:00'', NULL, 57, 57, 1, N''Canal reativado em 31/07/2024. Vídeo com mais views: 55 mil; com menos views: 23. Primeiro vídeo: 31/07/2024; último: 16/09/2026. Média de 2 vídeos por mês; a partir de maio, 2 por semana. Muitos vídeos com poucas visualizações; depois de 07/08/2026 um vídeo chegou a 6 mil views, depois outros a 10 mil e 55 mil.'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''7a1eb71b-b4ef-5f7d-8d08-4556e221548e'', @c, ''2026-10-17T15:00:00'', 910, NULL, NULL, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''527bbe62-826f-5940-9a27-cafd338d98eb'', @c, ''2026-10-21T15:00:00'', NULL, 76, 76, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''c5d4951e-39f2-5964-83a8-f8e1591bbca1'', @c, ''2026-10-31T15:00:00'', 6140, NULL, NULL, 1, N''Aumentou quase 7x o número de inscritos em 2 meses e meio. Desde setembro, média de 3 vídeos por semana.'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''3ef7c836-84a5-5ab1-8939-cc1d4ba1910d'', @c, ''2026-11-20T15:00:00'', 7730, 86, 86, 1, NULL, SYSUTCDATETIME(), 1);
    -- ED investe (@ED_investe)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCSFwcsNL4a80pdK_3AFz1uA'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''54b683bd-c251-5701-a593-58d76bee54e3'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCSFwcsNL4a80pdK_3AFz1uA'', N''ED investe'', N''@ED_investe'', N''https://yt3.googleusercontent.com/xDURqd7EnRpXl7k5BFJ1FZNkq4cJFPB01kLUAtCRKuBpaxcp62tGsDylqFd1cDqd8vDN471F=s900-c-k-c0x00ffffff-no-rj'', ''2026-08-08'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''ad82b337-58aa-5012-947c-826e24e9dfec'', @c, ''2026-10-31T15:00:00'', 1008, 7, 7, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''133b7289-007f-51af-b58b-f8bddab7a39e'', ''ad82b337-58aa-5012-947c-826e24e9dfec'', 1, N''s2ux_USeo0I'', N''Larguei a CLT Para Fazer Uber: O Que Ninguém Te Conta'', N''https://i.ytimg.com/vi/s2ux_USeo0I/mqdefault.jpg'', ''2026-10-18'', 477000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''b8923978-4fef-528f-a995-230288f52a69'', ''ad82b337-58aa-5012-947c-826e24e9dfec'', 2, N''DoceBm7HDsQ'', N''Larguei o Atacadão Para Virar PJ😨: O Que Ninguém Te Conta'', N''https://i.ytimg.com/vi/DoceBm7HDsQ/mqdefault.jpg'', ''2026-10-25'', 1700, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''ef1b2d50-abbb-5a93-bd1a-e3c3171b609e'', ''ad82b337-58aa-5012-947c-826e24e9dfec'', 3, N''ru8KlNRzxEQ'', N''Pagamento Mínimo: A Armadilha Que Ninguém Explica'', N''https://i.ytimg.com/vi/ru8KlNRzxEQ/mqdefault.jpg'', NULL, 243, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''10a85e1a-81df-505c-a649-90da663fa758'', @c, ''2026-11-20T15:00:00'', 2001, NULL, NULL, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''841a3913-9a2c-5dc8-9c87-9dd72043fd50'', ''10a85e1a-81df-505c-a649-90da663fa758'', 1, N''s2ux_USeo0I'', N''Larguei a CLT Para Fazer Uber: O Que Ninguém Te Conta'', N''https://i.ytimg.com/vi/s2ux_USeo0I/mqdefault.jpg'', ''2026-10-18'', 866000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''63866ae0-2652-5ef1-b4f3-2a6efd201084'', ''10a85e1a-81df-505c-a649-90da663fa758'', 2, N''DoceBm7HDsQ'', N''Larguei o Atacadão Para Virar PJ😨: O Que Ninguém Te Conta'', N''https://i.ytimg.com/vi/DoceBm7HDsQ/mqdefault.jpg'', ''2026-10-25'', 2300, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''045c706a-6184-5072-bd37-88651a06d52c'', ''10a85e1a-81df-505c-a649-90da663fa758'', 3, N''ru8KlNRzxEQ'', N''Pagamento Mínimo: A Armadilha Que Ninguém Explica'', N''https://i.ytimg.com/vi/ru8KlNRzxEQ/mqdefault.jpg'', NULL, 376, SYSUTCDATETIME(), 1);
    -- Lucro Disfarçado (@LucroDisfarcado)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCxZZHrgWhI9OVn_mIkPyMhw'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''4170c17e-d8f0-53c7-85c9-03b56857f61a'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCxZZHrgWhI9OVn_mIkPyMhw'', N''Lucro Disfarçado'', N''@LucroDisfarcado'', N''https://yt3.googleusercontent.com/Kb7IaOETy9cfcd0lmoEHMuqWGV4Vg4d0TSSueFP8mwBzl9uE6E2S7sQ7EF2JWkZ4Eky1aOh44g=s900-c-k-c0x00ffffff-no-rj'', ''2026-10-16'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''70147a1f-8f97-54ce-b00f-49fa22eea393'', @c, ''2026-10-31T15:00:00'', 5830, 15, 15, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''85f6ec67-3bef-550e-80ae-b04353553ecb'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', 1, N''oB7K7X00pG8'', N''Como as Churrascarias Ganham Dinheiro Se Você Come à Vontade?'', N''https://i.ytimg.com/vi/oB7K7X00pG8/mqdefault.jpg'', ''2026-10-18'', 122000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''9ce4fb8d-73f9-5df6-9c45-a567f2b904fb'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', 2, NULL, N''Como os Motéis Ganham Dinheiro? (Não É Com o Quarto)'', NULL, ''2026-10-18'', 48000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''675de129-f6c9-560b-85da-240d80aa4110'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', 3, N''Wg1JCOeBcmI'', N''Como as Empresas de Ônibus Ganham Dinheiro Mesmo Com o Ônibus Vazio'', N''https://i.ytimg.com/vi/Wg1JCOeBcmI/mqdefault.jpg'', ''2026-10-23'', 37000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''c9c9b78e-4acf-5361-a1a8-6afd44479ca5'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', 4, N''_hnHDRrfxEM'', N''Como as Concessionárias Ganham Dinheiro? (Não É Vendendo Carro Zero)'', N''https://i.ytimg.com/vi/_hnHDRrfxEM/mqdefault.jpg'', NULL, 37000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''166b4116-3341-518c-ac86-2bcb9c443127'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', 5, N''xbLJcy8CD8A'', N''Como as Lojas de Carro Usado Ganham Dinheiro? (Não É no Preço do Carro)'', N''https://i.ytimg.com/vi/xbLJcy8CD8A/mqdefault.jpg'', ''2026-10-26'', 675, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''93163294-d82d-5e3a-bc85-dd12d6686116'', @c, ''2026-11-20T15:00:00'', 23100, 33, 33, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''aeeef9f0-eb24-5c06-bc28-e886a9ff885d'', ''93163294-d82d-5e3a-bc85-dd12d6686116'', 1, N''xbLJcy8CD8A'', N''Como as Lojas de Carro Usado Ganham Dinheiro? (Não É no Preço do Carro)'', N''https://i.ytimg.com/vi/xbLJcy8CD8A/mqdefault.jpg'', ''2026-10-26'', 2294772, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''a787fc78-d910-59ab-98aa-2c65abb4273a'', ''93163294-d82d-5e3a-bc85-dd12d6686116'', 2, N''oB7K7X00pG8'', N''Como as Churrascarias Ganham Dinheiro Se Você Come à Vontade?'', N''https://i.ytimg.com/vi/oB7K7X00pG8/mqdefault.jpg'', ''2026-10-18'', 549146, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''dc491843-e50b-59ca-88c4-abeb8a00b92a'', ''93163294-d82d-5e3a-bc85-dd12d6686116'', 3, NULL, N''Como os Motéis Ganham Dinheiro? (Não É Com o Quarto)'', NULL, ''2026-10-18'', 125000, SYSUTCDATETIME(), 1);
    -- Hipoteticamente (@Hipoteticamentee1)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UChon-QejjqORzT5lbsz5C0A'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''d16d8858-c367-5fc2-a03c-82220c3637e8'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UChon-QejjqORzT5lbsz5C0A'', N''Hipoteticamente'', N''@Hipoteticamentee1'', N''https://yt3.googleusercontent.com/_wBHvpLwYZKmjKILQn-MXDtv4uFDiz41akM3mPlyM5CzHhnqIuj07A23dG3NPWoHnoB8diSpk_I=s900-c-k-c0x00ffffff-no-rj'', ''2026-06-12'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', @c, ''2026-10-31T15:00:00'', 8720, 52, 52, 1, N''Também anotado: ""POV: Você Aprendeu a Trabalhar Com Gesso e Transformou Pequenos Serviços em Um Negócio Lucrativo"" com 3,8 mil views (há 8 dias).'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''f775f4fa-eecf-5a43-82d1-ddebe39a4ff9'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', 1, N''klo_o0KzNVE'', N''POV: Você Comprou Um Terreno Barato No Seu Bairro e Transformou em Uma Renda de R$ 20 Mil por Mês'', N''https://i.ytimg.com/vi/klo_o0KzNVE/mqdefault.jpg'', NULL, 183000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''b336b4e9-723f-549a-892a-9c5a34f38dc0'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', 2, N''cxjhVOrA68A'', N''POV: Você Ganhou Um Bilhão na Mega da Virada e Sumiu do Mapa (E Ninguém Pode Saber Que Foi Você)'', N''https://i.ytimg.com/vi/cxjhVOrA68A/mqdefault.jpg'', NULL, 160000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''a5cee5d5-1aed-5607-910e-58e06020eeb7'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', 3, N''NMBQTd7UB_0'', N''POV: Você Largou a CLT e Abriu Sua Própria Assistência Técnica de Computadores'', N''https://i.ytimg.com/vi/NMBQTd7UB_0/mqdefault.jpg'', ''2026-10-27'', 15000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''65b373d4-71c2-5732-8d8e-a0b095c7cd0a'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', 4, N''PBLdM8rEJJg'', N''POV: Você Abriu Um Lojão de 5 Reais no Seu Bairro Depois de Perder o Emprego e Tira 16 Mil Por Mês'', N''https://i.ytimg.com/vi/PBLdM8rEJJg/mqdefault.jpg'', ''2026-10-24'', 12000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''bae109a1-fb3a-5729-a607-a1d943e06e7f'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', 5, N''rp7gOLcdzuA'', N''POV: Você Transformou a Garagem de Casa num Centro de Distribuição da Shopee e Mercado Livre'', N''https://i.ytimg.com/vi/rp7gOLcdzuA/mqdefault.jpg'', ''2026-10-30'', 8700, SYSUTCDATETIME(), 1);
    -- Ally Pelo mundo (@AllyPelomundo)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCNYgif_djw0Ev7p7fWXcUbg'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''abb085df-9929-54cd-acdd-3a12a1b62806'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCNYgif_djw0Ev7p7fWXcUbg'', N''Ally Pelo mundo'', N''@AllyPelomundo'', N''https://yt3.googleusercontent.com/7isRVtik1kv86bkJ7ITwmID2Bv78a0iv0AYxQRlIF4OhRxTMMFbfo4mjALegKLVzM3rtJYJ_7g=s900-c-k-c0x00ffffff-no-rj'', ''2026-05-17'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', @c, ''2026-11-03T15:00:00'', 68, 84, 84, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''f22ff9d8-c529-5a0b-9bd1-c09d7d2c7ae5'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', 1, N''l_QdYV3749c'', N''Conhecendo LIMA em 1 dia: Vale a pena? (Roteiro Completo)'', N''https://i.ytimg.com/vi/l_QdYV3749c/mqdefault.jpg'', NULL, 617, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''9242551d-d605-51c0-b73e-255de4c6cac7'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', 2, N''TRZQmgHk0iA'', N''Lima Peru in 4K - Discover the streets and main tourist attractions'', N''https://i.ytimg.com/vi/TRZQmgHk0iA/mqdefault.jpg'', NULL, 300, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''bc4059f1-aa5c-5dba-9465-2948a5df7d30'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', 3, N''CYLEomXFTE0'', N''DESERTO DO ATACAMA - Uma viagem pelos cenários únicos, Chile - 4K HD'', N''https://i.ytimg.com/vi/CYLEomXFTE0/mqdefault.jpg'', NULL, 257, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''2a05c515-9dbc-5b7f-b472-360994cc7f3f'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', 4, N''5xKb9ioILjY'', N''24 Horas em Cusco: Vale a Pena Tão Pouco Tempo?'', N''https://i.ytimg.com/vi/5xKb9ioILjY/mqdefault.jpg'', ''2026-10-30'', 57, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''826e09f4-b0d8-51e1-a5f7-4fbc522fce9a'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', 5, N''lUyd73ASm0o'', N''Caminhando por Lima voce encontra uma piramida escondida - Huaca Pucllana'', N''https://i.ytimg.com/vi/lUyd73ASm0o/mqdefault.jpg'', ''2026-10-23'', 19, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''7e5068b0-1cba-5cc6-b274-6657f205da9b'', @c, ''2026-11-20T15:00:00'', 84, NULL, NULL, 1, NULL, SYSUTCDATETIME(), 1);
    -- Pedro Pacheco (@PedroFernandez01)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCG3ymY4ziW9GeNHM0RGLqBw'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''643e1e62-c1f9-5808-a313-49c120bd1c8d'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCG3ymY4ziW9GeNHM0RGLqBw'', N''Pedro Pacheco'', N''@PedroFernandez01'', N''https://yt3.googleusercontent.com/wXC9rUWU4Dxv92r6oSZov33UmzE3C78zZaF82-RK9Gg2-Wc6RMaknm19BlcEnM-Am0MDndYVS50=s900-c-k-c0x00ffffff-no-rj'', ''2026-07-15'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''20e92969-2d6a-56ea-ad54-119558bd4cb4'', @c, ''2026-11-05T15:00:00'', 3140, 4, 4, 1, NULL, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''fee1b96e-f147-5bfe-b263-01d85eae8fa9'', ''20e92969-2d6a-56ea-ad54-119558bd4cb4'', 1, N''h7VuDy15wQY'', N''Como é rotina de um Brasileiro no Vietnam - 🇻🇳'', N''https://i.ytimg.com/vi/h7VuDy15wQY/mqdefault.jpg'', NULL, 158000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''0ffbe807-6af6-5c5d-8c97-89dfafde29d3'', ''20e92969-2d6a-56ea-ad54-119558bd4cb4'', 2, N''B6nGgdOYt4c'', N''Por Que Eu Me Mudei Pro Vietnam Aos 23 Anos - 🇻🇳'', N''https://i.ytimg.com/vi/B6nGgdOYt4c/mqdefault.jpg'', ''2026-11-02'', 47000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''b7a8f9ee-fc79-5846-9be1-eb815d64c9db'', ''20e92969-2d6a-56ea-ad54-119558bd4cb4'', 3, N''aTXnJ04-GRg'', N''Bairro Rico vs Pobre em um País Comunista - 🇻🇳'', N''https://i.ytimg.com/vi/aTXnJ04-GRg/mqdefault.jpg'', NULL, 16000, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''1d254a51-3f70-52d2-a35e-72033ba45ef5'', ''20e92969-2d6a-56ea-ad54-119558bd4cb4'', 4, N''BiKYvsrEMwc'', N''Essa é a famosa Cochinchina 🇻🇳 - Primeiras Impressões'', N''https://i.ytimg.com/vi/BiKYvsrEMwc/mqdefault.jpg'', NULL, 8600, SYSUTCDATETIME(), 1);
    -- Vi Viagens (@Viviagens)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCy1AhJirSQ1WZtyBrGYR7fQ'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''c645e833-9f5a-514f-8706-e05fbd26abe5'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCy1AhJirSQ1WZtyBrGYR7fQ'', N''Vi Viagens'', N''@Viviagens'', N''https://yt3.googleusercontent.com/b33GvQAYlurt55x87VcTK64hJ_O3RuJyyYGBwHGADxwwPJq7kqAyWDKyHUh-gBgJ_ntB_dWj=s900-c-k-c0x00ffffff-no-rj'', ''2015-07-21'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''eef66725-a22a-5864-ab53-9e878371b544'', @c, ''2026-11-05T15:00:00'', 617, 62, 62, 1, N''Primeiro vídeo: 17/08/2023 (""Sem Herança, Só Paixão""); último: 30/10/2026. Também anotado: ""CHÁ DA TARDE NA INGLATERRA 🇬🇧 Como economizamos £50 em uma experiência britânica!"" com 97 views (há 22 h). Canal de Vivian e Victor: milhas, mochilão, intercâmbio e planejamento de viagem barata.'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''8706ea9e-c744-5fc4-be41-9e37329631cb'', ''eef66725-a22a-5864-ab53-9e878371b544'', 1, NULL, N''O QUE FAZER EM LONDRES EM 1 DIA? 🇬🇧 Roteiro completo + dicas para gastar pouco!'', NULL, ''2026-10-30'', 613, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''27eaae70-6ba4-5274-b902-a5b8a45ec9ea'', ''eef66725-a22a-5864-ab53-9e878371b544'', 2, N''wIHR5a9eISI'', N''VOEI de AIR FRANCE para PARIS! ✈️ Vale a pena?'', N''https://i.ytimg.com/vi/wIHR5a9eISI/mqdefault.jpg'', NULL, 455, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''9c82642c-0c07-5c7e-809f-8f7c0f2d6ccf'', ''eef66725-a22a-5864-ab53-9e878371b544'', 3, N''kQVAgWAGxOA'', N''UM DIA MÁGICO NA DISNEY DE PARIS! ✨ Nossa aventura entre amigas na Disneyland Paris'', N''https://i.ytimg.com/vi/kQVAgWAGxOA/mqdefault.jpg'', NULL, 339, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''f34b2929-5cd5-5c4d-bfa6-d6c1c6f08f38'', ''eef66725-a22a-5864-ab53-9e878371b544'', 4, N''rmKo1EsP8qY'', N''Sem Herança, Só Paixão: De Sonhadora a Viajante'', N''https://i.ytimg.com/vi/rmKo1EsP8qY/mqdefault.jpg'', ''2023-08-17'', 302, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''1cab3747-807f-5605-a139-30212b609490'', ''eef66725-a22a-5864-ab53-9e878371b544'', 5, NULL, N''Como é VOAR com a Air France de PARIS a LONDRES? ✈️ Classe ECONÔMICA + sala VIP'', NULL, ''2026-10-24'', 206, SYSUTCDATETIME(), 1);
    -- Meia-Lua FC (@meialua_fc)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UC9kbIOX6psxNAwUujnZzhiA'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''d7fbc604-b2ae-5c59-89a1-350b30b3b86d'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UC9kbIOX6psxNAwUujnZzhiA'', N''Meia-Lua FC'', N''@meialua_fc'', N''https://yt3.googleusercontent.com/IoM7PX1T55BsRRcVY-9yzMBWUUOTPuiJTrjoMTw03WILhwzWsUkLqh2QbJyPIaq_2a4jGYR5=s900-c-k-c0x00ffffff-no-rj'', ''2026-11-05'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''fab59020-8943-58bc-90e0-99b4ba6bd0b9'', @c, ''2026-11-10T15:00:00'', 395, 4, 4, 1, N''Visualizações totais do canal anotadas: 19.370. Canal sobre as histórias, o dinheiro e a cultura por trás do futebol.'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''d505f29c-ddb4-59b8-b792-830df7c4ff8e'', ''fab59020-8943-58bc-90e0-99b4ba6bd0b9'', 1, N''yqqVsEbggpY'', N''A Copa tão chata que mudou o futebol'', N''https://i.ytimg.com/vi/yqqVsEbggpY/mqdefault.jpg'', ''2026-11-08'', 46005, SYSUTCDATETIME(), 1);
    -- Cesar Garcia Trip (@CesarGarciaTrip)
    SET @c = NULL;
    SELECT TOP 1 @c = Id FROM YoutubeCanalPublico WHERE UsuarioId = @u AND CanalId = ''UCTqbGnKz-7oblaLwDrSLZdw'' AND Ativo = 1;
    IF @c IS NULL
    BEGIN
        SET @c = ''01b80eea-9881-522e-9ce1-1cc44e120b51'';
        INSERT INTO YoutubeCanalPublico (Id, UsuarioId, CanalId, Titulo, Handle, Thumbnail, DtCriacaoCanal, DtCriacao, Ativo) VALUES (@c, @u, ''UCTqbGnKz-7oblaLwDrSLZdw'', N''Cesar Garcia Trip'', N''@CesarGarciaTrip'', N''https://yt3.googleusercontent.com/Z5UYOx0E6jXffdT7yERYm8ZgoFAnsQMYWY28oqdHEesMwY7Bm86oBCCvW00RajHyN1w1O7gA_A=s900-c-k-c0x00ffffff-no-rj'', ''2026-07-01'', SYSUTCDATETIME(), 1);
    END
    INSERT INTO YoutubeCanalPublicoColeta (Id, YoutubeCanalPublicoId, DtColeta, Inscritos, VideosPublicados, TotalVideos, Manual, Observacao, DtCriacao, Ativo) VALUES (''de32cdb3-500c-51c0-8c33-85868bde0237'', @c, ''2026-11-20T15:00:00'', 29, 9, 9, 1, N''Só shorts. Visualizações totais do canal: 8.669. Conteúdo de viagens (14 países), aberto a parcerias com marcas.'', SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''59035787-ddd8-5d74-9801-2f549cf43adc'', ''de32cdb3-500c-51c0-8c33-85868bde0237'', 1, N''KscHz79Bly8'', N''Quanto custa andar de Maria Fumaça em Tiradentes - MG'', N''https://i.ytimg.com/vi/KscHz79Bly8/mqdefault.jpg'', ''2026-11-16'', 2900, SYSUTCDATETIME(), 1);
    INSERT INTO YoutubeCanalPublicoTopVideo (Id, YoutubeCanalPublicoColetaId, Posicao, VideoId, Titulo, Thumbnail, DtPublicacao, Visualizacoes, DtCriacao, Ativo) VALUES (''a522e22a-841d-5c86-80e8-0210e233773f'', ''de32cdb3-500c-51c0-8c33-85868bde0237'', 2, N''GMta3mhFmtE'', N''Lagoa dos Tambaquis - SE . O que fazer em Aracaju, nadar com peixes'', N''https://i.ytimg.com/vi/GMta3mhFmtE/mqdefault.jpg'', ''2026-11-19'', 1900, SYSUTCDATETIME(), 1);
END
')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"EXEC(N'
DELETE FROM YoutubeCanalPublicoColeta WHERE Id IN (''f807e18c-4af7-57f0-b1e8-f158b9373fc1'', ''7a1eb71b-b4ef-5f7d-8d08-4556e221548e'', ''527bbe62-826f-5940-9a27-cafd338d98eb'', ''c5d4951e-39f2-5964-83a8-f8e1591bbca1'', ''3ef7c836-84a5-5ab1-8939-cc1d4ba1910d'', ''ad82b337-58aa-5012-947c-826e24e9dfec'', ''10a85e1a-81df-505c-a649-90da663fa758'', ''70147a1f-8f97-54ce-b00f-49fa22eea393'', ''93163294-d82d-5e3a-bc85-dd12d6686116'', ''14ce73f2-d87c-50f8-b2b5-2ac28b18b519'', ''b3aea180-7b0f-5a8e-9a8f-8703e0166d6c'', ''7e5068b0-1cba-5cc6-b274-6657f205da9b'', ''20e92969-2d6a-56ea-ad54-119558bd4cb4'', ''eef66725-a22a-5864-ab53-9e878371b544'', ''fab59020-8943-58bc-90e0-99b4ba6bd0b9'', ''de32cdb3-500c-51c0-8c33-85868bde0237'');
DELETE FROM YoutubeCanalPublico WHERE Id IN (''8a7b0dc4-ede4-548c-8e75-866ab90da55c'', ''54b683bd-c251-5701-a593-58d76bee54e3'', ''4170c17e-d8f0-53c7-85c9-03b56857f61a'', ''d16d8858-c367-5fc2-a03c-82220c3637e8'', ''abb085df-9929-54cd-acdd-3a12a1b62806'', ''643e1e62-c1f9-5808-a313-49c120bd1c8d'', ''c645e833-9f5a-514f-8706-e05fbd26abe5'', ''d7fbc604-b2ae-5c59-89a1-350b30b3b86d'', ''01b80eea-9881-522e-9ce1-1cc44e120b51'') AND NOT EXISTS (SELECT 1 FROM YoutubeCanalPublicoColeta k WHERE k.YoutubeCanalPublicoId = YoutubeCanalPublico.Id);
')");

            migrationBuilder.DropColumn(
                name: "Manual",
                table: "YoutubeCanalPublicoColeta");

            migrationBuilder.DropColumn(
                name: "Observacao",
                table: "YoutubeCanalPublicoColeta");

            migrationBuilder.AlterColumn<string>(
                name: "VideoId",
                table: "YoutubeCanalPublicoTopVideo",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "VideosPublicados",
                table: "YoutubeCanalPublicoColeta",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TotalVideos",
                table: "YoutubeCanalPublicoColeta",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
