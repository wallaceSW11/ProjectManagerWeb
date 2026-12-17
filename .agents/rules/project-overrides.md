---
trigger: always_on
description: "Overrides e convencoes exclusivas do ProjectManagerWeb (PMW): tudo em pt-BR, JSON/SemaphoreSlim, IActionResult, Pinia Options API e proibicao de matar PMW/dotnet ou rodar testes fora do /pipeline."
---

# Project Overrides — ProjectManagerWeb (PMW)

Complementa os plugins centrais (`forizi-core`, `stack-dotnet`, `stack-vue`) com regras exclusivas do PMW:

## Gerais & Seguranca Local

- **Tudo em portugues**: respostas, codigo, metodos, variaveis, testes e UI.
- **Testes unitarios**: **NUNCA** criar ou rodar testes unitarios durante implementacao comum — somente via `/pipeline` ou skill `testing-dotnet` quando pedido explicitamente. **NUNCA** rodar `test-coverage.sh` (apenas `dotnet test`).
- **Infraestrutura**: alteracoes em `bootstrap.*`, `infra/*` ou `Atualizar_PMW.ps1` exigem revisao obrigatoria pelo subagente `infra-reviewer`.
- **Execucao local**: nunca matar PMW/`dotnet` por nome (`pkill`/`killall`); subir smoke test na porta `2034` com `--no-launch-profile` e encerrar apenas pelo PID proprio.

## Backend (.NET 9 sem EF Core)

- **Persistencia JSON**: sem banco relacional e sem EF Core — dados em `%APPDATA%\PMW\Banco` ou `~/.config/PMW/Banco` (`Banco_Dev` em dev). `JsonService` usa `SemaphoreSlim(1, 1)` com `LerListaDoArquivoAsync(bool locked)` e `GravarListaNoArquivoAsync(lista, bool locked)`.
- **Controllers**: retornar **`IActionResult`** em todos os endpoints (NAO usar `ActionResult<T>`), sem acessar arquivo/JSON direto (delegar a `Service`/`JsonService`).
- **Controle de fluxo**: evitar `if`/`else` (usar ternario para 2 caminhos ou `switch`/mapa para multiplos).
- **Boilerplates**: consultar `.agents/skills/validar-code-style/references/backend-boilerplates.md` antes de criar Controller ou `JsonService`.

## Frontend (Vue 3 + Vuetify 3 + Pinia Options API)

- **Pinia Options API**: usar `state` + `getters` + `actions` (padrao do PMW). Atualizar itens com `String()` nos dois lados do `findIndex` + `splice`, sem loading global em updates pontuais.
- **Vuetify**: segue `.agents/rules/ui-vuetify.md` (`variant="underlined"` global, componentes em `components/comum/`, `notificar()` de `@/utils/eventBus`, `confirm()` nativo).
- **Formatacao**: usar `pnpm --dir frontend run format` (Prettier) e `pnpm --dir frontend run type-check` antes de entregar.
- **Models & Convencoes**: classe com `constructor(obj: Partial<IModel> = {})` + `toDTO()`; usar `!!` para booleanos em vez de `?? false`; `watch`/`watchEffect` apenas como ultimo recurso.
- **Boilerplates**: consultar `.agents/skills/validar-code-style/references/frontend-boilerplates.md`.
