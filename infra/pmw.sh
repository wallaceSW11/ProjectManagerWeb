#!/bin/bash
# PMW - Project Manager Web - Script de gerenciamento
# Diretórios:
#   /opt/pmw          → aplicação (backup + frontend + dlls)
#   /opt/pmw-tools    → scripts de infra (pmw.sh, pmw.service)
#   /opt/pmw-bkps     → backups de atualização
#   O script em /opt/pmw-tools/pmw.sh gerencia a aplicação em /opt/pmw

PMW_DIR="/opt/pmw"
PMW_TOOLS="/opt/pmw-tools"
PMW_BKPS="/opt/pmw-bkps"
SERVICE_NAME="pmw"

case "$1" in
  start)
    systemctl --user start $SERVICE_NAME
    echo "PMW iniciado. Acesse http://localhost:2025"
    ;;

  stop)
    systemctl --user stop $SERVICE_NAME
    echo "PMW parado."
    ;;

  restart)
    systemctl --user restart $SERVICE_NAME
    echo "PMW reiniciado."
    ;;

  status)
    systemctl --user status $SERVICE_NAME
    ;;

  logs)
    journalctl --user -u $SERVICE_NAME -f
    ;;

  install)
    echo "Instalando PMW..."

    # Cria diretório da aplicação
    sudo mkdir -p "$PMW_DIR"
    sudo chown "$USER:$USER" "$PMW_DIR"

    # Cria diretório de tools (scripts de infra)
    sudo mkdir -p "$PMW_TOOLS"
    sudo chown "$USER:$USER" "$PMW_TOOLS"

    # Cria diretório de backups
    sudo mkdir -p "$PMW_BKPS"
    sudo chown "$USER:$USER" "$PMW_BKPS"

    # Copia scripts de infra para PMW_TOOLS
    SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
    cp "$SCRIPT_DIR/pmw.service" "$PMW_TOOLS/"
    cp "$SCRIPT_DIR/pmw.sh" "$PMW_TOOLS/"

    # Ajusta permissões dos scripts
    chmod +x "$PMW_TOOLS/pmw.sh"

    # Cria link simbólico para o comando pmw (recria se perdido)
    sudo ln -sf "$PMW_TOOLS/pmw.sh" /usr/local/bin/pmw

    # Instala o systemd service
    mkdir -p ~/.config/systemd/user/
    cp "$PMW_TOOLS/pmw.service" ~/.config/systemd/user/
    systemctl --user daemon-reload
    systemctl --user enable $SERVICE_NAME

    echo "PMW instalado em $PMW_DIR"
    echo "Scripts de infra em $PMW_TOOLS"
    echo "Backups em $PMW_BKPS"
    echo "Use 'pmw start' para iniciar."
    ;;

  update)
    echo "Atualizando PMW..."

    for dep in curl unzip; do
      if ! command -v "$dep" >/dev/null 2>&1; then
        echo "Erro: dependência obrigatória '$dep' não encontrada."
        exit 1
      fi
    done

    REPO_URL="wallaceSW11/ProjectManagerWeb"
    API_URL="https://api.github.com/repos/$REPO_URL/releases/latest"

    echo "Buscando último release..."
    LATEST_JSON=$(curl -fsSL --connect-timeout 15 --max-time 60 -H "User-Agent: PMW-Updater" "$API_URL") || {
      echo "Erro: falha ao consultar o último release no GitHub."
      exit 1
    }

    if command -v python3 >/dev/null 2>&1; then
      LATEST_URL=$(printf '%s' "$LATEST_JSON" | python3 -c '
import json, sys
data = json.load(sys.stdin)
for asset in data.get("assets", []):
    nome = asset.get("name", "")
    if "PMW_Linux_" in nome and nome.endswith(".zip"):
        print(asset.get("browser_download_url", ""))
        break
')
      LATEST_TAG=$(printf '%s' "$LATEST_JSON" | python3 -c 'import json, sys; print(json.load(sys.stdin).get("tag_name", ""))')
    else
      LATEST_URL=$(printf '%s' "$LATEST_JSON" | grep -oE '"browser_download_url"\s*:\s*"[^"]*PMW_Linux_[^"]*\.zip"' | head -1 | cut -d '"' -f 4)
      LATEST_TAG=$(printf '%s' "$LATEST_JSON" | grep -oE '"tag_name"\s*:\s*"[^"]*"' | head -1 | cut -d '"' -f 4)
    fi

    if [ -z "$LATEST_URL" ]; then
      echo "Erro: não foi possível obter a URL do release Linux."
      exit 1
    fi

    TMP_DIR=$(mktemp -d)
    STAGE_DIR="$TMP_DIR/app"
    mkdir -p "$STAGE_DIR"
    APP_BKP=""
    BACKUP_CONCLUIDO=0
    SERVICO_PARADO=0

    limpar_tmp() {
      rm -rf "$TMP_DIR"
    }

    restaurar_em_falha() {
      codigo=$?
      trap - ERR
      if [ "$SERVICO_PARADO" -eq 1 ]; then
        if [ "$BACKUP_CONCLUIDO" -eq 1 ] && [ -n "$APP_BKP" ] && [ -d "$APP_BKP" ]; then
          echo "Erro na atualização (código $codigo). Restaurando backup de $APP_BKP ..."
          rm -rf "$PMW_DIR"/* 2>/dev/null || true
          cp -a "$APP_BKP/." "$PMW_DIR/" 2>/dev/null || true
        fi
        echo "Reiniciando serviço anterior..."
        systemctl --user start "$SERVICE_NAME" 2>/dev/null || true
      fi
      exit "$codigo"
    }

    trap limpar_tmp EXIT
    trap restaurar_em_falha ERR

    echo "Versão encontrada: ${LATEST_TAG:-desconhecida}"
    echo "Baixando release..."
    curl -fsSL --connect-timeout 15 --max-time 300 -H "User-Agent: PMW-Updater" "$LATEST_URL" -o "$TMP_DIR/pmw.zip" || {
      echo "Erro: falha ao baixar o release."
      exit 1
    }

    echo "Validando pacote..."
    unzip -tq "$TMP_DIR/pmw.zip" >/dev/null || {
      echo "Erro: arquivo zip baixado está inválido ou corrompido."
      exit 1
    }

    echo "Descompactando em área temporária..."
    unzip -qo "$TMP_DIR/pmw.zip" -d "$STAGE_DIR" || {
      echo "Erro: falha ao descompactar o release."
      exit 1
    }

    # Para o serviço somente após baixar, validar e descompactar
    echo "Parando serviço..."
    systemctl --user stop "$SERVICE_NAME" 2>/dev/null || true
    SERVICO_PARADO=1

    # Backup da instalação atual com data e hora
    DATA_HORA=$(date +"%Y%m%d_%H%M%S")
    BACKUP_DIR="$PMW_BKPS/$DATA_HORA"
    APP_BKP="$BACKUP_DIR/app"
    BANCO_BKP="$BACKUP_DIR/banco"

    if [ -d "$PMW_DIR" ]; then
      echo "Criando backup da aplicação em $APP_BKP ..."
      mkdir -p "$APP_BKP"
      cp -a "$PMW_DIR/." "$APP_BKP/"
      BACKUP_CONCLUIDO=1
    fi

    BANCO_ORIGEM=""
    if [ -d "$HOME/.config/PMW/Banco" ]; then
      BANCO_ORIGEM="$HOME/.config/PMW/Banco"
    elif [ -d "$HOME/.local/share/PMW/Banco" ]; then
      BANCO_ORIGEM="$HOME/.local/share/PMW/Banco"
    fi

    if [ -n "$BANCO_ORIGEM" ] && [ -d "$BANCO_ORIGEM" ]; then
      echo "Criando backup do banco em $BANCO_BKP ..."
      mkdir -p "$BANCO_BKP"
      cp -a "$BANCO_ORIGEM/." "$BANCO_BKP/"
    fi

    echo "Backup concluído em $BACKUP_DIR"

    # Copia nova versão preservando appsettings.json existente
    echo "Instalando nova versão em $PMW_DIR ..."
    mkdir -p "$PMW_DIR"
    APPSETTINGS_PRESERVADO=""
    if [ -f "$PMW_DIR/appsettings.json" ]; then
      APPSETTINGS_PRESERVADO="$TMP_DIR/appsettings.json.bak"
      cp -a "$PMW_DIR/appsettings.json" "$APPSETTINGS_PRESERVADO"
    fi

    cp -a "$STAGE_DIR/." "$PMW_DIR/"

    if [ -n "$APPSETTINGS_PRESERVADO" ] && [ -f "$APPSETTINGS_PRESERVADO" ]; then
      cp -a "$APPSETTINGS_PRESERVADO" "$PMW_DIR/appsettings.json"
    fi

    # Ajusta permissão do executável
    echo "Ajustando permissões..."
    chmod +x "$PMW_DIR/ProjectManagerWeb" 2>/dev/null || true

    # Garante que o diretório de tools existe
    mkdir -p "$PMW_TOOLS"

    # Atualiza scripts de infra de forma atômica (evita auto-sobrescrita em execução)
    if [ -d "$PMW_DIR/infra" ]; then
      echo "Atualizando scripts de infra em $PMW_TOOLS ..."
      if [ -f "$PMW_DIR/infra/pmw.service" ]; then
        cp "$PMW_DIR/infra/pmw.service" "$PMW_TOOLS/pmw.service.new"
        mv -f "$PMW_TOOLS/pmw.service.new" "$PMW_TOOLS/pmw.service"
      fi
      if [ -f "$PMW_DIR/infra/pmw.sh" ]; then
        cp "$PMW_DIR/infra/pmw.sh" "$PMW_TOOLS/pmw.sh.new"
        chmod +x "$PMW_TOOLS/pmw.sh.new"
        mv -f "$PMW_TOOLS/pmw.sh.new" "$PMW_TOOLS/pmw.sh"
      fi
      rm -rf "$PMW_DIR/infra"
    fi

    # Atualiza o systemd service
    mkdir -p ~/.config/systemd/user/
    cp "$PMW_TOOLS/pmw.service" ~/.config/systemd/user/
    systemctl --user daemon-reload

    # Recria o link simbólico se não existir e houver terminal interativo
    if [ ! -L "/usr/local/bin/pmw" ]; then
      if [ -t 0 ]; then
        sudo ln -sf "$PMW_TOOLS/pmw.sh" /usr/local/bin/pmw || echo "Aviso: não foi possível recriar /usr/local/bin/pmw."
      else
        echo "Aviso: link /usr/local/bin/pmw ausente. Execute: sudo ln -sf \"$PMW_TOOLS/pmw.sh\" /usr/local/bin/pmw"
      fi
    fi

    echo "Iniciando serviço..."
    systemctl --user start "$SERVICE_NAME"

    SERVICO_ATIVO=0
    for _ in $(seq 1 10); do
      sleep 1
      if systemctl --user is-active --quiet "$SERVICE_NAME"; then
        SERVICO_ATIVO=1
        break
      fi
    done

    if [ "$SERVICO_ATIVO" -eq 1 ]; then
      trap - ERR
      echo "Atualização concluída e PMW reiniciado."
    else
      echo "Erro: serviço não ficou ativo após atualização. Restaurando backup..."
      restaurar_em_falha
    fi
    ;;

  *)
    echo "Uso: pmw {start|stop|restart|status|logs|install|update}"
    exit 1
    ;;

esac
