<#
.SYNOPSIS
    Publica o Cultiva (Angular + API .NET) na pasta /cultiva da hospedagem SmarterASP.NET.

.DESCRIPTION
    Monta em deploy\saida\cultiva a mesma estrutura da hospedagem:

        /jaimepimenta/cultiva        -> front Angular (base href /cultiva/)
        /jaimepimenta/cultiva/api    -> API .NET (ambiente Staging)

    Sem -Enviar, só monta a pasta e um .zip, que você pode subir e descompactar no
    Gerenciador de Arquivos do painel da SmarterASP. Com -Enviar, sobe tudo por FTP.
    Durante o envio a API fica com app_offline.htm, para o IIS liberar as DLLs.

.EXAMPLE
    .\deploy\publicar-cultiva.ps1                    # só monta a pasta e o zip
    .\deploy\publicar-cultiva.ps1 -Enviar            # monta e envia por FTP
    .\deploy\publicar-cultiva.ps1 -Enviar -Migrar    # aplica as migrações do banco antes de enviar
    .\deploy\publicar-cultiva.ps1 -Enviar -SomenteFront
#>
[CmdletBinding()]
param(
    # Envia por FTP para a hospedagem (sem isso só gera a pasta e o zip)
    [switch]$Enviar,
    # Aplica as migrações pendentes do EF no banco da hospedagem antes de enviar
    [switch]$Migrar,
    # Publica só o front Angular
    [switch]$SomenteFront,
    # Publica só a API
    [switch]$SomenteApi,
    # Reaproveita o que já está em deploy\saida\cultiva (não compila de novo)
    [switch]$PularBuild,
    # Ambiente da API na hospedagem (define o appsettings.<Ambiente>.json usado)
    [string]$Ambiente = 'Staging'
)

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$raiz      = Split-Path -Parent $PSScriptRoot
$pastaWeb  = Join-Path $raiz 'cultiva-web'
$projApi   = Join-Path $raiz 'src\backend\Cultiva.API\Cultiva.API.csproj'
$saida     = Join-Path $PSScriptRoot 'saida'
$pacote    = Join-Path $saida 'cultiva'
$pacoteApi = Join-Path $pacote 'api'

$incluirFront = -not $SomenteApi
$incluirApi   = -not $SomenteFront

function Write-Etapa([string]$texto) {
    Write-Host ''
    Write-Host "==> $texto" -ForegroundColor Cyan
}

function Invoke-Comando([string]$exe, [string[]]$argumentos, [string]$pasta) {
    Push-Location $pasta
    try {
        & $exe @argumentos
        if ($LASTEXITCODE -ne 0) { throw "'$exe $($argumentos -join ' ')' falhou (código $LASTEXITCODE)." }
    }
    finally { Pop-Location }
}

# ─── 1. Migrações do banco (opcional) ───────────────────────────────────────
if ($Migrar) {
    Write-Etapa 'Aplicando as migrações do banco'
    & (Join-Path $PSScriptRoot 'migrar-banco.ps1') -Aplicar -Ambiente $Ambiente
    if (-not $?) { throw 'A migração do banco falhou. Nada foi enviado.' }
}

# ─── 2. Build ───────────────────────────────────────────────────────────────
if (-not $PularBuild) {
    if (Test-Path $pacote) { Remove-Item $pacote -Recurse -Force }
    New-Item -ItemType Directory -Force $pacote | Out-Null

    if ($incluirFront) {
        Write-Etapa 'Compilando o front Angular (produção, base href /cultiva/)'
        Invoke-Comando 'npx' @('ng', 'build', '--configuration', 'production', '--base-href', '/cultiva/') $pastaWeb
        Copy-Item (Join-Path $pastaWeb 'dist\cultiva-web\browser\*') $pacote -Recurse -Force
    }

    if ($incluirApi) {
        Write-Etapa "Publicando a API (.NET Release, ambiente $Ambiente)"
        Invoke-Comando 'dotnet' @('publish', $projApi, '-c', 'Release', '-o', $pacoteApi, '--nologo') $raiz

        # Configuração só da máquina de desenvolvimento não vai para a hospedagem
        Get-ChildItem $pacoteApi -Filter 'appsettings.Development.json' | Remove-Item -Force

        # Garante o ambiente no web.config (é ele que faz a API ler appsettings.<Ambiente>.json)
        $webConfig = Join-Path $pacoteApi 'web.config'
        [xml]$xml = Get-Content $webConfig -Raw
        $aspNetCore = $xml.SelectSingleNode('//aspNetCore')
        $variaveis = $aspNetCore.SelectSingleNode('environmentVariables')
        if (-not $variaveis) {
            $variaveis = $xml.CreateElement('environmentVariables')
            [void]$aspNetCore.AppendChild($variaveis)
        }
        $variavel = $variaveis.SelectSingleNode("environmentVariable[@name='ASPNETCORE_ENVIRONMENT']")
        if (-not $variavel) {
            $variavel = $xml.CreateElement('environmentVariable')
            $variavel.SetAttribute('name', 'ASPNETCORE_ENVIRONMENT')
            [void]$variaveis.AppendChild($variavel)
        }
        $variavel.SetAttribute('value', $Ambiente)

        # Chave da OpenAI (Importar com IA / Como chegar) como variável OpenAI__ApiKey.
        # Fica criptografada para o seu usuário do Windows (DPAPI) em deploy\.openai-chave.xml,
        # fora do git; só vai em texto puro para o web.config publicado.
        $arqChaveIa = Join-Path $PSScriptRoot '.openai-chave.xml'
        $chaveIa = $null
        if (Test-Path $arqChaveIa) {
            $chaveIa = Import-Clixml $arqChaveIa
        }
        else {
            $chaveIa = Read-Host 'Chave da OpenAI para a IA das viagens (Enter para publicar sem IA)' -AsSecureString
            if ($chaveIa.Length -gt 0) {
                $resposta = Read-Host 'Guardar a chave criptografada neste computador para os próximos envios? (s/n)'
                if ($resposta -eq 's') { $chaveIa | Export-Clixml $arqChaveIa }
            }
        }

        if ($chaveIa -and $chaveIa.Length -gt 0) {
            $variavelIa = $variaveis.SelectSingleNode("environmentVariable[@name='OpenAI__ApiKey']")
            if (-not $variavelIa) {
                $variavelIa = $xml.CreateElement('environmentVariable')
                $variavelIa.SetAttribute('name', 'OpenAI__ApiKey')
                [void]$variaveis.AppendChild($variavelIa)
            }
            $variavelIa.SetAttribute('value', [System.Net.NetworkCredential]::new('', $chaveIa).Password)
        }
        else {
            Write-Host 'Sem chave da OpenAI: "Importar com IA" e "Como chegar" ficarão desativados no site.' -ForegroundColor Yellow
        }

        # Segredo do cliente OAuth do Google (módulo YouTube) como variável YouTube__ClientSecret.
        # Ordem: deploy\.youtube-segredo.xml (DPAPI) -> user-secrets do projeto -> pergunta.
        $arqSegredoYt = Join-Path $PSScriptRoot '.youtube-segredo.xml'
        $segredoYt = $null
        if (Test-Path $arqSegredoYt) {
            $segredoYt = [System.Net.NetworkCredential]::new('', (Import-Clixml $arqSegredoYt)).Password
        }
        else {
            $linhaSegredo = & dotnet user-secrets list --project $projApi 2>$null |
                Where-Object { $_ -like 'YouTube:ClientSecret = *' } | Select-Object -First 1
            if ($linhaSegredo) {
                $segredoYt = $linhaSegredo.Substring('YouTube:ClientSecret = '.Length).Trim()
            }
            else {
                $lido = Read-Host 'Client secret do OAuth do Google para o YouTube (Enter para publicar sem YouTube)' -AsSecureString
                if ($lido.Length -gt 0) {
                    $segredoYt = [System.Net.NetworkCredential]::new('', $lido).Password
                    $resposta = Read-Host 'Guardar o segredo criptografado neste computador para os próximos envios? (s/n)'
                    if ($resposta -eq 's') { $lido | Export-Clixml $arqSegredoYt }
                }
            }
        }

        if ($segredoYt) {
            $variavelYt = $variaveis.SelectSingleNode("environmentVariable[@name='YouTube__ClientSecret']")
            if (-not $variavelYt) {
                $variavelYt = $xml.CreateElement('environmentVariable')
                $variavelYt.SetAttribute('name', 'YouTube__ClientSecret')
                [void]$variaveis.AppendChild($variavelYt)
            }
            $variavelYt.SetAttribute('value', $segredoYt)
        }
        else {
            Write-Host 'Sem client secret do YouTube: a conexão de canais ficará desativada no site.' -ForegroundColor Yellow
        }

        $xml.Save($webConfig)
    }

    Write-Etapa 'Gerando o zip'
    $zip = Join-Path $saida ("cultiva-{0:yyyyMMdd-HHmm}.zip" -f (Get-Date))
    Get-ChildItem $saida -Filter 'cultiva-*.zip' | Remove-Item -Force
    Compress-Archive -Path (Join-Path $pacote '*') -DestinationPath $zip
    Write-Host "Pacote pronto: $pacote"
    Write-Host "Zip:           $zip"
}
elseif (-not (Test-Path $pacote)) {
    throw "Não existe $pacote. Rode sem -PularBuild primeiro."
}

if (-not $Enviar) {
    Write-Host ''
    Write-Host 'Nada foi enviado. Para subir por FTP, rode de novo com -Enviar,' -ForegroundColor Yellow
    Write-Host 'ou suba o zip no Gerenciador de Arquivos da SmarterASP e descompacte dentro de /cultiva.' -ForegroundColor Yellow
    return
}

# ─── 3. Envio por FTP ───────────────────────────────────────────────────────
. (Join-Path $PSScriptRoot 'ftp-comum.ps1')

$remotoApi = "$pastaRemota/api"
$offline = Join-Path $saida 'app_offline.htm'

try {
    if ($incluirApi -and (Test-Path $pacoteApi)) {
        Write-Etapa "Colocando a API em manutenção ($remotoApi/app_offline.htm)"
        '<!DOCTYPE html><html lang="pt-BR"><meta charset="utf-8"><title>Cultiva</title><body style="font-family:sans-serif;text-align:center;padding:48px"><h1>Cultiva em atualização</h1><p>Volte em alguns minutos.</p></body></html>' |
            Set-Content $offline -Encoding UTF8
        New-PastaFtp $pastaRemota
        New-PastaFtp $remotoApi
        Send-ArquivoFtp $offline "$remotoApi/app_offline.htm"
        Start-Sleep -Seconds 3   # tempo para o IIS desligar a API e liberar as DLLs

        Write-Etapa 'Enviando a API'
        Send-PastaFtp $pacoteApi $remotoApi @('logs\*')
    }

    if ($incluirFront) {
        Write-Etapa 'Enviando o front'
        Send-PastaFtp $pacote $pastaRemota @('api\*')
    }
}
finally {
    if ($incluirApi -and (Test-Path $pacoteApi)) {
        Write-Etapa 'Tirando a API de manutenção'
        Remove-ArquivoFtp "$remotoApi/app_offline.htm"
    }
}

Write-Host ''
Write-Host 'Publicação concluída: https://jaimepimenta.com.br/cultiva/' -ForegroundColor Green
