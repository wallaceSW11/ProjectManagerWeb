---
name: validar-code-style
description: Checklist manual e revisão qualitativa de code-style (.cs, .vue, .ts) complementando o hook automático de validação do PMW.
---

# Skill: validar-code-style (`/validar-code-style`)

Use para revisar arquivos modificados antes de entregar ou dentro do `/pipeline`.
O hook `code-style-guard` (`.agents/hooks/code-style-guard.mjs`) já verifica violações mecânicas no evento `Stop`; esta skill cobre a revisão qualitativa e os boilerplates de referência.

## Referências (progressive disclosure)

- Boilerplates Backend (.NET 9): [references/backend-boilerplates.md](references/backend-boilerplates.md)
- Boilerplates Frontend (Vue 3 + TS): [references/frontend-boilerplates.md](references/frontend-boilerplates.md)

## Checklist Backend (`.cs`)

- Zero comentários (inclusive de seção/bloco)
- Zero `if` de 1 linha com `{}`; evitar `if`/`else` (usar ternário ou `switch`/mapa)
- Zero AutoMapper (`AutoMapper`, `CreateMap`, `IMapper`)
- Zero `.Result` / `.Wait()` — usar `async`/`await` com sufixo `Async`
- Zero `Console.WriteLine` (exceto `Program.cs`)
- Zero `catch` vazio (exceto fallback documentado de IIS/shell/WebSocket)
- Controller fino usando `IActionResult` (nunca `ActionResult<T>`) e sem acessar JSON/arquivo direto
- `JsonService` com `SemaphoreSlim(1, 1)` + `locked`

## Checklist Frontend (`.vue` / `.ts`)

- Zero comentários; zero `var`; zero `.then()`; zero `console.log`; zero `!important`
- Zero lógica complexa em `v-if`/`v-show`/`:class` — extrair para `computed`
- Loading resetado sempre no `finally`
- Sem prefixo `is`/`has` em novos booleanos; `!!` em vez de `booleano ?? false`
- Sem `watch`/`watchEffect` quando `computed` ou `@update:model-value` resolve
- Sem chamar `service` direto do component quando existe store (`Component → Store → Service → API`)
- Inputs herdando `variant="underlined"` de `vuetify.ts` e notificações via `notificar(tipo, titulo, mensagem)`
- Formatação validada com `pnpm run format` e tipos com `pnpm run type-check`

## Revisão qualitativa

- **SOLID**: responsabilidade única e camadas respeitadas
- **DRY**: sem duplicação (repetiu 2x+ → extrair util/composable/serviço)
- **KISS / YAGNI**: solução mais simples possível, reaproveitando padrões existentes
- Sem placeholder/TODO e sem código morto
