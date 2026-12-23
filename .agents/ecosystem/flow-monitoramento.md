# Fluxo: Monitoramento da Máquina e Registro de Uso (`/monitoramento`)

Painel local acessível pela rede via WebSocket com 1 snapshot por segundo (coleta ativa apenas com cliente conectado), integrado ao subsistema opcional de registro de picos de uso de recursos e geração de relatórios HTML.
Detalhes de baixo nível por plataforma (WMI, ioctl, `/proc`, `/sys`): `docs/monitoramento-fluxo.md`.

## 1. Monitoramento em Tempo Real

### Arquitetura — backend

```
MonitoramentoController   → GET /api/monitoramento/ws (WebSocket)
                          → GET /api/monitoramento/processos/top/{cpu|ram}
MonitoramentoService      → singleton: sockets + PeriodicTimer (1s) + broadcast + hook para UsoRecursosService
ColetorComposto           → mescla snapshots (with { ... })
├── CpuRamColetor         → ICpuRamColetor → WindowsCpuRamColetor | LinuxCpuRamColetor
├── DiscoColetor          → disco da raiz do diretório de trabalho
├── DiscoIOColetor        → IDiscoIOColetor → WindowsDiscoIOColetor | LinuxDiscoIOColetor
└── RedeColetor           → IRedeColetor → WindowsRedeColetor | LinuxRedeColetor

ProcessosService          → top 10 processos por CPU ou RAM via IProcessosColetor (Windows | Linux)
```

Regras do ciclo:
- Transição de sockets `0 → 1` inicia `PeriodicTimer(1s)`; `1 → 0` para o loop e dispara `usoRecursos.FlushAsync()`.
- Cada snapshot é enviado em camelCase (`MonitoramentoSnapshotDTO`, record com campos opcionais `double?`/`long?`) e repassado para `usoRecursos.Registrar(snapshot, coletaMs)`.
- Novo coletor: implementar `IColetorMetricas`, adicionar campos opcionais em `MonitoramentoSnapshotDTO` e registrar no `ColetorComposto` em `backend/Program.cs`.
- Swap é exclusivo do Linux (Windows retorna nulo e o frontend oculta o bloco).
- Coletores por plataforma são registrados via `OperatingSystem.IsWindows()` no `Program.cs`.
- No Windows, `WindowsCpuRamColetor` detecta o build real (`CurrentBuild` no Registry) para escolher `Processor Information\% Processor Time` no Windows 11 24H2+ (build `>= 26100`) ou `% Processor Utility` em builds anteriores, com fallback para `GetSystemTimes`, e expõe a métrica ativa via `ICpuRamColetor.ObterMetricaCpu()`.
- `WindowsDiscoIOColetor` calcula a atividade % por disco via `100 - % IdleTime` (`IOCTL_DISK_PERFORMANCE`), evitando inflação por filas paralelas em SSDs NVMe.

### Frontend

- Rota `/monitoramento` → `MonitoramentoView.vue` (dispositivos móveis acessando `/` são redirecionados automaticamente para `/monitoramento` no `router/index.ts`, e `App.vue` oculta a barra superior nesta rota).
- WebSocket: `ws://localhost:2024/api/monitoramento/ws` em dev; `ws://{location.host}/api/monitoramento/ws` em prod, com reconexão exponencial (2s → 30s).
- `useTelaCheia.ts` gerencia Fullscreen API (`entrarTelaCheia`, `sairTelaCheia`, `alternarTelaCheia`, sincronizando estado inicial no `onMounted`); `ehDispositivoMovel()` detecta mobile via `userAgentData.mobile` ou User-Agent (`||` para cobrir tablets Android).
- Em dispositivos móveis, `LayoutPainelEsportivo.vue` tenta `entrarTelaCheia()` ao montar e, se o navegador bloquear ou não ativar sem gesto do usuário, faz fallback para o primeiro `touchend`/`click` (ignorando cliques nos botões de ação do painel e removendo os listeners após entrar). Também exibe botão `mdi-refresh` à esquerda do botão de tela cheia para recarregar a página.

## 2. Registro de Uso de Recursos e Relatórios (`/api/uso`)

Subsistema configurável em Configurações → aba Monitoramento (`ConfiguracaoRequestDTO.UsoRecursos`: `Ativo`, `LimiarCpuPercentual = 80`, `IntervaloRegistroSegundos = 5`, `RetencaoDias = 30`).

### Coleta e persistência em JSONL

- `UsoRecursosService` (`IHostedService`):
  - Recebe snapshots de `MonitoramentoService.LoopColetaAsync()` via `Registrar(snapshot, coletaMs)` e grava `MetricaCpu` obtida de `ICpuRamColetor.ObterMetricaCpu()` (`utility` ou `processor-time`).
  - Só registra se `UsoRecursos.Ativo == true`, `CpuPercentual >= LimiarCpuPercentual` e respeitando `IntervaloRegistroSegundos` (com tolerância de 250ms).
  - Buffer em memória enriquecido a cada 30s (`VigiarAsync`) com top 10 processos (`TopProcessosCpu`) e CPU consumida pelo próprio processo PMW (`PmwCpu`).
  - Flush para disco a cada 60s, ao atingir 300 amostras, ao desconectar o último socket ou no `StopAsync`.
- `UsoJsonService`:
  - Persiste em `{BancoPath}/uso/uso-yyyy-MM-dd.jsonl` (1 JSON camelCase por linha, protegido por `SemaphoreSlim(1,1)`).
  - Grava `MaquinaDTO` na primeira amostra do dia e limpa arquivos mais antigos que `RetencaoDias` (verificação 1x/dia).

### Geração de relatório HTML

- Endpoints em `UsoController`:
  ```
  GET  /api/uso/dias       → lista dias disponíveis e tamanho dos arquivos .jsonl
  POST /api/uso/relatorio  → gera HTML standalone do dia e abre no navegador do SO
  ```
- `RelatorioUsoService.GerarAsync()`: lê as amostras do dia, calcula minutos em episódios (lacuna máx. 2 min), agrega top 10 processos, limita tabela a 10.000 registros (contabilizando omitidos), renderiza via `RelatorioUsoTemplate.Gerar()`, grava em `{BancoPath}/uso/relatorios/relatorio-uso-yyyy-MM-dd.html` e abre via shell. Lança `InvalidOperationException` (→ `400 BadRequest`) se não houver registros.

## Arquivos envolvidos

```
backend/Program.cs                                              → DI por OS + IHostedService
backend/src/Controllers/MonitoramentoController.cs
backend/src/Controllers/UsoController.cs
backend/src/Services/Monitoramento/MonitoramentoService.cs
backend/src/Services/Monitoramento/ProcessosService.cs
backend/src/Services/Monitoramento/IColetorMetricas.cs
backend/src/Services/Monitoramento/Coletores/*.cs
backend/src/Services/Monitoramento/Uso/*.cs                     → UsoRecursosService, UsoJsonService, RelatorioUsoService, RelatorioUsoDados, RelatorioUsoTemplate
backend/src/DTOs/MonitoramentoSnapshotDTO.cs, ProcessoInfoDTO.cs, MaquinaDTO.cs, AmostraProcessoDTO.cs, UsoAmostraDTO.cs, RelatorioUsoDTO.cs
frontend/src/views/MonitoramentoView.vue
frontend/src/components/monitoramento/layouts/LayoutPainelEsportivo.vue
frontend/src/components/monitoramento/painel/ContaGiros.vue
frontend/src/components/monitoramento/ModalTopProcessos.vue
frontend/src/stores/monitoramento.ts
frontend/src/stores/uso.ts
frontend/src/services/monitoramentoService.ts
frontend/src/services/usoService.ts
frontend/src/models/MonitoramentoModel.ts
frontend/src/composables/useTelaCheia.ts
frontend/src/utils/dispositivoMovel.ts
frontend/src/utils/formatarNumero.ts
```
