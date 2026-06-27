import requests
import json
import pandas as pd
from datetime import datetime
from zoneinfo import ZoneInfo
from functions_export import (
    get_sql_engine,
    export_to_excel,
    export_to_existing_table,
    export_to_dynamic_table,
)
from functions import (
    somar,
    minha_funcao,
    cria_chave
)

BASE_URL = "https://api.salic.cultura.gov.br/api/v1"

# Áreas reais da API do Salic (parâmetro: area)
AREAS = {
    "artes_cenicas":    1,
    "audiovisual":      2,
    "musica":           3,
    "artes_visuais":    4,
    "patrimonio":       5,
    "humanidades":      6,
    "artes_integradas": 7,
    "museus":           9,
}

def fetch_projects(area: int = None, limit: int = 10, offset: int = 0) -> pd.DataFrame:
    """
    Busca projetos na API do Salic.
    Use os números de AREAS acima ou deixe None para buscar todos.
    """
    params = {
        "limit": limit,
        "offset": offset,
        "format": "json"
    }
    if area is not None:
        params["area"] = area

    url = f"{BASE_URL}/projetos"
    print(f"Chamando: {url}")
    print(f"Params: {params}")

    response = requests.get(url, params=params, timeout=30)
    print(f"Status: {response.status_code}")
    response.raise_for_status()

    data = response.json()
    projetos = data.get("_embedded", {}).get("projetos", [])

    print(f"Total na base: {data.get('total', 'N/A')}")
    print(f"Retornados agora: {data.get('count', len(projetos))}")

    if not projetos:
        print("Nenhum projeto retornado.")
        return pd.DataFrame()

    df = pd.DataFrame(projetos)
    df["ingested_at"] = datetime.now(tz=ZoneInfo("America/Sao_Paulo"))
    return df
    
def fetch_proponente(cgccpf: str) -> pd.DataFrame:
    """
    Busca detalhes de um proponente pelo numero do CNPJ.
    """
    params = {
        "cgccpf": cgccpf
    }
    
    url = f"{BASE_URL}/proponentes"
    response = requests.get(url, params=params, timeout=30)    
    response.raise_for_status()
    data = response.json()
    proponentes = data.get("_embedded", {}).get("proponentes", [])
    
    if not proponentes:
        print("Nenhum proponente retornado.")
        return pd.DataFrame()
        
    df = pd.DataFrame(proponentes)
    df["ingested_at"] = datetime.now(tz=ZoneInfo("America/Sao_Paulo"))    

    return df
    
def fetch_campos_proponentes() -> dict:
    """
    Busca os campos dos proponentes na API.
    """
    params = {
        "limit": 1,
        "format": "json"
    }
    response = requests.get(f"{BASE_URL}/proponentes", params=params, timeout=30)
    response.raise_for_status()
    return response.json()

def fetch_areas() -> dict:
    """
    Busca as áreas culturais disponíveis na API.
    """
    response = requests.get(f"{BASE_URL}/projetos/areas", timeout=30)
    response.raise_for_status()
    return response.json()

def fetch_segmentos() -> dict:
    """
    Busca os segmentos disponíveis dentro de cada área.
    """
    response = requests.get(f"{BASE_URL}/projetos/segmentos", timeout=30)
    response.raise_for_status()
    return response.json()

def fetch_project_detail(pronac: str) -> dict:
    """
    Busca detalhes de um projeto específico pelo PRONAC.
    """
    response = requests.get(f"{BASE_URL}/projetos/{pronac}", timeout=30)
    response.raise_for_status()
    return response.json()
    
def print_structure(data, indent=0):
    """Exibe a estrutura do JSON sem os valores."""
    prefix = "  " * indent
    if isinstance(data, dict):
        for key, value in data.items():
            print(f"{prefix}📁 {key}: {type(value).__name__}")
            print_structure(value, indent + 1)
    elif isinstance(data, list):
        print(f"{prefix}📋 lista com {len(data)} item(s)")
        if data:
            print_structure(data[0], indent + 1)  # mostra estrutura do primeiro item
    else:
        print(f"{prefix}→ {type(data).__name__}: {str(data)[:50]}")
    
if __name__ == "__main__":

    resultado = minha_funcao("jaime", 2, 3.23, True, None, [6,7,8], {"nome": "jaime", "idade": 30})
    for a in range(0,6):
        print(resultado[a])

    print(cria_chave())

    #raise Exception("Descrição do erro")

    exit()
    
    #Azure
    #engine = get_sql_engine(
    #    server="cultiva-sqlserver.database.windows.net",
    #    database="CultivaDB",
    #    username="prop_cultiva",
    #    password="lower*94Kcc",
    #    trusted_connection=False
    #)
    
    #Local
    engine = get_sql_engine(
        server="localhost",
        database="CultivaDB",
        username="sa",
        password="lower*94Kcc",
        trusted_connection=False
    )      
    
    print("=== Áreas disponíveis na API Salic ===")
    try:
        areas = fetch_areas()
        print_structure(areas)
        #print(json.dumps(areas, indent=4, ensure_ascii=False))
    except Exception as e:
        print(f"Erro: {e}")
        
    print("\n=== Campos dos Proponentes disponíveis na API Salic ===")
    try:
        campos_proponentes = fetch_campos_proponentes()
        print_structure(campos_proponentes)
        #print(json.dumps(campos_proponentes, indent=4, ensure_ascii=False))
    except Exception as e:
        print(f"Erro: {e}")        
        
    print("\n=== Busca PROPONENTE na API Salic ===")
    try:
        dp = fetch_proponente(cgccpf="10692299000146")
        
        if not dp.empty:
            print(f"Colunas disponíveis: {list(dp.columns)}\n")

            # Mostra campos mais relevantes se existirem
            campos_dp = [c for c in ["nome", "cgccpf", "total_captado", "municipio", "ingested_at"] if c in dp.columns]

            # export_to_dynamic_table(
            #     df=dp[campos_dp],
            #     engine=engine,
            #     table_name="TB_PROPONENTE_DYN",  # nome livre para a nova tabela
            #     schema="python",
            #     drop_if_exists=True                  # True = recria se já existir
            # ) 

            # Mostra exatamente a quantidade solicitada
            print(dp[campos_dp].head() if campos_dp else dp.head())

    except Exception as e:
        print(f"Erro: {e}")

    print("\n=== Buscando projetos de artes_integradas (area=7) ===")
    try:
        limit = 40
        df = fetch_projects(area=AREAS["artes_integradas"], limit=limit)

        if not df.empty:
            print(f"\nColunas disponíveis: {list(df.columns)}\n")

            # Mostra campos mais relevantes se existirem
            campos = [c for c in ["nome", "PRONAC", "proponente", "municipio", "situacao", "ingested_at"] if c in df.columns]
            
            #Area de exportação            
            export_to_excel(df[campos], filepath="excel/projetos_salic.xlsx", sheet_name="Salic", include_index=True)
            
            # ── 2. Exportar para tabela EXISTENTE (campos predeterminados) ──────
            # export_to_existing_table(
                # df=df[campos],
                # engine=engine,
                # table_name="TB_SALIC_PROJETOS",  # tabela já criada no SQL Server
                # schema="dbo",
                # if_exists="append"               # "append" ou "replace"
            # )
            
            # ── 3. Criar tabela DINÂMICA e exportar ─────────────────────────────
            # export_to_dynamic_table(
            #     df=dp[campos_dp],
            #     engine=engine,
            #     table_name="TB_SALIC_PROJETOS_DYN",  # nome livre para a nova tabela
            #     schema="python",
            #     drop_if_exists=True                  # True = recria se já existir
            # )            

            # Mostra exatamente a quantidade solicitada
            #print(df[campos].head(limit) if campos else df.head(limit))
            print(df[campos] if campos else df)
    except Exception as e:
        print(f"Erro: {e}")

    
        
