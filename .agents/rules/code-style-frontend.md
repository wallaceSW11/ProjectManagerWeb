---
trigger: always_on
description: Padrão obrigatório de código para frontend Vue 3 + TypeScript + Vuetify 3 + Pinia no ProjectManagerWeb (PMW).
---

# Code Style — Frontend Vue 3 + TypeScript

Boilerplates completos (Store, Model, carregamento, errado vs certo): `.agents/skills/validar-code-style/references/frontend-boilerplates.md`.

## Proibido

- `.then().catch()` — `async`/`await` sempre.
- Lógica no template (`v-if`/`v-show` compostos, `:class` com ternário, `.filter`/`.map`/`.find`) — extrair para `computed`.
- `var` — `const`/`let` sempre.
- `any` desnecessário — tipar tudo.
- Chamar service direto do component quando houver store — respeite `Component → Store → Service → API`.
- `!important` no CSS e hardcodar cores — use classes e tokens de tema do Vuetify.
- `console.log` — use `notificar('erro' | 'sucesso' | 'aviso', titulo, mensagem)` de `@/utils/eventBus`.
- Prefixo `is`/`has` em novos booleanos (`loading`, não `isLoading`).
- `booleano ?? false` — converta com `!!` (`ativo: !!obj.usoRecursos?.ativo`). `??` fica só para valores onde `0`/`''` são válidos.
- `if` de uma linha COM chaves `{}` — early return incluso (`if (!item) return;`).
- `if`/`else` — ternário para 2 caminhos ou objeto mapeado para múltiplos.
- `watch`/`watchEffect` — último recurso; prefira `computed`, `@update:model-value` e handlers de evento.
- Comentários no código — zero comentários, nomes auto-documentados.

## Async e respiração vertical

- Loading reseta sempre no `finally` (nunca no `try` ou `catch`).
- Separe blocos lógicos com linha em branco; early returns consecutivos ficam juntos.

## Componentes, Pinia e Vuetify

- **Componentes**: PascalCase (`<ListaProdutos />`), boolean props sem valor (`<v-btn disabled />`), máx. ~200 linhas; template repetido 2x+ → extrair componente.
- **Pinia (Options API)**: `state` + `getters` + `actions`. Atualização em lista usa `String()` nos dois lados do `findIndex` + `splice`, sem acionar loading global.
- **Vuetify**: `pa-*`, `ma-*`, `ga-*`, `d-flex`, `text-*`, `font-weight-*`. Inputs (`v-text-field`, `v-textarea`, `v-select`) herdam `variant="underlined"` e botões herdam `text-none` dos defaults em `frontend/src/plugins/vuetify.ts`. Reaproveite componentes de `frontend/src/components/comum/`.

## Ordem no `<script setup lang="ts">`

1. imports (vue → services → models → stores → components → utils)
2. `defineProps` / `defineEmits`
3. stores
4. `ref`s
5. `computed`
6. funções
7. lifecycle (`onMounted`, `onBeforeUnmount`)

## Models, convenções e Axios

- **Models**: classe com `constructor(obj: Partial<IModel> = {})` + `toDTO()`; interfaces em `frontend/src/types/index.ts`.
- **`ProjetoModel`**: normaliza os dois formatos de `comandos` no constructor (`string[]` em `GET /api/pastas` vs objeto `ComandoDTO` em `GET /api/repositorios`).
- **Confirmações destrutivas**: `confirm()` nativo (sem modal customizado).
- **DELETE com body no Axios**: `await this.delete('pastas', { data: { diretorio } });`.
- **Nomenclatura**: Componente `ListaProdutos.vue`, Store `useProdutoStore.ts` (ou nome do domínio), Service `produtoService.ts`, Model `ProdutoModel.ts`.
