# Fluxo: Configuração, Plataforma, Terminais, Versão e Migrations

Camada transversal do PMW responsável por configurações globais, persistência multiplataforma, abstração de shell/terminais (Windows e Linux), detecção de features por SO, atualização automática e migrations dos arquivos JSON.

## 1. Persistência e Ambientes (`PathHelper` + `Program.cs`)

Todos os arquivos JSON residem sob `SpecialFolder.ApplicationData/PMW/`:
- **Windows**: `%APPDATA%\PMW\Banco` (prod) | `%APPDATA%\PMW\Banco_Dev` (dev)
- **Linux**: `~/.config/PMW/Banco` (prod) | `~/.config/PMW/Banco_Dev` (dev)

Em `Development` (`Program.cs`): se `Banco_Dev/repositorios.json` não existir e a pasta `Banco/` de produção existir, o startup copia recursivamente os dados de `Banco/` para `Banco_Dev/` para facilitar testes sem corromper produção.

Arquivos mantidos em `{BancoPath}`:
```
repositorios.json
Configuracao.json
IDEs.json
SiteIIS.json
pastas.json
migrations.json
uso/uso-YYYY-MM-DD.jsonl
uso/relatorios/relatorio-uso-YYYY-MM-DD.html
deploy-logs/deploy_{Site}_{timestamp}.ps1
```

## 2. Configurações Globais (`/api/configuracoes`)

Controller: `ConfiguracaoController.cs` | Service: `ConfiguracaoService.cs`

### Estrutura (`ConfiguracaoRequestDTO`)
- `DiretorioRaiz`: pasta raiz onde ficam os projetos clonados
- `PerfisVSCode`: perfis de IDE cadastrados
- `DiretoriosOcultos`: caminhos ocultos na tela de Pastas
- `CLIs` (`json: "clis"`): CLIs configuradas (ex.: Kiro, Claude, OpenCode)
- `TerminalLinux`: emulador escolhido no Linux (`"ptyxis"` padrão ou `"ghostty"`)
- `PastasCentralizadoras`: subpastas que geram abas em Pastas e ajustam `diretorioRaiz` no Clone
- `UsoRecursos`: `{ Ativo, LimiarCpuPercentual, IntervaloRegistroSegundos, RetencaoDias }`

### Comportamentos importantes
- `ConfiguracaoService` mantém cache em memória de **30 segundos** (`ObterConfiguracaoEmCacheAsync` / `ConfiguracaoEmCache`), usado por `UsoRecursosService` para não ler disco a cada segundo.
- Ao salvar (`POST /api/configuracoes`), o controller chama `shellProvider.RecarregarTerminal()` para refletir troca de terminal Linux sem reiniciar o backend.
- `GET /api/configuracoes/perfis-ide?ide=vs code|kiro` detecta perfis reais instalados no SO.
- `PUT /api/configuracoes/perfis/{nomeAntigo}` renomeia o perfil tanto em `Configuracao.json` quanto em `repositorios.json`.

### Endpoints
```
GET    /api/configuracoes
POST   /api/configuracoes
GET    /api/configuracoes/caminho-banco
GET    /api/configuracoes/perfis-ide?ide=...
PUT    /api/configuracoes/perfis/{nomeAntigo}
POST   /api/configuracoes/pastas-centralizadoras
PUT    /api/configuracoes/pastas-centralizadoras/{nomeAntigo}
DELETE /api/configuracoes/pastas-centralizadoras/{nome}
```

## 3. Abstração de Shell e Terminais (`/api/terminal`)

- `IShellProvider` registrado por SO em `Program.cs`:
  - **Windows**: `WindowsShellProvider` (PowerShell / Windows Terminal)
  - **Linux**: `LinuxShellProvider` + `TerminalEmulatorFactory` (`PtyxisTerminal` padrão, `GhosttyTerminal`), `ScriptTerminalPosix`, `ShellPosix` e `AmbienteGrafico` (detalhes em `docs/arquitetura-terminais-linux.md`).
- `GET /api/terminal/perfis` (`TerminalController` → `TerminalService`) retorna os perfis de terminal disponíveis no SO atual.

## 4. Versão, Features por SO e Auto-Update (`/api/versao`)

Controller: `VersaoController.cs` | Service: `VersaoService.cs`

```
GET  /api/versao                      → consulta GitHub Releases (cache 1h) e compara com versão do assembly
GET  /api/versao/compilacao           → data de compilação do assembly
POST /api/versao/atualizar-aplicacao  → dispara `pmw update` (cmd/pwsh no Windows; nohup bash no Linux)
GET  /api/versao/features             → { iis, deploy, terminalProfiles, os: "windows"|"linux" }
```

No frontend:
- `useFeaturesStore` (`stores/features.ts`) carrega `/api/versao/features` no `onMounted` de `App.vue` e controla a visibilidade de recursos específicos de Windows (IIS/Deploy) e Linux (seletor de terminal).
- `useVersaoStore` (`stores/useVersaoStore.ts`) verifica atualizações a cada 1h e `App.vue` faz polling em `/api/versao` até o servidor reiniciar após acionar `Atualizar agora`.
- O navbar (`App.vue`, ao lado de **IDEs**) e `ConfiguracaoView.vue` oferecem atalho para `ModalHistoricoComandos.vue` (modal tela cheia com filtro de data padrão na data atual, pesquisa textual e cópia da linha via `GET /api/comandos/historico`, com `GH_TOKEN`/segredos mascarados). O navbar também oferece atalho para `ModalRelatorioConsumo.vue` (seleção de data e geração via `useUsoStore`).

## 5. Migrations JSON (`MigrationService`)

Executadas automaticamente no startup (`Program.cs`) via `MigrationService.ExecuteMigrationsAsync()` e registradas em `migrations.json` (sem EF Core).
Migrations existentes: `001_AddIDEs` até `007_ReindexarIndices`.
Nova migration: criar `Migration_00X_Nome()` em `MigrationService.cs` e registrar em `ExecuteMigrationsAsync()`.

## Arquivos envolvidos

```
backend/Program.cs
backend/src/Utils/PathHelper.cs
backend/src/Utils/IShellProvider.cs, LinuxShellProvider.cs, WindowsShellProvider.cs, ShellPosix.cs, AmbienteGrafico.cs
backend/src/Utils/Terminais/*.cs
backend/src/Controllers/ConfiguracaoController.cs, TerminalController.cs, VersaoController.cs
backend/src/Services/ConfiguracaoService.cs, TerminalService.cs, VersaoService.cs, MigrationService.cs
backend/src/DTOs/ConfiguracaoRequestDTO.cs, VersaoResponseDTO.cs, MigrationDTO.cs
frontend/src/views/ConfiguracaoView.vue
frontend/src/components/configuracao/ModalHistoricoComandos.vue, ModalRelatorioConsumo.vue
frontend/src/App.vue
frontend/src/stores/configuracao.ts, features.ts, useVersaoStore.ts
frontend/src/services/ConfiguracaoService.ts, TerminalService.ts, VersaoService.ts
frontend/src/models/ConfiguracaoModel.ts
```
