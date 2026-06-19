# Cultiva
Plataforma de gestão de projetos culturais com inteligência de dados.

## Stack
- Backend: ASP.NET Core 8 (C#)
- Frontend: Angular 17+
- Banco de dados: SQL Server / Azure SQL
- Pipelines: Python 3.11+
- Cloud: Microsoft Azure

## Como rodar localmente

### Backend
cd src/backend/Cultiva.API
dotnet restore
dotnet ef database update
dotnet run

### Pipeline Salic
cd pipelines/salic_ingestion
pip install requests pandas
python salic_client.py

## Próximos passos
- [ ] Controller de Projetos
- [ ] Autenticação com Google (Azure AD B2C)
- [ ] Frontend Angular — tela de login
- [ ] Pipeline Salic completo com carga no banco