import os
import pyodbc
import sqlalchemy
import uuid
import pandas as pd
from datetime import datetime
from zoneinfo import ZoneInfo
from sqlalchemy import create_engine, text
from openpyxl.utils import get_column_letter
from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Border, Side, Alignment

# ─────────────────────────────────────────────
# CONFIGURAÇÃO DE CONEXÃO SQL SERVER
# ─────────────────────────────────────────────

def get_sql_engine(
    server: str,
    database: str,
    username: str = None,
    password: str = None,
    trusted_connection: bool = True
) -> sqlalchemy.engine.Engine:
    """
    Cria e retorna uma engine SQLAlchemy para o SQL Server.

    Parâmetros:
    - trusted_connection=True  → usa autenticação Windows (sem usuário/senha)
    - trusted_connection=False → usa usuário e senha SQL Server
    """
    if trusted_connection:
        conn_str = (
            f"mssql+pyodbc://{server}/{database}"
            f"?driver=ODBC+Driver+17+for+SQL+Server"
            f"&trusted_connection=yes"
        )
    else:
        conn_str = (
            f"mssql+pyodbc://{username}:{password}@{server}/{database}"
            f"?driver=ODBC+Driver+17+for+SQL+Server"
        )

    return create_engine(conn_str, fast_executemany=True)


# ─────────────────────────────────────────────
# 1. EXPORTAR PARA EXCEL
# ─────────────────────────────────────────────

def export_to_excel(
    df: pd.DataFrame,
    filepath: str = "salic_export.xlsx",
    sheet_name: str = "Dados",
    include_index: bool = False
) -> str:
    """
    Exporta um DataFrame para um arquivo Excel (.xlsx).

    Parâmetros:
    - df           : DataFrame a ser exportado
    - filepath     : caminho/nome do arquivo de saída
    - sheet_name   : nome da aba no Excel
    - include_index: se True, inclui o índice do DataFrame como coluna

    Retorna o caminho absoluto do arquivo gerado.
    """
    if df is None or df.empty:
        raise ValueError("DataFrame está vazio. Nada a exportar.")

    # Garante que a extensão seja .xlsx
    if not filepath.endswith(".xlsx"):
        filepath += ".xlsx"

    # Converte colunas datetime com timezone para timezone-naive
    # (o openpyxl não suporta tz-aware datetimes)
    df_export = df.copy()
    for col in df_export.select_dtypes(include=["datetimetz"]).columns:
        df_export[col] = df_export[col].dt.tz_localize(None)

    df_export.to_excel(filepath, sheet_name=sheet_name, index=include_index)

    #Formatação do arquivo do excel
    wb = load_workbook(filepath)
    ws = wb[sheet_name]

    header_fill = PatternFill("solid", fgColor="1F4E78")   # azul escuro
    header_font = Font(color="FFFFFF", bold=True, size=12)  # branco, negrito
    body_font = Font(color="000000", size=11)

    thin_side = Side(style="thin", color="B7B7B7")
    border = Border(left=thin_side, right=thin_side, top=thin_side, bottom=thin_side)

    header_alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    body_alignment = Alignment(vertical="center", wrap_text=True)

    zebra_fill = PatternFill("solid", fgColor="F7F9FC")  # cinza bem claro

    # ─────────────────────────────────────────
    # CABEÇALHO
    # ─────────────────────────────────────────
    for cell in ws[1]:
        cell.fill = header_fill
        cell.font = header_font
        cell.border = border
        cell.alignment = header_alignment
    ws.row_dimensions[1].height = 22  

    # ─────────────────────────────────────────
    # CORPO DA TABELA
    # ─────────────────────────────────────────
    for row in ws.iter_rows(min_row=2, max_row=ws.max_row, min_col=1, max_col=ws.max_column):
        row_index = row[0].row

        for cell in row:
            cell.font = body_font
            cell.border = border
            cell.alignment = body_alignment

            # efeito zebrado nas linhas pares
            if row_index % 2 == 0:
                cell.fill = zebra_fill

        ws.row_dimensions[row_index].height = 45  

    # ─────────────────────────────────────────
    # AJUSTE AUTOMÁTICO DE COLUNAS
    # ─────────────────────────────────────────
    for col_cells in ws.columns:
        max_len = max(len(str(c.value or "")) for c in col_cells)
        ws.column_dimensions[get_column_letter(col_cells[0].column)].width = min(max_len + 4, 50)  

    wb.save(filepath)
    #Formatação do arquivo do excel

    abs_path = os.path.abspath(filepath)
    print(f"✅ Excel exportado com sucesso: {abs_path}")
    print(f"   Linhas: {len(df_export)} | Colunas: {len(df_export.columns)}")
    return abs_path


# ─────────────────────────────────────────────
# 2. EXPORTAR PARA TABELA EXISTENTE NO SQL SERVER
# ─────────────────────────────────────────────

# Mapeamento dos campos predeterminados da tabela existente
# Ajuste os nomes das colunas conforme a tabela já criada no seu banco
CAMPOS_TABELA_PROJETOS = [
    "Id",
    "nome",
    "PRONAC",
    "proponente",
    "municipio",
    "situacao",
    "ingested_at",
    "DtCriacao",
    "DtAtualizacao",
    "Ativo",
]

def export_to_existing_table(
    df: pd.DataFrame,
    engine: sqlalchemy.engine.Engine,
    table_name: str,
    schema: str = "dbo",
    if_exists: str = "append",
    campos: list = None
) -> None:
    """
    Exporta um DataFrame para uma tabela EXISTENTE no SQL Server,
    usando apenas os campos predeterminados em CAMPOS_TABELA_PROJETOS
    (ou a lista passada em `campos`).

    Parâmetros:
    - df         : DataFrame de origem
    - engine     : engine SQLAlchemy (use get_sql_engine())
    - table_name : nome exato da tabela no banco
    - schema     : schema do banco (padrão: "dbo")
    - if_exists  : "append" adiciona linhas | "replace" recria a tabela
    - campos     : lista personalizada de colunas; se None, usa CAMPOS_TABELA_PROJETOS
    """
    if df is None or df.empty:
        raise ValueError("DataFrame está vazio. Nada a exportar.")
        
    agora = datetime.now(tz=ZoneInfo("America/Sao_Paulo")).replace(tzinfo=None)
    df["Id"]             = [str(uuid.uuid4()) for _ in range(len(df))]
    df["DtCriacao"]      = agora
    df["Ativo"]          = 1
    df["DtAtualizacao"]  = None   # NULL no banco        

    colunas_alvo = campos if campos else CAMPOS_TABELA_PROJETOS

    # Filtra somente as colunas que existem tanto no DataFrame quanto na lista
    colunas_presentes = [c for c in colunas_alvo if c in df.columns]
    colunas_ausentes  = [c for c in colunas_alvo if c not in df.columns]

    if colunas_ausentes:
        print(f"⚠️  Colunas ausentes no DataFrame (serão ignoradas): {colunas_ausentes}")

    if not colunas_presentes:
        raise ValueError("Nenhuma das colunas predeterminadas foi encontrada no DataFrame.")

    df_export = df[colunas_presentes].copy()

    # Remove timezone das colunas datetime (SQL Server não aceita offset em to_sql)
    for col in df_export.select_dtypes(include=["datetimetz"]).columns:
        df_export[col] = df_export[col].dt.tz_localize(None)

    df_export.to_sql(
        name=table_name,
        con=engine,
        schema=schema,
        if_exists=if_exists,
        index=False,
        chunksize=500
    )

    print(f"✅ Dados exportados para tabela existente [{schema}].[{table_name}]")
    print(f"   Linhas inseridas : {len(df_export)}")
    print(f"   Colunas usadas   : {colunas_presentes}")


# ─────────────────────────────────────────────
# 3. CRIAR TABELA DINÂMICA E EXPORTAR
# ─────────────────────────────────────────────

# Mapeamento de tipos pandas → SQL Server
DTYPE_MAP = {
    "int64":          "BIGINT",
    "int32":          "INT",
    "float64":        "FLOAT",
    "float32":        "FLOAT",
    "bool":           "BIT",
    "datetime64[ns]": "DATETIME2",
    "object":         "NVARCHAR(MAX)",
}

def export_to_dynamic_table(
    df: pd.DataFrame,
    engine: sqlalchemy.engine.Engine,
    table_name: str,
    schema: str = "dbo",
    drop_if_exists: bool = False
) -> None:
    """
    Cria uma tabela no SQL Server de forma DINÂMICA com base nas colunas
    e tipos do DataFrame, e insere os dados.

    Parâmetros:
    - df              : DataFrame de origem
    - engine          : engine SQLAlchemy (use get_sql_engine())
    - table_name      : nome da nova tabela a ser criada
    - schema          : schema do banco (padrão: "dbo")
    - drop_if_exists  : se True, dropa a tabela antes de recriar;
                        se False, levanta erro se a tabela já existir
    """
    if df is None or df.empty:
        raise ValueError("DataFrame está vazio. Nada a exportar.")

    df_export = df.copy()

    # Remove timezone
    for col in df_export.select_dtypes(include=["datetimetz"]).columns:
        df_export[col] = df_export[col].dt.tz_localize(None)

    # Monta a definição das colunas dinamicamente
    colunas_sql = []
    for col in df_export.columns:
        dtype_str = str(df_export[col].dtype)
        sql_type  = DTYPE_MAP.get(dtype_str, "NVARCHAR(MAX)")
        # Escapa nomes de colunas com espaços ou caracteres especiais
        colunas_sql.append(f"    [{col}] {sql_type} NULL")

    colunas_definicao = ",\n".join(colunas_sql)

    with engine.begin() as conn:
        tabela_completa = f"[{schema}].[{table_name}]"

        # Verifica se a tabela já existe
        existe = conn.execute(
            text("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = :s AND TABLE_NAME = :t"),
            {"s": schema, "t": table_name}
        ).scalar()

        if existe:
            if drop_if_exists:
                conn.execute(text(f"DROP TABLE {tabela_completa}"))
                print(f"🗑️  Tabela {tabela_completa} removida para recriação.")
            else:
                raise ValueError(
                    f"A tabela {tabela_completa} já existe. "
                    f"Use drop_if_exists=True para recriar."
                )

        # Cria a tabela com os tipos mapeados
        create_sql = f"""
        CREATE TABLE {tabela_completa} (
{colunas_definicao}
        )
        """
        conn.execute(text(create_sql))
        print(f"✅ Tabela {tabela_completa} criada dinamicamente.")
        print(f"   Colunas criadas: {list(df_export.columns)}")

    # Insere os dados
    df_export.to_sql(
        name=table_name,
        con=engine,
        schema=schema,
        if_exists="append",   # tabela já existe, só insere
        index=False,
        chunksize=500
    )

    print(f"✅ Dados inseridos em {tabela_completa}")
    print(f"   Linhas inseridas: {len(df_export)}")