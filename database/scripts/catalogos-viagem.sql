-- Catálogos do módulo Gestão de Viagens: moedas, tipos de transporte e categorias.
-- Insere o que falta e corrige nome/símbolo do que já existe (pode rodar quantas vezes quiser).
-- A API exige o BRL com Id 1 (Moeda.BrlId).
--
-- Rode com o sqlcmd lendo o arquivo como UTF-8 (-f 65001), senão os acentos saem errados:
--   sqlcmd -S <servidor> -d <banco> -U <usuario> -C -f 65001 -i database\scripts\catalogos-viagem.sql
SET NOCOUNT ON;

MERGE dbo.Moeda AS alvo
USING (VALUES
    (1, 'BRL', N'Real brasileiro', N'R$'),
    (2, 'USD', N'Dólar americano', N'US$'),
    (3, 'EUR', N'Euro', N'€'),
    (4, 'GBP', N'Libra esterlina', N'£'),
    (5, 'ARS', N'Peso argentino', N'$'),
    (6, 'CLP', N'Peso chileno', N'$')
) AS origem (Id, Codigo, Nome, Simbolo)
ON alvo.Id = origem.Id
WHEN MATCHED THEN UPDATE SET Codigo = origem.Codigo, Nome = origem.Nome, Simbolo = origem.Simbolo
WHEN NOT MATCHED THEN INSERT (Id, Codigo, Nome, Simbolo, Ativo)
    VALUES (origem.Id, origem.Codigo, origem.Nome, origem.Simbolo, 1);

MERGE dbo.TipoTransporte AS alvo
USING (VALUES
    (1, N'Avião'),
    (2, N'Trem'),
    (3, N'Ônibus'),
    (4, N'Carro alugado'),
    (5, N'Barco / balsa'),
    (6, N'Táxi / transfer')
) AS origem (Id, Nome)
ON alvo.Id = origem.Id
WHEN MATCHED THEN UPDATE SET Nome = origem.Nome
WHEN NOT MATCHED THEN INSERT (Id, Nome, Ativo) VALUES (origem.Id, origem.Nome, 1);

MERGE dbo.ViagemCategoria AS alvo
USING (VALUES
    (1, N'Transporte', 1),
    (2, N'Hospedagem', 2),
    (3, N'Alimentação', 3),
    (4, N'Passeios e ingressos', 4),
    (5, N'Seguro viagem', 5),
    (6, N'Compras', 6),
    (7, N'Outros', 7)
) AS origem (Id, Nome, Ordem)
ON alvo.Id = origem.Id
WHEN MATCHED THEN UPDATE SET Nome = origem.Nome, Ordem = origem.Ordem
WHEN NOT MATCHED THEN INSERT (Id, Nome, Ordem, Ativo) VALUES (origem.Id, origem.Nome, origem.Ordem, 1);

-- Conferência: os acentos devem aparecer certos aqui
SELECT 'Moeda' AS Tabela, Id, Nome FROM dbo.Moeda
UNION ALL SELECT 'TipoTransporte', Id, Nome FROM dbo.TipoTransporte
UNION ALL SELECT 'ViagemCategoria', Id, Nome FROM dbo.ViagemCategoria
ORDER BY Tabela, Id;
