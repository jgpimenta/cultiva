<#
.SYNOPSIS
    Confere e aplica as migrações do Entity Framework no banco da hospedagem.

.DESCRIPTION
    Usa a conexão do appsettings.<Ambiente>.json da API (por padrão Staging, que é o
    banco da SmarterASP). Sempre:
      1. lista as migrações e mostra quais ainda não estão no banco;
      2. gera em deploy\saida um script SQL idempotente com todas as migrações
         (pode ser rodado à mão no painel da SmarterASP, quantas vezes precisar).
    Com -Aplicar, depois de confirmar, roda 'dotnet ef database update'.
    Com -SuperAdmin <email>, marca esse usuário como superadministrador.

.EXAMPLE
    .\deploy\migrar-banco.ps1                                  # só confere e gera o SQL
    .\deploy\migrar-banco.ps1 -Aplicar                         # aplica as pendentes
    .\deploy\migrar-banco.ps1 -Aplicar -SuperAdmin voce@gmail.com
#>
[CmdletBinding()]
param(
    [switch]$Aplicar,
    # Não pede confirmação antes de aplicar
    [switch]$Forcar,
    # E-mail do usuário que deve virar superadministrador
    [string]$SuperAdmin,
    [string]$Ambiente = 'Staging'
)

$ErrorActionPreference = 'Stop'

$raiz     = Split-Path -Parent $PSScriptRoot
$pastaApi = Join-Path $raiz 'src\backend\Cultiva.API'
$saida    = Join-Path $PSScriptRoot 'saida'
New-Item -ItemType Directory -Force $saida | Out-Null

function Write-Etapa([string]$texto) {
    Write-Host ''
    Write-Host "==> $texto" -ForegroundColor Cyan
}

function Invoke-Ef([string[]]$argumentos) {
    # Release: o build Debug fica travado quando a API está rodando na máquina
    # No PowerShell 5.1 os avisos que o EF escreve no stderr virariam erro fatal
    $preferencia = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $saidaEf = & dotnet ef @argumentos --project Cultiva.API.csproj --configuration Release --no-color 2>&1 | ForEach-Object { "$_" } }
    finally { $ErrorActionPreference = $preferencia }
    if ($LASTEXITCODE -ne 0) {
        $saidaEf | ForEach-Object { Write-Host $_ }
        throw "dotnet ef $($argumentos[0]) falhou."
    }
    return $saidaEf
}

$ambienteAnterior = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = $Ambiente   # faz o EF usar o appsettings.<Ambiente>.json
Push-Location $pastaApi
try {
    Write-Etapa "Compilando a API e lendo as migrações do banco ($Ambiente)"
    & dotnet build Cultiva.API.csproj --configuration Release --nologo -v q | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'A API não compilou. Rode dotnet build para ver o erro.' }

    $lista = Invoke-Ef @('migrations', 'list', '--no-build')
    $migracoes = $lista | Where-Object { "$_" -match '^\d{14}_' } | ForEach-Object { "$_".Trim() }
    $pendentes = @($migracoes | Where-Object { $_ -like '*(Pending)*' } | ForEach-Object { ($_ -replace '\s*\(Pending\)', '') })

    Write-Host "Migrações no projeto: $(@($migracoes).Count)"
    if ($pendentes.Count -eq 0) {
        Write-Host 'O banco está em dia: nenhuma migração pendente.' -ForegroundColor Green
    }
    else {
        Write-Host "Pendentes no banco ($($pendentes.Count)):" -ForegroundColor Yellow
        $pendentes | ForEach-Object { Write-Host "  - $_" -ForegroundColor Yellow }
    }

    Write-Etapa 'Gerando o script SQL idempotente'
    $arqSql = Join-Path $saida ("migracao-{0:yyyyMMdd-HHmm}.sql" -f (Get-Date))
    Invoke-Ef @('migrations', 'script', '--idempotent', '--no-build', '--output', $arqSql) | Out-Null
    Write-Host "Script: $arqSql"

    if ($Aplicar -and $pendentes.Count -gt 0) {
        if (-not $Forcar) {
            $resposta = Read-Host "Aplicar $($pendentes.Count) migração(ões) no banco de $Ambiente? Digite SIM para continuar"
            if ($resposta -ne 'SIM') { throw 'Migração cancelada.' }
        }
        Write-Etapa 'Aplicando as migrações'
        Invoke-Ef @('database', 'update', '--no-build') | ForEach-Object { Write-Host $_ }
        Write-Host 'Migrações aplicadas.' -ForegroundColor Green
    }
    elseif (-not $Aplicar -and $pendentes.Count -gt 0) {
        Write-Host ''
        Write-Host 'Nada foi aplicado. Rode com -Aplicar, ou execute o script SQL no banco.' -ForegroundColor Yellow
    }

    if ($SuperAdmin) {
        Write-Etapa "Marcando $SuperAdmin como superadministrador"
        $arqSettings = Join-Path $pastaApi "appsettings.$Ambiente.json"
        $conexao = (Get-Content $arqSettings -Raw | ConvertFrom-Json).ConnectionStrings.DefaultConnection
        # O SqlClient do PowerShell 5.1 tenta Named Pipes e falha na SmarterASP: força TCP
        $construtor = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $conexao
        $construtor['Data Source'] = 'tcp:' + ($construtor['Data Source'] -replace '^tcp:', '')
        $sql = New-Object System.Data.SqlClient.SqlConnection $construtor.ConnectionString
        try {
            $sql.Open()
            $cmd = $sql.CreateCommand()
            $cmd.CommandText = 'UPDATE Usuario SET TipoUsuario = 1 WHERE LOWER(Email) = LOWER(@email)'
            [void]$cmd.Parameters.AddWithValue('@email', $SuperAdmin.Trim())
            $linhas = $cmd.ExecuteNonQuery()
        }
        finally { $sql.Dispose() }

        if ($linhas -eq 0) {
            Write-Host "Nenhum usuário com o e-mail $SuperAdmin. Cadastre-o primeiro." -ForegroundColor Red
        }
        else {
            Write-Host 'Pronto. Saia e entre de novo no Cultiva para o perfil valer.' -ForegroundColor Green
        }
    }
}
finally {
    Pop-Location
    $env:ASPNETCORE_ENVIRONMENT = $ambienteAnterior
}
