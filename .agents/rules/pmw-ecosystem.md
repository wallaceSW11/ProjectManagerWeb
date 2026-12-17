---
trigger: always_on
description: Mapa sempre carregado do ecossistema PMW — domínios, código real, índice de documentação e segurança de execução local.
---

# Ecossistema — ProjectManagerWeb (PMW)

## 1. O que é o PMW

Ferramenta desktop-web local (Windows e Linux) para gerenciar repositórios Git, pastas de projetos, comandos/menus, IDEs, terminais, deploy no IIS (Windows) e monitoramento de máquina em tempo real.
Sem autenticação, sem multi-tenant e sem banco relacional: persiste dados em JSON em `%APPDATA%\PMW\Banco` (Windows) ou `~/.config/PMW/Banco` (Linux) — e `Banco_Dev` em `Development` (com cópia inicial automática de `Banco/` no startup).

## 2. Mapa de domínios (código real)

| Domínio | Backend (`backend/src/`) | Frontend (`frontend/src/`) | Persistência (`{BancoPath}`) |
|---|---|---|---|
| **Pastas & Comandos** | `Controllers/PastaController.cs`, `ComandoController.cs`; `Services/PastaService.cs`, `PastaJsonService.cs`, `ComandoService.cs` | `views/PastasView.vue`, `components/pastas/`, `services/PastasService.ts`, `ComandosService.ts` | `pastas.json` |
| **Clone Git** | `Controllers/CloneController.cs`; `Services/CloneService.cs`, `GitCommandRunner.cs` | `components/clone/CloneGit.vue`, `services/CloneService.ts`, `models/CloneModel.ts` | cria pasta + `pastas.json` |
| **Repositórios** | `Controllers/RepositorioController.cs`; `Services/RepositorioJsonService.cs` | `views/RepositoriosView.vue`, `components/repositorios/`, `services/RepositoriosService.ts` | `repositorios.json` |
| **IDEs** | `Controllers/IDEController.cs`; `Services/IDEJsonService.cs` | `views/IDEsView.vue`, `components/comum/SelectPerfilIDE.vue`, `services/IDEsService.ts` | `IDEs.json` |
| **Sites IIS & Deploy** _(Windows)_ | `Controllers/SiteIISController.cs`, `IISController.cs`; `Services/SiteIISJsonService.cs`, `DeployIISService.cs`, `IISService.cs` | `views/SitesIISView.vue`, `components/sitesiis/`, `components/sites/`, `stores/siteIIS.ts` | `SiteIIS.json`, `deploy-logs/` |
| **Monitoramento & Uso** | `Controllers/MonitoramentoController.cs`, `UsoController.cs`; `Services/Monitoramento/` e `Monitoramento/Uso/` | `views/MonitoramentoView.vue`, `components/monitoramento/`, `stores/monitoramento.ts`, `stores/uso.ts` | `uso/uso-*.jsonl`, `uso/relatorios/*.html` |
| **Configuração, Plataforma & Versão** | `Controllers/ConfiguracaoController.cs`, `TerminalController.cs`, `VersaoController.cs`; `Services/ConfiguracaoService.cs`, `TerminalService.cs`, `VersaoService.cs`, `MigrationService.cs`; `Utils/` | `views/ConfiguracaoView.vue`, `App.vue`, `stores/configuracao.ts`, `features.ts`, `useVersaoStore.ts` | `Configuracao.json`, `migrations.json` |

## 3. Índice de documentação — LEIA ANTES de mexer

| Quando mexer em / Situação | Arquivo para ler |
|---|---|
| Clone de repositório, agregados, branches ou código de tarefa | `.agents/ecosystem/flow-clone.md` |
| Pastas, abas centralizadoras, fixadas, ocultas, comandos ou menus | `.agents/ecosystem/flow-pastas.md` |
| Repositórios, projetos filhos, perfis de marcação ou códigos de tarefa | `.agents/ecosystem/flow-repositorios.md` |
| Cadastro ou abertura de IDEs e perfis VS Code/Kiro | `.agents/ecosystem/flow-ides.md` |
| Sites IIS, `appcmd` ou pipeline de deploy Windows | `.agents/ecosystem/flow-sitesiis.md` |
| Painel `/monitoramento`, WebSocket, coletores, registro JSONL ou relatório HTML | `.agents/ecosystem/flow-monitoramento.md` (baixo nível por SO: `docs/monitoramento-fluxo.md`) |
| Configurações globais, `PathHelper`, terminais Linux/Windows, versão/features ou migrations | `.agents/ecosystem/flow-configuracao-plataforma.md` (terminais Linux: `docs/arquitetura-terminais-linux.md`) |
| Criar/editar telas, formulários, modais ou componentes Vuetify | `.agents/rules/ui-vuetify.md` |
| Boilerplates de Controller, `JsonService` ou exclusão Windows | `.agents/skills/validar-code-style/references/backend-boilerplates.md` |
| Boilerplates de Store Pinia, Model (`toDTO`), loading e template Vue | `.agents/skills/validar-code-style/references/frontend-boilerplates.md` |
| Scripts de instalação/atualização Linux e Windows (`bootstrap.*`, `infra/*`) | `infra/README.md` (e revisar com subagente `infra-reviewer`) |
| Escrever ou rodar testes unitários (somente via `/pipeline` ou `qa-engineer`) | Skills `testing-dotnet` + `qa-edge-cases` |
| Criar ou atualizar documentação em `.agents/` | `.agents/skills/manter-docs/SKILL.md` |

## 4. Segurança obrigatória para teste local do backend

O PMW em execução na máquina do usuário é pai das IDEs e terminais abertos por ele: **derrubá-lo derruba os filhos**.
- **NUNCA** rodar `pkill`, `killall` ou `Stop-Process -Name` em `ProjectManagerWeb`, `dotnet` ou `pmw`. Mate **somente pelo PID** do processo que você subiu.
- Porta `2024` (dev) ou `2025` (prod) ocupada = instância do usuário. **Não derrube** — suba em porta alternativa com `--no-launch-profile` (o `launchSettings.json` força `2024` e vence `--urls`):

```bash
ASPNETCORE_URLS=http://localhost:2034 ASPNETCORE_ENVIRONMENT=Development \
  nohup dotnet run --no-build --no-launch-profile > /tmp/pmw-smoke.log 2>&1 &
echo $! > /tmp/pmw-smoke.pid
# ao terminar:
kill "$(cat /tmp/pmw-smoke.pid)"
```

## 5. Manutenção obrigatória do ecossistema

Este mapa (`.agents/rules/pmw-ecosystem.md`) e os fluxos em `.agents/ecosystem/flow-*.md` **devem ser mantidos sincronizados com o código real**. Sempre que uma rotina mudar de contrato, endpoint, persistência ou novo módulo for criado, atualize o `flow-*.md` correspondente e este mapa na etapa de entrega via `/pipeline`.
