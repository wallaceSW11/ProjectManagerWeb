# ProjectManagerWeb (PMW)

Gerenciador desktop-web local (Windows e Linux) de repositórios Git, pastas de projetos, comandos/menus, IDEs, deploy IIS (Windows) e monitoramento de máquina. Sem autenticação e sem banco relacional — dados em arquivos JSON (`%APPDATA%\PMW\Banco` ou `~/.config/PMW/Banco`; `Banco_Dev` em dev).

## Estrutura

```text
frontend/   Vue 3 + TypeScript + Vuetify 3 + Pinia (Options API) + Vite + pnpm
backend/    .NET 9 + ASP.NET Core (sem EF Core, sem AutoMapper)
infra/      scripts de gerenciamento e serviço Linux/Windows
docs/       documentação técnica aprofundada por plataforma
.agents/    regras, ecossistema, agentes, skills, hooks e MCP nativos do Antigravity
```

## Comandos

```bash
# frontend/
pnpm install
pnpm run dev           # localhost:5173
pnpm run type-check    # vue-tsc --noEmit
pnpm run format        # prettier — rodar antes de entregar
pnpm run format:check
pnpm run build

# backend/
dotnet build backend/ProjectManagerWeb.csproj
dotnet run --project backend/ProjectManagerWeb.csproj   # localhost:2024 (dev) | 2025 (prod)
dotnet publish
```

Testes (.NET 9 / xUnit): `dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj --no-restore` — **somente** via `/testing` ou `/pipeline`.

## Convenções gerais

- Tudo em português: respostas, código, métodos, variáveis e textos de UI.
- Zero comentários no código — nomes auto-documentados.
- `if` de uma linha sem chaves (`if (!item) return;`); evite `if`/`else` (ternário para 2 caminhos, `switch`/objeto mapeado para múltiplos).
- Camadas obrigatórias: `Component → Store → Service → API` | `Controller → Service / JsonService → JSON`.
- Validação visual/UI, console e rede: usar o `/browser` nativo do Antigravity (sem Playwright MCP ou Chrome DevTools MCP).

## Proibições

- NUNCA hardcodar secrets, API keys ou tokens.
- **NUNCA** executar `git add`, `commit`, `push`, `pull`, `merge` ou `rebase` — o usuário revisa e commita pessoalmente (exceções: `/criar-mr` e `/pipeline`).
- NUNCA inventar informação — investigue o código-fonte antes de responder.
- **NUNCA** criar ou rodar testes unitários durante implementação comum (exceções: `/testing` e `/pipeline`).
- **NUNCA** matar processos PMW/`dotnet` por nome (`pkill`/`killall`) — ver seção 4 de `.agents/rules/pmw-ecosystem.md`.

## Git

Branch de release: `main`. Trabalho em `PMW<n>`. PR sempre contra `main`.
Commits atômicos no padrão `tipo(escopo): descrição em pt-br` (`feat`, `fix`, `chore`, `refactor`, `style`, `docs`, `test`).

### Contas git e push

SSH via alias em `~/.ssh/config`:
```text
git@github-wallacesw11:wallaceSW11/ProjectManagerWeb.git   → id_ed25519_wallacesw11
```
- `gh auth switch --user <conta>` afeta apenas a API HTTPS do `gh` (PRs/issues), não o push SSH.
- Fluxo de PR: push pelo `origin` (alias) e `gh auth switch --user wallaceSW11` apenas para `gh pr create`, restaurando `wallace-deeprocket` ao final.
- Pós-merge: cada PR na `main` gera commit de bump de versão (`git checkout <sua-branch> && git pull origin main`).

## Navegação rápida (`.agents/`)

- **Plugins centralizados (`forizi-core`, `stack-dotnet`, `stack-vue`)**: `.agents/plugins.json` (sincronizados de `~/.ai-framework`)
- **Contrato de pipeline e guards**: `.agents/harness.json`
- **Mapa de domínios e índice de fluxos**: `.agents/rules/pmw-ecosystem.md` (carregado sempre; aponta para todos os `.agents/ecosystem/flow-*.md`)
- **Overrides do PMW**: `.agents/rules/project-overrides.md` e `.agents/rules/ui-vuetify.md`
- **Agentes**: `fullstack-dev` (orquestrador), `backend-dev`, `frontend-dev`, `security-reviewer`, `qa-engineer` + `infra-reviewer` (exclusivo PMW)
- **Skills (`/nome`)**: `/pipeline`, `/code-review`, `/harness-guardian`, `/aprender`, `/validar-code-style`, `/criar-mr`, `/manter-docs`, `testing-dotnet`, `testing-vue`, `testing-e2e-playwright`, `qa-edge-cases`
