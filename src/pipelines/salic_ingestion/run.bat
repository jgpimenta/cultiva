@echo off

:: Cria o venv se não existir
if not exist "venv\" (
    echo Criando ambiente virtual...
    python -m venv venv
)

:: Ativa o venv
call venv\Scripts\activate

:: Instala dependências
pip install requests pandas sqlalchemy pyodbc

:: Gera requirements.txt apenas se não existir
if not exist "requirements.txt" (
    echo Gerando requirements.txt...
    pip freeze > requirements.txt
)

:: Executa o script
python salic_client.py