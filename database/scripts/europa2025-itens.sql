/* =============================================================================
   Europa 2025: itens comprados (a partir dos PDFs em E:\cultiva\Europa2025Docs)
   Projeto: "Europa 2025"  Id: BC3CA93C-F3D2-4AA7-8DB0-4365B411E060

   - Insere 29 itens como COMPRADOS (25 com valor do documento + 4 sem preço no PDF).
   - Itens já existentes no projeto com a mesma descrição são pulados (pode rodar de novo).
   - Tudo numa transação: se der erro, nada é gravado.

   ANTES DE RODAR, confira a seção 1:
     * Valores que não constam nos PDFs: preencha as variáveis @Valor... (ou deixe NULL
       para não inserir o item agora).
     * Câmbio usado para congelar o valor em reais (EUR e GBP):
         - se você informar @TaxaEUR / @TaxaGBP, elas são usadas e gravadas também como
           cotação fixa da viagem (tabela ViagemCotacaoFixa, se ela já existir no banco);
         - se deixar NULL, usa a cotação fixa da viagem, se houver; senão, a última
           cotação registrada da moeda.

   Rodar no SSMS ou: sqlcmd -S <servidor> -d <banco> -E -f 65001 -i europa2025-itens.sql
   ============================================================================= */

SET NOCOUNT ON;
SET XACT_ABORT ON;

-- =============================================================================
-- 1. PARÂMETROS
-- =============================================================================
DECLARE @ProjetoId uniqueidentifier = 'BC3CA93C-F3D2-4AA7-8DB0-4365B411E060';

-- Câmbio (quantos reais valia 1 unidade). NULL = cotação fixa da viagem ou última cotação.
DECLARE @TaxaEUR decimal(18,6) = NULL;   -- ex.: 6.20
DECLARE @TaxaGBP decimal(18,6) = NULL;   -- ex.: 7.10

-- Valores que NÃO aparecem nos PDFs (NULL = item não é inserido agora)
DECLARE @ValorHolaBarcelona     decimal(18,2) = NULL;  -- EUR: Hola Barcelona Travel Card 48h
DECLARE @ValorHarryPotter       decimal(18,2) = NULL;  -- GBP: Warner Bros. Studio Tour (Harry Potter)
DECLARE @ValorLondresLiverpool  decimal(18,2) = NULL;  -- GBP: ônibus National Express Londres -> Liverpool
DECLARE @ValorTitanicBelfast    decimal(18,2) = NULL;  -- GBP: Titanic Belfast

-- Ids dos catálogos (scripts/catalogos-viagem.sql)
DECLARE @BRL int = 1, @EUR int = 3, @GBP int = 4;
DECLARE @CatTransporte int = 1, @CatHospedagem int = 2, @CatPasseios int = 4, @CatSeguro int = 5;
DECLARE @Aviao int = 1, @Trem int = 2, @Onibus int = 3, @Barco int = 5;

-- =============================================================================
-- 2. CONFERÊNCIAS E CÂMBIO
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM ViagemProjeto WHERE Id = @ProjetoId AND Ativo = 1)
    THROW 50001, 'Projeto Europa 2025 não encontrado (ou excluído).', 1;

DECLARE @TemCotacaoFixa bit = CASE WHEN OBJECT_ID('dbo.ViagemCotacaoFixa') IS NULL THEN 0 ELSE 1 END;
DECLARE @FixaEUR decimal(18,6), @FixaGBP decimal(18,6);

IF @TemCotacaoFixa = 1
BEGIN
    -- SQL dinâmico: a tabela só existe depois da migration ViagemCotacaoFixa
    EXEC sp_executesql
        N'SELECT @e = MAX(CASE WHEN MoedaId = @eur THEN Taxa END),
                 @g = MAX(CASE WHEN MoedaId = @gbp THEN Taxa END)
          FROM ViagemCotacaoFixa WHERE ViagemProjetoId = @p',
        N'@p uniqueidentifier, @eur int, @gbp int, @e decimal(18,6) OUTPUT, @g decimal(18,6) OUTPUT',
        @p = @ProjetoId, @eur = @EUR, @gbp = @GBP, @e = @FixaEUR OUTPUT, @g = @FixaGBP OUTPUT;
END

DECLARE @UsarEUR decimal(18,6) = COALESCE(@TaxaEUR, @FixaEUR,
    (SELECT TOP 1 Taxa FROM CotacaoMoeda WHERE MoedaId = @EUR ORDER BY DataHoraRegistro DESC));
DECLARE @UsarGBP decimal(18,6) = COALESCE(@TaxaGBP, @FixaGBP,
    (SELECT TOP 1 Taxa FROM CotacaoMoeda WHERE MoedaId = @GBP ORDER BY DataHoraRegistro DESC));

IF @UsarEUR IS NULL THROW 50002, 'Sem câmbio para EUR: informe @TaxaEUR.', 1;
IF @UsarGBP IS NULL THROW 50003, 'Sem câmbio para GBP: informe @TaxaGBP.', 1;

PRINT CONCAT('Câmbio usado: 1 EUR = R$ ', @UsarEUR, ' | 1 GBP = R$ ', @UsarGBP);

-- =============================================================================
-- 3. ITENS (um por documento)
--    Datas com o fuso local: Brasil -03:00, Espanha/França +01:00, Reino Unido/Irlanda +00:00
-- =============================================================================
DECLARE @Itens TABLE (
    Ordem            int,
    Descricao        nvarchar(300),
    CategoriaId      int,
    MoedaId          int,
    Valor            decimal(18,2) NULL,
    DataCompra       datetimeoffset NULL,
    Observacoes      nvarchar(1000) NULL,
    -- Transporte
    TipoTransporteId int NULL,
    Origem           nvarchar(150) NULL,
    Destino          nvarchar(150) NULL,
    Saida            datetimeoffset NULL,
    Chegada          datetimeoffset NULL,
    Minutos          int NULL,
    -- Hospedagem
    NomeLocal        nvarchar(200) NULL,
    Endereco         nvarchar(400) NULL,
    CheckIn          datetimeoffset NULL,
    CheckOut         datetimeoffset NULL
);

INSERT INTO @Itens (Ordem, Descricao, CategoriaId, MoedaId, Valor, DataCompra, Observacoes,
                    TipoTransporteId, Origem, Destino, Saida, Chegada, Minutos,
                    NomeLocal, Endereco, CheckIn, CheckOut)
VALUES
-- 000SeguroViagem.pdf
(1,  N'Seguro viagem Generali (MTA 60)', @CatSeguro, @BRL, 69.47, '2025-10-01T15:10:46-03:00',
     N'Bilhete 716922801002996568. Vigência 03/11 a 29/11/2025. Prêmio R$ 69,21 + IOF R$ 0,26.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 01JAIMEMRJUNIOR 03NOV SAO LIS.pdf
(2,  N'Voo TAP São Paulo ⇄ Madrid (ida e volta via Lisboa)', @CatTransporte, @BRL, 3126.36, '2025-09-19T12:00:00-03:00',
     N'Reserva Z5RVGE, bilhete 047 2520785210. Ida TP84 + TP1020 (03/11). Volta 29/11: TP1011 MAD 10:20 > LIS, TP89 LIS 12:05 > GRU 19:30. Emitido com milhas (AWARD); valor total do bilhete.',
     @Aviao, N'São Paulo (GRU)', N'Madrid (MAD)', '2025-11-03T01:35:00-03:00', '2025-11-03T20:20:00+01:00', 885,
     NULL, NULL, NULL, NULL),

-- 02.1ReservaMadrid.pdf
(3,  N'Hostel 2060 The Newton - Madrid', @CatHospedagem, @EUR, 43.92, '2025-09-20T07:03:00+01:00',
     N'Booking 6112.753.617 (PIN 8649). Cama em dormitório misto de 8. Não reembolsável.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'2060 The Newton Hostel', N'Calle de la Cabeza 11, Centro, 28012 Madri, Espanha', '2025-11-03T15:00:00+01:00', '2025-11-05T11:00:00+01:00'),

-- 02.2IngressoSantiagoBernabeu.pdf
(4,  N'Tour Estádio Santiago Bernabéu (Classic Tour)', @CatPasseios, @EUR, 35.00, NULL,
     N'04/11/2025 10:00. Ref. R: 87397619 T: 262164175. Av. Concha Espina 1.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 02.3IngressoPalacioReal.pdf
(5,  N'Palácio Real de Madrid + audioguia', @CatPasseios, @EUR, 19.77, NULL,
     N'04/11/2025 14:00. Pedido R89275568 (Fever). Ingresso € 14,00 + taxa € 0,77 + audioguia € 5,00.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 02.4IngressoAtleticoChampions.pdf
(6,  N'Jogo Atlético de Madrid x Union SG (Champions League)', @CatPasseios, @EUR, 52.00, NULL,
     N'04/11/2025 21:00, Jornada 04. Lateral Oeste Grada Alta, setor 506, fila 19, assento 9. € 50 + € 2 de gestão. Código FXWD2HJM6K54.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 02.5IngressoFreeTourMadrid.pdf
(7,  N'Free tour por Madrid (português)', @CatPasseios, @EUR, 0.00, NULL,
     N'05/11/2025 11:00, Plaza Puerta del Sol. Civitatis A34138613 (Xtreme Tours). Gorjeta sugerida € 10-15 no final.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 03.1PassagemMadridBarcelona.pdf
(8,  N'Trem OUIGO Madrid → Barcelona', @CatTransporte, @EUR, 42.00, NULL,
     N'Localizador MLTTX4, bilhete 245204282761. Trem 06571, carro 1, assento 22A (XL). Atocha > Sants.',
     @Trem, N'Madrid (Atocha)', N'Barcelona (Sants)', '2025-11-05T17:17:00+01:00', '2025-11-05T19:54:00+01:00', 157,
     NULL, NULL, NULL, NULL),

-- 03.2ReservaBarcelona.pdf
(9,  N'Ten To Go Hostel - Barcelona', @CatHospedagem, @EUR, 46.19, NULL,
     N'Booking 5165.121.956 (PIN 7995). € 35,19 + imposto municipal.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'Ten To Go Hostel', N'43 Carrer de Valladolid, Sants-Montjuïc, 08014 Barcelona, Espanha', '2025-11-05T17:00:00+01:00', '2025-11-07T10:00:00+01:00'),

-- 000VisiteBarcelona.pdf (sem preço no PDF)
(10, N'Hola Barcelona Travel Card 48h', @CatTransporte, @EUR, @ValorHolaBarcelona, NULL,
     N'Transporte público ilimitado por 48h (metrô, ônibus, trem zona 1), inclui ida e volta do aeroporto.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 03.3IngressoFreeTourBarcelona.pdf
(11, N'Free tour por Barcelona (português)', @CatPasseios, @EUR, 0.00, NULL,
     N'06/11/2025 11:00, Font de Canaletes (Les Rambles). Civitatis A34162573 (Discoverers Europa). Gorjeta no final.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 03.4IngressoCampNou.pdf
(12, N'Barça Immersive Tour (Museu do Barcelona)', @CatPasseios, @EUR, 28.00, '2025-09-26T18:36:00+01:00',
     N'06/11/2025 15:00. Basic Tour + audioguia. Ref. 102509260770 (inclui taxa ambiental € 0,55).',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 04.1PassagemBarcelonaLyon.pdf
(13, N'Ônibus FlixBus Barcelona → Lyon', @CatTransporte, @BRL, 239.98, NULL,
     N'Reserva 329 216 7890. Rota N788. Sants > Lyon Perrache (Galerie D).',
     @Onibus, N'Barcelona (Sants)', N'Lyon (Perrache)', '2025-11-07T21:15:00+01:00', '2025-11-08T06:15:00+01:00', 540,
     NULL, NULL, NULL, NULL),

-- 04.2ReservaLyon.pdf
(14, N'SLO Hostel Lyon Saxe', @CatHospedagem, @EUR, 34.61, NULL,
     N'Booking 5966.301.450 (PIN 8013). Beliche em dormitório misto de 6. Inclui taxa municipal.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'SLO Hostel Lyon Saxe', N'5 Rue Bonnefoi, 3º arr., 69003 Lyon, França', '2025-11-08T15:00:00+01:00', '2025-11-09T11:00:00+01:00'),

-- 04.3IngressoFreeTourLyon.pdf
(15, N'Free tour por Lyon (espanhol)', @CatPasseios, @EUR, 0.00, NULL,
     N'08/11/2025 10:00, saída do metrô Vieux Lyon. Civitatis A34228302 (Dassah Tours). Gorjeta no final.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 04.3LyonCard.pdf
(16, N'Lyon City Card 48h', @CatPasseios, @EUR, 41.90, '2025-10-13T17:27:00+01:00',
     N'Pedido 2000014429 (Lyon Tourist Office). € 44,00 - desconto web € 2,10. Inclui transporte. Retirada na loja.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 05.1PassagemLyonParis.pdf
(17, N'Ônibus FlixBus Lyon → Paris', @CatTransporte, @BRL, 149.98, NULL,
     N'Reserva 329 222 3173. Rota N709, assento 8C. Perrache > Paris Bercy Seine.',
     @Onibus, N'Lyon (Perrache)', N'Paris (Bercy Seine)', '2025-11-10T00:15:00+01:00', '2025-11-10T06:00:00+01:00', 345,
     NULL, NULL, NULL, NULL),

-- 05.2ReservaParis.pdf
(18, N'The People - Paris Bercy', @CatHospedagem, @EUR, 113.39, NULL,
     N'Booking 6352.911.076 (PIN 1223). € 105,59 + taxa municipal.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'The People - Paris Bercy', N'28 Boulevard de Reuilly, 12º arr., 75012 Paris, França', '2025-11-10T15:00:00+01:00', '2025-11-13T10:30:00+01:00'),

-- 06.1PassagemParisLondres.pdf
(19, N'Ônibus FlixBus Paris → Londres', @CatTransporte, @BRL, 174.98, NULL,
     N'Reserva 329 246 0137. Rota N700, assento 10C. Bercy Seine > London Victoria Coach Station. Exige ETA para o Reino Unido.',
     @Onibus, N'Paris (Bercy Seine)', N'Londres (Victoria Coach Station)', '2025-11-13T21:00:00+01:00', '2025-11-14T05:25:00+00:00', 565,
     NULL, NULL, NULL, NULL),

-- 06.2ReservaLondres.pdf
(20, N'YHA London Earl''s Court', @CatHospedagem, @GBP, 135.00, NULL,
     N'Booking 6608.383.652 (PIN 8783). 6 noites, cama em dormitório. Inclui VAT.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'YHA London Earl''s Court', N'38 Bolton Gardens, Kensington and Chelsea, London SW5 0AQ, Reino Unido', '2025-11-14T15:00:00+00:00', '2025-11-20T10:00:00+00:00'),

-- 06.3HarryPotterStudios.pdf (sem preço no PDF)
(21, N'Warner Bros. Studio Tour - The Making of Harry Potter', @CatPasseios, @GBP, @ValorHarryPotter, NULL,
     N'17/11/2025 18:00. Booking 6933421. Inclui guia digital.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 06.4FreeTourFantasmas.pdf
(22, N'Free tour dos fantasmas, demônios e assassinatos (Londres)', @CatPasseios, @EUR, 0.00, NULL,
     N'14/11/2025 19:00, Cleopatra''s Needle (metrô Embankment). Civitatis A34541698 (London With a Local). Gorjeta no final.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 06.5DeVoltaParaFuturo.pdf
(23, N'Musical Back to the Future (De Volta para o Futuro)', @CatPasseios, @GBP, 45.00, NULL,
     N'19/11/2025 19:30, Adelphi Theatre (Strand). Dress Circle M18. Pedido APH62288.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 07.1PassagemLondresLiverpool.pdf (sem preço no PDF)
(24, N'Ônibus National Express Londres → Liverpool', @CatTransporte, @GBP, @ValorLondresLiverpool, NULL,
     N'Bilhete EUUMRU76. Serviço NX 421, assento 3D. Victoria Coach Station > Liverpool One Bus Station.',
     @Onibus, N'Londres (Victoria Coach Station)', N'Liverpool (Liverpool One)', '2025-11-21T02:00:00+00:00', '2025-11-21T08:35:00+00:00', 395,
     NULL, NULL, NULL, NULL),

-- 08.1PassagemLiverpoolBelfast.pdf
(25, N'Ferry Stena Line Liverpool → Belfast', @CatTransporte, @EUR, 44.00, NULL,
     N'Reserva Omio 96117964. Navio Stena Embla, tarifa econômica. Birkenhead > Port of Belfast.',
     @Barco, N'Liverpool (Birkenhead)', N'Belfast (porto)', '2025-11-21T22:30:00+00:00', '2025-11-22T06:30:00+00:00', 480,
     NULL, NULL, NULL, NULL),

-- 08.2IngressoTitanicBelfast.pdf (sem preço no PDF)
(26, N'Titanic Belfast (Titanic Experience)', @CatPasseios, @GBP, @ValorTitanicBelfast, NULL,
     N'22/11/2025 10:00. Booking 6XCCHPC3.',
     NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),

-- 09.1PassagemBelfastDublin.pdf
(27, N'Ônibus Dublin Express Belfast → Aeroporto de Dublin', @CatTransporte, @EUR, 9.50, '2025-09-30T12:00:00+00:00',
     N'Bilhete PTRGS390. Linha 785, tarifa Standard. Belfast Grand Central > Dublin Airport T1.',
     @Onibus, N'Belfast (Grand Central)', N'Dublin (Aeroporto T1)', '2025-11-22T15:50:00+00:00', NULL, NULL,
     NULL, NULL, NULL, NULL),

-- 10.1PassagemDublinMadrid.pdf
(28, N'Voo Ryanair Dublin → Madrid', @CatTransporte, @EUR, 44.44, '2025-10-01T16:24:00+01:00',
     N'Reserva Z2IRFA, voo FR495. Tarifa básica € 28,99 + mala despachada 10 kg € 14,49 + taxa de pagamento € 0,96.',
     @Aviao, N'Dublin (DUB)', N'Madrid (MAD)', '2025-11-28T13:30:00+00:00', '2025-11-28T17:05:00+01:00', 155,
     NULL, NULL, NULL, NULL),

-- 10.2ReservaMadridP2.pdf
(29, N'Hostel 2060 The Newton - Madrid (volta)', @CatHospedagem, @EUR, 38.43, NULL,
     N'Booking 6654.568.419 (PIN 8543). Cama em dormitório misto de 12.',
     NULL, NULL, NULL, NULL, NULL, NULL,
     N'2060 The Newton Hostel', N'Calle de la Cabeza 11, Centro, 28012 Madri, Espanha', '2025-11-28T15:00:00+01:00', '2025-11-29T11:00:00+01:00');

-- =============================================================================
-- 4. GRAVAÇÃO
-- =============================================================================
BEGIN TRANSACTION;

-- Sem valor (preço não consta no PDF e a variável ficou NULL): fica de fora por enquanto
DECLARE @SemValor nvarchar(max) = (SELECT STRING_AGG(Descricao, N'; ') FROM @Itens WHERE Valor IS NULL);
IF @SemValor IS NOT NULL PRINT CONCAT(N'Sem valor, não inseridos: ', @SemValor);

-- Já cadastrados no projeto (mesma descrição): pula
DECLARE @Existentes nvarchar(max) = (
    SELECT STRING_AGG(i.Descricao, N'; ') FROM @Itens i
    WHERE EXISTS (SELECT 1 FROM ViagemItem v
                  WHERE v.ViagemProjetoId = @ProjetoId AND v.Ativo = 1 AND v.Descricao = i.Descricao));
IF @Existentes IS NOT NULL PRINT CONCAT(N'Já existiam, pulados: ', @Existentes);

DECLARE @Novos TABLE (Ordem int, Id uniqueidentifier);
INSERT INTO @Novos (Ordem, Id)
SELECT i.Ordem, NEWID()
FROM @Itens i
WHERE i.Valor IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ViagemItem v
                  WHERE v.ViagemProjetoId = @ProjetoId AND v.Ativo = 1 AND v.Descricao = i.Descricao);

INSERT INTO ViagemItem (Id, ViagemProjetoId, ViagemCidadeId, ViagemCategoriaId, Descricao, ValorOriginal, MoedaId,
                        Comprado, DataCompra, CotacaoCongeladaId, ValorBrlCongelado, Observacoes, Link,
                        DtCriacao, DtAtualizacao, Ativo)
SELECT n.Id, @ProjetoId, NULL, i.CategoriaId, i.Descricao, i.Valor, i.MoedaId,
       1, i.DataCompra, NULL,
       CASE i.MoedaId
            WHEN @BRL THEN i.Valor
            WHEN @EUR THEN ROUND(i.Valor * @UsarEUR, 2)
            WHEN @GBP THEN ROUND(i.Valor * @UsarGBP, 2)
       END,
       i.Observacoes, NULL,
       SYSUTCDATETIME(), NULL, 1
FROM @Itens i
JOIN @Novos n ON n.Ordem = i.Ordem;

INSERT INTO ViagemItemTransporte (ViagemItemId, TipoTransporteId, Origem, Destino, DataHoraSaida, DataHoraChegada, TempoViagemMinutos)
SELECT n.Id, i.TipoTransporteId, i.Origem, i.Destino, i.Saida, i.Chegada, i.Minutos
FROM @Itens i
JOIN @Novos n ON n.Ordem = i.Ordem
WHERE i.TipoTransporteId IS NOT NULL;

INSERT INTO ViagemItemHospedagem (ViagemItemId, NomeLocal, Endereco, LinkReserva, CheckIn, CheckOut)
SELECT n.Id, i.NomeLocal, i.Endereco, NULL, i.CheckIn, i.CheckOut
FROM @Itens i
JOIN @Novos n ON n.Ordem = i.Ordem
WHERE i.NomeLocal IS NOT NULL;

-- Câmbio informado à mão: grava também como cotação fixa da viagem (se a tabela existir)
IF @TemCotacaoFixa = 1 AND (@TaxaEUR IS NOT NULL OR @TaxaGBP IS NOT NULL)
BEGIN
    EXEC sp_executesql N'
        MERGE ViagemCotacaoFixa AS alvo
        USING (SELECT MoedaId, Taxa FROM (VALUES (@eur, @te), (@gbp, @tg)) v(MoedaId, Taxa) WHERE Taxa IS NOT NULL) AS origem
           ON alvo.ViagemProjetoId = @p AND alvo.MoedaId = origem.MoedaId
        WHEN MATCHED THEN UPDATE SET Taxa = origem.Taxa
        WHEN NOT MATCHED THEN INSERT (Id, ViagemProjetoId, MoedaId, Taxa) VALUES (NEWID(), @p, origem.MoedaId, origem.Taxa);',
        N'@p uniqueidentifier, @eur int, @gbp int, @te decimal(18,6), @tg decimal(18,6)',
        @p = @ProjetoId, @eur = @EUR, @gbp = @GBP, @te = @TaxaEUR, @tg = @TaxaGBP;
END

COMMIT TRANSACTION;

-- =============================================================================
-- 5. CONFERÊNCIA
-- =============================================================================
DECLARE @QtdInseridos int = (SELECT COUNT(*) FROM @Novos);
PRINT CONCAT(N'Itens inseridos: ', @QtdInseridos);

SELECT c.Nome AS Categoria, i.Descricao, m.Codigo AS Moeda, i.ValorOriginal, i.ValorBrlCongelado
FROM ViagemItem i
JOIN ViagemCategoria c ON c.Id = i.ViagemCategoriaId
JOIN Moeda m ON m.Id = i.MoedaId
WHERE i.ViagemProjetoId = @ProjetoId AND i.Ativo = 1
ORDER BY c.Ordem, i.Descricao;

SELECT c.Nome AS Categoria, COUNT(*) AS Itens, SUM(i.ValorBrlCongelado) AS TotalBrl
FROM ViagemItem i
JOIN ViagemCategoria c ON c.Id = i.ViagemCategoriaId
WHERE i.ViagemProjetoId = @ProjetoId AND i.Ativo = 1
GROUP BY c.Nome, c.Ordem
ORDER BY c.Ordem;
