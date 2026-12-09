/* =============================================================================
   Europa 2025: roteiro (cidades) montado a partir dos PDFs em E:\cultiva\Europa2025Docs
   Projeto: "Europa 2025"  Id: BC3CA93C-F3D2-4AA7-8DB0-4365B411E060

   - Insere as 9 paradas do roteiro (tabela ViagemCidade), na ordem da viagem.
   - A data final de cada cidade é o dia em que você saiu dela (igual à data
     inicial da próxima), como a tela sugere ao cadastrar.
   - Liga à cidade os itens criados pelo script europa2025-itens.sql que ainda
     estão como "Viagem toda". Voo TAP e seguro continuam como viagem toda.
   - Pode rodar de novo: cidade que já existe no projeto (mesma cidade e data
     inicial) é pulada, e item que já tem cidade não é alterado.
   - Tudo numa transação: se der erro, nada é gravado.

   Rodar no SSMS ou: sqlcmd -S <servidor> -d <banco> -E -f 65001 -i europa2025-roteiro.sql
   ============================================================================= */

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ProjetoId uniqueidentifier = 'BC3CA93C-F3D2-4AA7-8DB0-4365B411E060';

IF NOT EXISTS (SELECT 1 FROM ViagemProjeto WHERE Id = @ProjetoId AND Ativo = 1)
    THROW 50001, 'Projeto Europa 2025 não encontrado (ou excluído).', 1;

-- =============================================================================
-- 1. ROTEIRO
-- =============================================================================
DECLARE @Cidades TABLE (
    Ordem      int,
    Pais       nvarchar(100),
    Cidade     nvarchar(150),
    DataInicio date,
    DataFim    date,
    Id         uniqueidentifier NULL
);

INSERT INTO @Cidades (Ordem, Pais, Cidade, DataInicio, DataFim) VALUES
-- Chegada 03/11 20:20 (TAP via Lisboa); hostel 03 a 05/11; trem OUIGO 05/11 17:17
(1, N'Espanha',     N'Madri',      '2025-11-03', '2025-11-05'),
-- Chega 05/11 19:54; hostel 05 a 07/11; FlixBus 07/11 21:15
(2, N'Espanha',     N'Barcelona',  '2025-11-05', '2025-11-07'),
-- Chega 08/11 06:15; hostel 08 a 09/11; FlixBus 10/11 00:15
(3, N'França',      N'Lyon',       '2025-11-08', '2025-11-10'),
-- Chega 10/11 06:00; hostel 10 a 13/11; FlixBus 13/11 21:00
(4, N'França',      N'Paris',      '2025-11-10', '2025-11-13'),
-- Chega 14/11 05:25; hostel 14 a 20/11; National Express 21/11 02:00
(5, N'Reino Unido', N'Londres',    '2025-11-14', '2025-11-21'),
-- Chega 21/11 08:35; ferry Stena Line 21/11 22:30
(6, N'Reino Unido', N'Liverpool',  '2025-11-21', '2025-11-21'),
-- Chega 22/11 06:30; Titanic 10:00; Dublin Express 22/11 15:50
(7, N'Reino Unido', N'Belfast',    '2025-11-22', '2025-11-22'),
-- 22 a 28/11 na casa da prima; Ryanair 28/11 13:30
(8, N'Irlanda',     N'Dublin',     '2025-11-22', '2025-11-28'),
-- Chega 28/11 17:05; hostel 28 a 29/11; volta TAP 29/11 10:20
(9, N'Espanha',     N'Madri',      '2025-11-28', '2025-11-29');

BEGIN TRANSACTION;

-- Reaproveita a cidade se ela já estiver no roteiro (mesma cidade e data inicial)
UPDATE c SET Id = v.Id
FROM @Cidades c
JOIN ViagemCidade v ON v.ViagemProjetoId = @ProjetoId AND v.Ativo = 1
                   AND v.Cidade = c.Cidade AND v.DataInicio = c.DataInicio;

DECLARE @JaExistiam int = (SELECT COUNT(*) FROM @Cidades WHERE Id IS NOT NULL);
IF @JaExistiam > 0 PRINT CONCAT(N'Cidades que já existiam (puladas): ', @JaExistiam);

-- As novas ganham Id aqui; as que já existiam ficaram com o Id do banco
UPDATE @Cidades SET Id = NEWID() WHERE Id IS NULL;

INSERT INTO ViagemCidade (Id, ViagemProjetoId, Pais, Cidade, DataInicio, DataFim, Ordem, DtCriacao, DtAtualizacao, Ativo)
SELECT c.Id, @ProjetoId, c.Pais, c.Cidade, c.DataInicio, c.DataFim, c.Ordem, SYSUTCDATETIME(), NULL, 1
FROM @Cidades c
WHERE NOT EXISTS (SELECT 1 FROM ViagemCidade v WHERE v.Id = c.Id);

DECLARE @CidadesInseridas int = @@ROWCOUNT;
PRINT CONCAT(N'Cidades inseridas: ', @CidadesInseridas);

-- =============================================================================
-- 2. LIGA OS ITENS À CIDADE (só os que estão como "Viagem toda")
--    Transporte fica na cidade de onde parte.
-- =============================================================================
DECLARE @ItemCidade TABLE (Descricao nvarchar(300), Ordem int);
INSERT INTO @ItemCidade (Descricao, Ordem) VALUES
(N'Hostel 2060 The Newton - Madrid', 1),
(N'Tour Estádio Santiago Bernabéu (Classic Tour)', 1),
(N'Palácio Real de Madrid + audioguia', 1),
(N'Jogo Atlético de Madrid x Union SG (Champions League)', 1),
(N'Free tour por Madrid (português)', 1),
(N'Trem OUIGO Madrid → Barcelona', 1),
(N'Ten To Go Hostel - Barcelona', 2),
(N'Hola Barcelona Travel Card 48h', 2),
(N'Free tour por Barcelona (português)', 2),
(N'Barça Immersive Tour (Museu do Barcelona)', 2),
(N'Ônibus FlixBus Barcelona → Lyon', 2),
(N'SLO Hostel Lyon Saxe', 3),
(N'Free tour por Lyon (espanhol)', 3),
(N'Lyon City Card 48h', 3),
(N'Ônibus FlixBus Lyon → Paris', 3),
(N'The People - Paris Bercy', 4),
(N'Ônibus FlixBus Paris → Londres', 4),
(N'YHA London Earl''s Court', 5),
(N'Warner Bros. Studio Tour - The Making of Harry Potter', 5),
(N'Free tour dos fantasmas, demônios e assassinatos (Londres)', 5),
(N'Musical Back to the Future (De Volta para o Futuro)', 5),
(N'Ônibus National Express Londres → Liverpool', 5),
(N'Ferry Stena Line Liverpool → Belfast', 6),
(N'Titanic Belfast (Titanic Experience)', 7),
(N'Ônibus Dublin Express Belfast → Aeroporto de Dublin', 7),
(N'Voo Ryanair Dublin → Madrid', 8),
(N'Hostel 2060 The Newton - Madrid (volta)', 9);

UPDATE i SET ViagemCidadeId = c.Id, DtAtualizacao = SYSUTCDATETIME()
FROM ViagemItem i
JOIN @ItemCidade ic ON ic.Descricao = i.Descricao
JOIN @Cidades c ON c.Ordem = ic.Ordem
WHERE i.ViagemProjetoId = @ProjetoId AND i.Ativo = 1 AND i.ViagemCidadeId IS NULL;

DECLARE @ItensLigados int = @@ROWCOUNT;
PRINT CONCAT(N'Itens ligados a uma cidade: ', @ItensLigados);

COMMIT TRANSACTION;

-- =============================================================================
-- 3. CONFERÊNCIA
-- =============================================================================
SELECT v.Ordem, v.Pais, v.Cidade, v.DataInicio, v.DataFim,
       (SELECT COUNT(*) FROM ViagemItem i WHERE i.ViagemCidadeId = v.Id AND i.Ativo = 1) AS Itens
FROM ViagemCidade v
WHERE v.ViagemProjetoId = @ProjetoId AND v.Ativo = 1
ORDER BY v.Ordem, v.DataInicio;
