# ============================================================
# PMW - Project Manager Web - Script de gerenciamento (Windows)
# ============================================================
# Diretórios:
#   C:\inetpub\wwwroot\PMW → aplicação (default)
#   C:\inetpub\wwwroot\PMW-Tools → scripts de infra (pmw.ps1)
#   C:\inetpub\wwwroot\PMW-Bkps → backups de atualização
# ============================================================

param(
    [string]$Comando = "help",
    [string]$Pasta = ""    # opcional: diretório da aplicação
)

$PMW_TOOLS = if ($PSScriptRoot) { $PSScriptRoot } else { "C:\inetpub\wwwroot\PMW-Tools" }
$CONFIG_FILE = Join-Path $PMW_TOOLS "pmw-dir.txt"
$REPO      = "wallaceSW11/ProjectManagerWeb"

# Detecta o diretório da aplicação
function Get-PmwDir {
    # 1. Se foi passado como parâmetro, salva e usa
    if ($Pasta -and (Test-Path $Pasta)) {
        $Pasta | Out-File -FilePath $CONFIG_FILE -Encoding utf8 -Force
        return $Pasta
    }

    # 2. Tenta ler do arquivo de configuração
    if (Test-Path $CONFIG_FILE) {
        $dir = Get-Content $CONFIG_FILE -Raw | ForEach-Object { $_.Trim() }
        if ($dir -and (Test-Path $dir)) { return $dir }
    }

    # 3. Tenta detectar em locais comuns
    $candidatos = @(
        "C:\inetpub\wwwroot\PMW",
        "C:\PMW",
        "C:\wwwroot\PMW",
        "$env:USERPROFILE\PMW"
    )
    foreach ($c in $candidatos) {
        # Novo layout: executável na raiz
        if (Test-Path (Join-Path $c "ProjectManagerWeb.exe")) {
            $c | Out-File -FilePath $CONFIG_FILE -Encoding utf8 -Force
            return $c
        }
        # Fallback: layout antigo (dentro de backend\)
        if (Test-Path (Join-Path $c "backend\ProjectManagerWeb.exe")) {
            $c | Out-File -FilePath $CONFIG_FILE -Encoding utf8 -Force
            return $c
        }
    }

    # 4. Não encontrou
    Write-Host "❌ PMW não encontrado. Informe o caminho:" -ForegroundColor Red
    Write-Host "   .\pmw.ps1 start -Pasta ""C:\inetpub\wwwroot\PMW""" -ForegroundColor Yellow
    return $null
}

$PMW_DIR = Get-PmwDir

function Start-PMW {
    $dir = Get-PmwDir
    if (-not $dir) { return }
    $exe = Join-Path $dir "ProjectManagerWeb.exe"
    if (-not (Test-Path $exe)) {
        Write-Host "❌ executável não encontrado em $dir" -ForegroundColor Red
        return
    }
    $proc = Get-Process -Name "ProjectManagerWeb" -ErrorAction SilentlyContinue
    if ($proc) {
        Write-Host "⚠️  PMW já está em execução (PID $($proc.Id))" -ForegroundColor Yellow
        return
    }
    Start-Process -FilePath $exe -WindowStyle Hidden -WorkingDirectory $dir
    Write-Host "✅ PMW iniciado. Acesse http://localhost:2025" -ForegroundColor Green
}

function Stop-PMW {
    $proc = Get-Process -Name "ProjectManagerWeb" -ErrorAction SilentlyContinue
    if (-not $proc) {
        Write-Host "⚠️  PMW não está em execução" -ForegroundColor Yellow
        return
    }
    Stop-Process -Name "ProjectManagerWeb" -Force
    Write-Host "✅ PMW parado." -ForegroundColor Green
}

function Restart-PMW {
    Stop-PMW
    Start-Sleep -Seconds 2
    Start-PMW
}

function Status-PMW {
    $dir = Get-PmwDir
    $proc = Get-Process -Name "ProjectManagerWeb" -ErrorAction SilentlyContinue
    if ($proc) {
        Write-Host "✅ PMW em execução (PID $($proc.Id))" -ForegroundColor Green
        Write-Host "   Acesse: http://localhost:2025"
    } else {
        Write-Host "❌ PMW não está em execução" -ForegroundColor Red
    }
}

function Garantir-RegraFirewall {
    try {
        if (-not (Get-NetFirewallRule -DisplayName "PMW" -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName "PMW" -Direction Inbound -Protocol TCP -LocalPort 2025 -Action Allow -Profile Private,Domain -ErrorAction Stop | Out-Null
            Write-Host "   Regra de firewall 'PMW' criada (porta 2025, redes privadas/domínio)"
        }
    } catch {
        Write-Host "⚠️  Não foi possível configurar a regra de firewall (execute como Administrador se precisar de acesso pela rede): $_" -ForegroundColor Yellow
    }
}

function Install-PMW {
    Write-Host "🔧 Configurando infraestrutura do PMW..." -ForegroundColor Cyan

    $dir = Get-PmwDir
    if (-not $dir) {
        Write-Host "   Informe o diretório da aplicação:" -ForegroundColor Yellow
        Write-Host "   .\pmw.ps1 install -Pasta ""C:\inetpub\wwwroot\PMW""" -ForegroundColor Yellow
        return
    }

    # Cria o diretório da aplicação se não existir
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        Write-Host "   Diretório criado: $dir"
    }

    if (-not (Test-Path $PMW_TOOLS)) { New-Item -ItemType Directory -Path $PMW_TOOLS -Force | Out-Null }

    $pastaPai = Split-Path $dir -Parent
    $pmwBkps = Join-Path $pastaPai "PMW-Bkps"
    if (-not (Test-Path $pmwBkps)) { New-Item -ItemType Directory -Path $pmwBkps -Force | Out-Null }

    # Copia scripts de infra para PMW_TOOLS
    $infraDir = Join-Path $dir "infra"
    if (-not (Test-Path $infraDir)) {
        Write-Host "   Diretório infra não encontrado em $dir" -ForegroundColor Yellow
        return
    }
    Copy-Item "$infraDir\pmw.ps1" $PMW_TOOLS -Force
    Copy-Item "$infraDir\pmw-start.vbs" $PMW_TOOLS -Force
    Copy-Item "$infraDir\pmw-start.bat" $PMW_TOOLS -Force
    Write-Host "   Scripts copiados para $PMW_TOOLS"

    # Salva o diretório da aplicação
    $dir | Out-File -FilePath $CONFIG_FILE -Encoding utf8 -Force

    # Adiciona ao PATH do usuário
    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    if ($userPath -notlike "*$PMW_TOOLS*") {
        [Environment]::SetEnvironmentVariable("Path", "$userPath;$PMW_TOOLS", "User")
        Write-Host "   Diretório $PMW_TOOLS adicionado ao PATH do usuário"
        Write-Host "   Reabra o terminal para usar o comando 'pmw'"
    }

    # Libera a porta no firewall para acesso pela rede (IP fixo)
    Garantir-RegraFirewall

    Write-Host ""
    Write-Host "✅ PMW instalado em $dir" -ForegroundColor Green
    Write-Host "   Scripts de infra em $PMW_TOOLS"
    Write-Host "   Backups em $pmwBkps"
    Write-Host ""
    Write-Host "   Use 'pmw start' para iniciar."
    Write-Host "   Ou: powershell -File ""$PMW_TOOLS\pmw.ps1"" start"
}

function Update-PMW {
    $ErrorActionPreference = "Stop"
    $ProgressPreference = "SilentlyContinue"
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Write-Host "🔄 Atualizando PMW..." -ForegroundColor Cyan

    $dir = Get-PmwDir
    if (-not $dir) { return }

    $tempZip = "$env:TEMP\PMW_update.zip"
    $tempDir = "$env:TEMP\PMW_update"
    $appBkp = $null
    $backupConcluido = $false
    $servicoParado = $false

    try {
        # Buscar último release antes de parar o serviço
        $apiUrl = "https://api.github.com/repos/$REPO/releases/latest"
        Write-Host "   Buscando último release..."
        $release = Invoke-RestMethod -Uri $apiUrl -Headers @{ "User-Agent" = "PMW-Updater" } -TimeoutSec 60

        $versao = $release.tag_name
        $asset = $release.assets | Where-Object { $_.name -like "PMW_Windows_*.zip" } | Select-Object -First 1

        if (-not $asset) {
            throw "Nenhum artefato Windows encontrado no release $versao"
        }

        Write-Host "   Versão: $versao"
        Write-Host "   Arquivo: $($asset.name)"

        # Baixar e extrair antes de parar o serviço
        Write-Host "   Baixando..."
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tempZip -Headers @{ "User-Agent" = "PMW-Updater" } -TimeoutSec 300

        if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force }
        Expand-Archive -Path $tempZip -DestinationPath $tempDir -Force

        # Para apenas o executável deste diretório de instalação
        $exeAlvo = Join-Path $dir "ProjectManagerWeb.exe"
        $procs = Get-Process -Name "ProjectManagerWeb" -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exeAlvo }
        if ($procs) {
            foreach ($p in $procs) {
                Stop-Process -Id $p.Id -Force
            }
            Write-Host "   PMW parado."
            $servicoParado = $true
            Start-Sleep -Seconds 2
        }

        # Backup com data/hora
        $dataHora = Get-Date -Format "yyyyMMdd_HHmmss"
        $pastaPai = Split-Path $dir -Parent
        $pmwBkps = Join-Path $pastaPai "PMW-Bkps"
        if (-not (Test-Path $pmwBkps)) { New-Item -ItemType Directory -Path $pmwBkps -Force | Out-Null }
        $backupDir = Join-Path $pmwBkps $dataHora
        $appBkp = Join-Path $backupDir "app"
        $bancoBkp = Join-Path $backupDir "banco"

        if (Test-Path $dir) {
            Write-Host "   Criando backup da aplicação em $appBkp ..."
            New-Item -ItemType Directory -Path $appBkp -Force | Out-Null
            Copy-Item -Path "$dir\*" -Destination $appBkp -Recurse -Force
            $backupConcluido = $true
        }

        $bancoOrigem = Join-Path $env:APPDATA "PMW\Banco"
        if (Test-Path $bancoOrigem) {
            Write-Host "   Criando backup do banco em $bancoBkp ..."
            New-Item -ItemType Directory -Path $bancoBkp -Force | Out-Null
            Copy-Item -Path "$bancoOrigem\*" -Destination $bancoBkp -Recurse -Force
        }

        Write-Host "   Backup concluído em $backupDir"

        # Copiar para destino (preserva appsettings.json se já existir)
        $appsettingsExiste = Test-Path (Join-Path $dir "appsettings.json")
        Write-Host "   Instalando em $dir..."
        Get-ChildItem -Path $tempDir | Where-Object { -not ($appsettingsExiste -and $_.Name -eq "appsettings.json") } | ForEach-Object {
            Copy-Item -Path $_.FullName -Destination $dir -Recurse -Force
        }

        # Atualiza scripts de infra
        $infraDir = Join-Path $tempDir "infra"
        if (Test-Path $infraDir) {
            if (-not (Test-Path $PMW_TOOLS)) { New-Item -ItemType Directory -Path $PMW_TOOLS -Force | Out-Null }
            foreach ($script in @("pmw.ps1", "pmw-start.vbs", "pmw-start.bat")) {
                $origemScript = Join-Path $infraDir $script
                if (Test-Path $origemScript) {
                    Copy-Item $origemScript $PMW_TOOLS -Force
                }
            }
            Remove-Item "$dir\infra" -Recurse -Force -ErrorAction SilentlyContinue
        }

        Write-Host "✅ Atualização concluída." -ForegroundColor Green

        # Garante a regra de firewall para acesso pela rede
        Garantir-RegraFirewall

        # Iniciar
        Start-PMW
    } catch {
        Write-Host "❌ Falha na atualização: $_" -ForegroundColor Red
        if ($servicoParado) {
            if ($backupConcluido -and $appBkp -and (Test-Path $appBkp)) {
                Write-Host "   Restaurando backup de $appBkp ..." -ForegroundColor Yellow
                Copy-Item -Path "$appBkp\*" -Destination $dir -Recurse -Force -ErrorAction SilentlyContinue
            }
            Write-Host "   Reiniciando versão anterior..." -ForegroundColor Yellow
            Start-PMW
        }
        exit 1
    } finally {
        Remove-Item $tempZip -Force -ErrorAction SilentlyContinue
        Remove-Item $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# ============================================================
switch ($Comando.ToLower()) {
    "start"   { Start-PMW }
    "stop"    { Stop-PMW }
    "restart" { Restart-PMW }
    "status"  { Status-PMW }
    "install" { Install-PMW }
    "update"  { Update-PMW }
    default {
        Write-Host ""
        Write-Host "PMW - Project Manager Web" -ForegroundColor Cyan
        Write-Host "Uso: pmw {comando}" -ForegroundColor White
        Write-Host ""
        Write-Host "   start     Inicia o serviço"
        Write-Host "   stop      Para o serviço"
        Write-Host "   restart   Reinicia o serviço"
        Write-Host "   status    Status do serviço"
        Write-Host "   install   Configura a infraestrutura"
        Write-Host "   update    Atualiza para o último release (com backup)"
        Write-Host ""
    }
}
