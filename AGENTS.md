# ProjectManagerWeb (PMW)

Gerenciador desktop-web local (Windows e Linux) de repositorios Git, pastas de projetos, comandos/menus, IDEs, deploy IIS (Windows) e monitoramento de maquina. Sem autenticacao e sem banco relacional — dados em JSON (`%APPDATA%\PMW\Banco` ou `~/.config/PMW/Banco`; `Banco_Dev` em dev).

## Stack e Estrutura

- `frontend/` — Vue 3 + TypeScript + Vuetify 3 + Pinia (Options API) + Vite + pnpm
- `backend/` — .NET 9 + ASP.NET Core (sem EF Core, sem AutoMapper)
- `infra/` — scripts de gerenciamento e servico Linux/Windows (`infra-reviewer` obrigatorio ao alterar)
- `docs/` — documentacao tecnica por plataforma

## Comandos

```bash
# frontend
pnpm --dir frontend install
pnpm --dir frontend run dev          # localhost:5173
pnpm --dir frontend run type-check
pnpm --dir frontend run format       # prettier antes de entregar
pnpm --dir frontend run format:check
pnpm --dir frontend run build

# backend
dotnet build backend/ProjectManagerWeb.csproj
dotnet run --project backend/ProjectManagerWeb.csproj   # 2024 (dev) | 2025 (prod)
dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj --no-restore  # SOMENTE em /testing ou /pipeline
```

## Proibicoes Exclusivas do PMW

- **NUNCA** criar ou rodar testes unitarios durante implementacao comum (somente `/testing` ou `/pipeline`).
- **NUNCA** matar processos PMW/`dotnet` por nome (`pkill`/`killall`) — ver secao 4 de `.agents/rules/pmw-ecosystem.md`.

## Git

- Branch de release: `main`; trabalho em `PMW<n>`; PR sempre contra `main`. Commits: `tipo(escopo): descricao em pt-br`.
- Remote SSH via alias `git@github-wallacesw11:wallaceSW11/ProjectManagerWeb.git`; antes de comandos `gh`, rodar `gh auth switch --user wallaceSW11`.
- Pos-merge na `main` gera bump de versao (`git pull origin main`).

## Navegacao no Harness (`.agents/`)

- **Plugins centralizados (`forizi-core`, `stack-dotnet`, `stack-vue`)**: `.agents/plugins.json`
- **Contrato e guards**: `.agents/harness.json`
- **Mapa de dominios e seguranca local**: `.agents/rules/pmw-ecosystem.md` -> `.agents/ecosystem/flow-*.md`
- **Overrides e UI**: `.agents/rules/project-overrides.md`, `.agents/rules/ui-vuetify.md`
