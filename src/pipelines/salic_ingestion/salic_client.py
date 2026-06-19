import requests
import pandas as pd
from datetime import datetime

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
    if area:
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
    df["ingested_at"] = datetime.now(datetime.UTC)
    return df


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


if __name__ == "__main__":

    print("=== Áreas disponíveis na API Salic ===")
    try:
        areas = fetch_areas()
        print(areas)
    except Exception as e:
        print(f"Erro: {e}")

    print("\n=== Buscando projetos de Música (area=3) ===")
    try:
        df = fetch_projects(area=AREAS["musica"], limit=5)
        if not df.empty:
            print(f"\nColunas disponíveis: {list(df.columns)}\n")
            # Mostra campos mais relevantes se existirem
            campos = [c for c in ["nome", "pronac", "proponente", "valor_solicitado", "situacao"] if c in df.columns]
            print(df[campos].head() if campos else df.head())
    except Exception as e:
        print(f"Erro: {e}")