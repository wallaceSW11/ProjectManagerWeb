# ProjectManagerWeb (PMW)

[![CI](https://github.com/wallaceSW11/ProjectManagerWeb/actions/workflows/ci.yml/badge.svg)](https://github.com/wallaceSW11/ProjectManagerWeb/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/wallaceSW11/ProjectManagerWeb?label=release)](https://github.com/wallaceSW11/ProjectManagerWeb/releases/latest)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4)
![Vue 3](https://img.shields.io/badge/Vue-3-42B883)
![Plataformas](https://img.shields.io/badge/plataformas-Windows%20%7C%20Linux-333333)

> Hub desktop-web local para o dia a dia de desenvolvimento em **Windows** e **Linux** — do clone inteligente em pastas isoladas por tarefa à execução paralela de projetos, abertura de IDEs/CLIs, deploy no IIS e monitoramento de máquina em tempo real.

![Tela principal do PMW — Pastas e execução rápida](pmw.png)

---

## Sumário

- [Por que o PMW existe](#por-que-o-pmw-existe)
- [Fluxo no dia a dia](#fluxo-no-dia-a-dia)
- [Principais recursos](#principais-recursos)
- [Monitoramento em tempo real e relatórios de uso](#monitoramento-em-tempo-real-e-relatórios-de-uso)
- [Instalação rápida](#instalação-rápida)
  - [Linux](#linux)
  - [Windows](#windows)
- [Arquitetura e stack](#arquitetura-e-stack)
- [Desenvolvimento local](#desenvolvimento-local)
- [CI/CD e releases](#cicd-e-releases)
- [Licença](#licença)

---

## Por que o PMW existe

Quem trabalha diariamente com múltiplos repositórios, frontends, backends e contextos diferentes (trabalho, clientes, projetos pessoais) perde tempo demais repetindo os mesmos passos toda manhã: abrir terminais, navegar até diretórios, trocar branches, lembrar comandos de start/build, abrir a IDE no perfil certo e acompanhar o consumo da máquina.

O **ProjectManagerWeb** nasceu para eliminar esse atrito e hoje é usado diariamente em notebooks **Windows** e **Linux** — em evolução contínua, mas já consolidado no fluxo real de trabalho:

- **2 cliques para subir o ambiente**: selecione a pasta, aplique um perfil de marcação (ou ative os switches desejados) e execute frontend, backend, IDE e CLI em paralelo.
- **Clones isolados por tarefa**: cada demanda ganha seu próprio diretório dentro da pasta centralizadora do contexto (`pessoal`, cliente, empresa), permitindo alternar entre tarefas sem `git stash` nem conflito de branches.
- **100% local e autocontido**: sem nuvem, sem autenticação, sem banco relacional e sem necessidade de instalar .NET runtime. Roda na própria máquina, persiste configurações em JSON e pode ser instalado como **PWA**.

---

## Fluxo no dia a dia

1. **Cadastre seus repositórios uma única vez** com subprojetos, comandos (`Instalar`, `Iniciar`, `Buildar`), IDE/perfil padrão, menus rápidos, perfis de marcação e prefixos de código de tarefa.
2. **Clone uma nova tarefa em segundos**: copie o código da tarefa (ex.: `PMW123`) e abra **Clonar**. O PMW lê a área de transferência, identifica o repositório, aponta para a pasta centralizadora correta, cria o diretório isolado `{Codigo}_{Descricao}`, faz clone rápido (`--filter=blob:none --single-branch`), baixa repositórios agregados e cria a branch de trabalho.
3. **Suba o projeto com 2 cliques**: na tela **Pastas**, selecione o diretório, escolha um **Perfil de marcação** (ou marque manualmente os comandos) e clique em **Executar** — front, back, IDE e CLI de IA sobem juntos.
4. **Acompanhe a máquina sem sair do foco**: abra `/monitoramento` no computador ou no celular conectado à mesma rede para monitorar CPU, RAM, disco, rede e top processos em tempo real.

---

## Principais recursos

### Pastas, perfis de marcação e execução em lote

- Descoberta automática dos diretórios sob a pasta raiz configurada, organizados em abas por **pastas centralizadoras** (ex.: `pessoal`, clientes, empresas).
- Fixação de pastas no topo, reordenação drag-and-drop, busca por código/descrição, ocultação e restauração.
- **Perfis de marcação**: pré-configure conjuntos de ações (`Instalar`, `Iniciar`, `Buildar`, `Abrir na IDE`, `Abrir CLI`) com opção de disparar a execução automaticamente ao selecionar o perfil.
- **Menus rápidos por repositório**: copie arquivos de configuração (com suporte a `IgnorarGit` via `skip-worktree`, reversível pela interface), copie pastas ou execute comandos avulsos.
- Integração com **gestor de tarefas** (Jira, YouTrack etc.): o card da pasta exibe link direto e cópia rápida da URL da tarefa.

### Clone inteligente e gestão de repositórios

- Leitura automática do clipboard e autopreenchimento a partir das iniciais de **códigos de tarefa** cadastrados.
- **Clone rápido por padrão** (`--filter=blob:none --single-branch`), com opção de histórico completo, fetch de branches adicionais e comando pós-clone.
- **Repositórios agregados**: clona automaticamente repositórios dependentes dentro do mesmo diretório de trabalho e exibe todos os subprojetos no mesmo card.
- Credenciais isoladas por repositório: chave SSH dedicada (`GIT_SSH_COMMAND`) e token do GitHub (`GH_TOKEN`), além de suporte a subdiretórios em monorepos.

### IDEs, terminais e CLIs de IA

- Cadastro livre de IDEs (VS Code, Kiro, Delphi ou qualquer ferramenta acionável via CLI), com detecção automática de perfis (`--profile`) para VS Code e Kiro.
- Abertura integrada de CLIs de IA configuráveis (Open Code, Claude Code, Kiro CLI) com argumentos complementares por repositório.
- Abstração nativa de shell por sistema operacional:
  - **Windows**: Windows Terminal (`wt.exe`) + PowerShell.
  - **Linux**: escolha entre **Ptyxis** (com leitura automática de perfis via `dconf`) e **Ghostty**, recarregável em tempo de execução pela tela de configurações.

### Sites IIS e deploy automatizado *(Windows)*

- Controle direto de sites reais do IIS via `appcmd.exe` (listar, iniciar, parar e reiniciar).
- Pipeline de deploy com um clique: executa o build/publish de cada pasta configurada, para o site e os Application Pools, cria **backup com timestamp** da pasta atual (sem sobrescrever destrutivamente), copia os novos artefatos, recicla os pools e salva o script/log em `deploy-logs/`.
- A interface detecta automaticamente o sistema operacional (`/api/versao/features`) e exibe os módulos de IIS/Deploy apenas no Windows.

---

## Monitoramento em tempo real e relatórios de uso

> Sabe aquele celular antigo guardado no fundo da gaveta? Conecte-o na mesma rede, acesse o IP da sua máquina (`http://<IP-da-maquina>:2025`) e transforme o aparelho em um painel dedicado na sua mesa para monitorar o uso da máquina em tempo real.

O módulo `/monitoramento` exibe a telemetria completa direto no navegador — no computador ou no celular em modo paisagem — com redirecionamento automático para `/monitoramento` ao abrir pelo celular.

![Painel PMW Monitor exibido no celular em modo paisagem](monitoramento.png)

| Top Processos — CPU | Top Processos — Memória |
| :---: | :---: |
| ![Modal de top 10 processos por CPU](monitoramento_cpu.png) | ![Modal de top 10 processos por memória](monitoramento_ram.png) |

### Destaques do módulo

- **Painel estilo cockpit**: conta-giros animados para CPU e RAM (com animação de varredura ao abrir e transições suaves via CSS) e bloco central com Sistema Operacional, Disco, Swap *(Linux)* e Rede.
- **Métricas em tempo real (1 snapshot/s via WebSocket)**:
  - **CPU**: percentual de uso, temperatura e frequência atual.
  - **Memória**: percentual, GB em uso/total, velocidade da RAM (MHz/MT/s) e uso de Swap no Linux.
  - **Disco**: espaço livre/utilizado, temperatura, leitura/escrita (bytes/s), atividade (%) e latência de leitura (ms).
  - **Rede**: taxas de upload e download.
- **Top 10 processos sob demanda**: toque ou clique no conta-giros de **CPU** ou **RAM** para abrir o ranking atualizado a cada 2 segundos.
- **Pensado para celular na rede local**: acessos vindos de dispositivos móveis à raiz `/` são redirecionados automaticamente para `/monitoramento`, com entrada automática em tela cheia (ou no primeiro toque, conforme a política do navegador).
- **Consumo zero quando ocioso e zero drivers externos**:
  - A coleta só é executada enquanto existir ao menos um cliente conectado via WebSocket; ao encerrar a última conexão, o timer é interrompido.
  - **Linux**: leitura direta via `/proc` (`/proc/stat`, `/proc/meminfo`, `/proc/diskstats`), `/sys` (`thermal`/`hwmon`) e SPD DDR4 via `sysfs`.
  - **Windows**: `PerformanceCounter` (`% Processor Utility`, mesma métrica do Gerenciador de Tarefas), `GlobalMemoryStatusEx`, ACPI nativo via WMI para temperatura (sem driver de terceiros — exibe `--` quando o hardware não expõe o sensor) e IOCTL nativo de disco (`IOCTL_STORAGE_QUERY_PROPERTY` e `IOCTL_DISK_PERFORMANCE`).
- **Registro de picos e relatórios HTML** *(opcional)*:
  - Configurável em **Configurações → Monitoramento** (ativação, limiar de CPU %, intervalo de amostragem e retenção em dias).
  - Persiste amostras acima do limiar em arquivos diários JSONL (`uso/uso-YYYY-MM-DD.jsonl`), enriquecidos com o Top 10 de processos e o consumo do próprio PMW.
  - Gera **relatórios HTML standalone** por dia, consolidando episódios de pico e ranking de processos, abrindo o arquivo diretamente no navegador.

---

## Instalação rápida

O PMW é distribuído como pacote **self-contained** — não é necessário instalar o .NET runtime. Em produção, a aplicação roda na porta **`2025`** e verifica novos releases automaticamente pela barra superior, permitindo atualizar pela própria interface ou pelo comando `pmw update` (sempre com backup automático dos binários e dos dados JSON).

### Linux

```bash
curl -sL https://raw.githubusercontent.com/wallaceSW11/ProjectManagerWeb/main/bootstrap.sh | bash
```

O script verifica dependências (`curl`, `unzip`, `git`), baixa o último release, instala os binários em `/opt/pmw`, os scripts em `/opt/pmw-tools`, configura o serviço `systemd --user` e cria o comando global `pmw`.

```bash
pmw start     # Inicia o serviço systemd
pmw stop      # Para o serviço
pmw restart   # Reinicia o serviço
pmw status    # Exibe status do serviço
pmw logs      # Acompanha logs em tempo real (journalctl)
pmw update    # Faz backup (app + Banco) e atualiza para o último release
```

Acesse: [http://localhost:2025](http://localhost:2025)

### Windows

Execute no **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/wallaceSW11/ProjectManagerWeb/main/bootstrap.ps1 -OutFile "$env:TEMP\bootstrap.ps1"; & "$env:TEMP\bootstrap.ps1"
```

Por padrão a instalação ocorre em `C:\inetpub\wwwroot\PMW` (aceita `-Pasta "C:\outro\caminho"`), solicita elevação administrativa automaticamente quando necessário, cria a regra de firewall para a porta `2025` (permitindo acesso do celular na rede local) e registra o comando global `pmw`.

```powershell
pmw start     # Inicia o PMW em segundo plano (sem janela de console)
pmw stop      # Para o PMW
pmw restart   # Reinicia o PMW
pmw status    # Mostra se está em execução e o PID
pmw update    # Faz backup (app + Banco) e atualiza para o último release
```

Acesse: [http://localhost:2025](http://localhost:2025)

---

## Arquitetura e stack

| Camada | Tecnologias |
| --- | --- |
| **Frontend** | Vue 3, TypeScript, Vuetify 3, Pinia, Vue Router, Axios, Vite, `vite-plugin-pwa`, pnpm |
| **Backend** | .NET 9, ASP.NET Core (REST + WebSockets + SPA estática embarcada) |
| **Testes** | xUnit, FluentAssertions, NSubstitute, Coverlet |
| **Persistência** | Arquivos JSON com controle de concorrência (`SemaphoreSlim`) e migrations próprias no startup |
| **Infraestrutura** | Linux: `systemd --user` + Bash (`/opt/pmw-tools`) · Windows: PowerShell + VBS (`PMW-Tools`) |

### Persistência local

Todos os dados ficam em arquivos JSON (`repositorios.json`, `pastas.json`, `IDEs.json`, `SiteIIS.json`, `Configuracao.json`, `migrations.json` e subpastas `uso/` e `deploy-logs/`):

| Ambiente | Linux | Windows |
| --- | --- | --- |
| **Produção** | `~/.config/PMW/Banco` | `%APPDATA%\PMW\Banco` |
| **Desenvolvimento** | `~/.config/PMW/Banco_Dev` | `%APPDATA%\PMW\Banco_Dev` |

> Em `Development`, se `Banco_Dev` ainda não existir e `Banco` existir, o backend copia automaticamente os dados de produção para `Banco_Dev` no startup — permitindo testar alterações sem risco de corromper sua base real.

### Estrutura do repositório

```text
ProjectManagerWeb/
├── frontend/                   # SPA Vue 3 + TypeScript + Vuetify 3 + Pinia (PWA)
│   └── src/
│       ├── views/              # Pastas, Repositórios, IDEs, Sites IIS, Configuração, Monitoramento
│       ├── components/         # Componentes organizados por domínio
│       ├── stores/             # Pinia (Options API)
│       ├── services/           # Camada HTTP/WebSocket
│       ├── models/             # Models com constructor + toDTO()
│       ├── composables/        # Composables reutilizáveis
│       └── types/              # Interfaces TypeScript
├── backend/                    # API .NET 9 (serve também o frontend buildado em produção)
│   ├── src/
│   │   ├── Controllers/        # Endpoints REST e WebSocket
│   │   ├── Services/           # Regras de negócio, JsonServices, Deploy IIS, Monitoramento e Uso
│   │   ├── DTOs/               # Contratos de entrada e saída
│   │   └── Utils/              # PathHelper, IShellProvider (Windows/Linux) e emuladores de terminal
│   └── tests/                  # Suíte de testes unitários xUnit
├── infra/                      # Scripts de instalação, serviço systemd e gestão Windows/Linux
├── docs/                       # Documentação técnica aprofundada por plataforma
├── .github/workflows/          # CI, validação de infra e release automatizado
├── bootstrap.sh                # Instalador Linux
└── bootstrap.ps1               # Instalador Windows
```

### Documentação técnica complementar

- [docs/monitoramento-fluxo.md](docs/monitoramento-fluxo.md) — detalhes de coleta por plataforma (WMI, IOCTL, `/proc`, `/sys`, SPD DDR4) e registro de uso.
- [docs/arquitetura-terminais-linux.md](docs/arquitetura-terminais-linux.md) — arquitetura de emuladores Linux e guia para adicionar novos terminais.
- [infra/README.md](infra/README.md) — estrutura de diretórios e fluxos de instalação, atualização e backup.

---

## Desenvolvimento local

### Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 22+](https://nodejs.org/) e [pnpm 10+](https://pnpm.io/installation)
- IIS *(opcional, apenas para testar o módulo de deploy no Windows)*

### Executando o projeto

```bash
git clone https://github.com/wallaceSW11/ProjectManagerWeb.git
cd ProjectManagerWeb
```

Em dois terminais separados:

```bash
# Backend (http://localhost:2024)
dotnet run --project backend/ProjectManagerWeb.csproj
```

```bash
# Frontend (http://localhost:5173)
cd frontend
pnpm install
pnpm run dev
```

### Validação e testes

```bash
# Frontend — formatação e checagem de tipos
cd frontend
pnpm run format:check
pnpm run type-check
pnpm run build

# Backend — build e suíte de testes unitários
dotnet build backend/ProjectManagerWeb.csproj
dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj
```

---

## CI/CD e releases

Os workflows em [.github/workflows](.github/workflows) automatizam validação, testes e empacotamento multiplataforma:

- **Pull Requests (`ci.yml`)**: valida sintaxe de todos os scripts Bash e PowerShell (`validate-infra.yml`), executa `pnpm run build` (com `vue-tsc`), compila o backend e roda a suíte de testes .NET com publicação automática da **cobertura de linhas** no PR.
- **Push na `main` (`release.yml`)**: valida scripts de infra, incrementa automaticamente a versão em `frontend/package.json` e `backend/ProjectManagerWeb.csproj`, executa os testes, gera o build do frontend embarcado no backend, publica binários **self-contained** para `win-x64` e `linux-x64` e cria o release no GitHub com os artefatos `PMW_Windows_<versão>.zip` e `PMW_Linux_<versão>.zip`.

---

## Licença

Distribuído sob a licença **MIT**. Veja [LICENSE](LICENSE) para mais detalhes.
