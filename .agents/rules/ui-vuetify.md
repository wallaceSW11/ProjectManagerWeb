---
trigger: model_decision
description: Aplique ao criar ou modificar telas, formulários, modais, tabelas, botões ou estilos Vuetify 3 no frontend do PMW.
---

# Guia de UI — Vuetify 3 no PMW

## Defaults globais (`frontend/src/plugins/vuetify.ts`)

Não repita nem contradiga o que já está configurado globalmente:
- `VTextField`, `VTextarea`, `VSelect` já têm `variant: 'underlined'` por padrão — omita `variant` em campos de formulário padrão.
- `VBtn` já tem `class: 'text-none'` por padrão.
- Tema padrão: `dark` (`primary: #FF5533`, `secondary: #6d625eff`, `tertiary: #FFC107`, `error`, `info`, `success`, `warning`). Use cores semânticas do tema (`color="primary"`, `text-grey`, `bg-surface`) em vez de hex hardcoded.
- Ícones: Material Design Icons (`mdi-*`).

## Componentes reutilizáveis obrigatórios (`frontend/src/components/comum/`)

Antes de montar um elemento do zero, reutilize o que já existe:
- **Botões**: `BotaoPrimario.vue`, `BotaoSecundario.vue`, `BotaoTerciario.vue`, `IconeComTooltip.vue`, `BotoesOrdenar.vue` (em `components/comum/botao/`).
- **Modais e tabelas**: `ModalPadrao.vue`, `CadastroTabela.vue`.
- **Seletores de domínio**: `SelectBranch.vue`, `SelectPerfilIDE.vue`, `SelectPerfilTerminal.vue`, `components/repositorios/SelectRepositorio.vue`.
- **Notificações**: `SnackbarNotificacao.vue` (global em `App.vue`) disparado por `notificar('sucesso' | 'erro' | 'aviso', titulo, mensagem)` de `@/utils/eventBus`.

## Padrões de interação e layout

- **Overlay de carregamento global**: `carregando(true, texto)` / `carregandoAsync(fn, texto)` de `@/utils/eventBus` para operações bloqueantes; estado local `carregando = ref(false)` com reset no `finally` para ações inline.
- **Confirmações destrutivas**: `confirm()` nativo — não crie modal de confirmação customizado.
- **Features por SO**: oculte recursos exclusivos de Windows (`v-if="featuresStore.iis"`, `featuresStore.deploy`) ou Linux (`v-if="featuresStore.isLinux"`) consultando `useFeaturesStore`.
- **Validação visual**: após alterar telas ou componentes, valide renderização, console e rede usando o `/browser` nativo do Antigravity (não instale nem use Playwright MCP ou Chrome DevTools MCP).
