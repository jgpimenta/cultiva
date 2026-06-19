import requests
import pandas as pd
from datetime import datetime

BASE_URL = "http://api.salic.cultura.gov.br/v1"

def fetch_projects(segment: str = None, limit: int = 100, offset: int = 0) -> pd.DataFrame:
    """
    Busca projetos aprovados na API do Salic.
    Segmentos: 'Musica', 'Audiovisual', 'ArtesCenicas', etc.
    """
    params = {
        "limit": limit,
        "offset": offset,
        "format": "json"
    }
    if segment:
        params["segmento"] = segment

    response = requests.get(f"{BASE_URL}/projetos", params=params)
    response.raise_for_status()

    data = response.json()
    projects = data.get("_embedded", {}).get("projetos", [])

    df = pd.DataFrame(projects)
    df["ingested_at"] = datetime.utcnow()
    return df


def fetch_project_detail(pronac: str) -> dict:
    """
    Busca detalhes de um projeto específico pelo PRONAC
    (número de registro no Salic).
    """
    response = requests.get(f"{BASE_URL}/projetos/{pronac}")
    response.raise_for_status()
    return response.json()


if __name__ == "__main__":
    print("Buscando projetos de Música no Salic...")
    df = fetch_projects(segment="Musica", limit=10)
    print(df[["nome", "proponente", "valor_solicitado"]].head(10))