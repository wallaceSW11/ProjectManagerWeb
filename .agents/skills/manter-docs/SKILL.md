---
name: manter-docs
description: Como criar, editar ou consolidar a documentação e customizações nativas do Antigravity em AGENTS.md e .agents/ mantendo coesão, zero duplicidade e baixo custo de tokens.
---

# Skill: manter-docs (`/manter-docs`)

Use ao documentar uma descoberta permanente do projeto ou ao revisar/consolidar `AGENTS.md` e `.agents/`.

## Onde cada coisa mora

| Caminho | Conteúdo | Carregamento |
|---|---|---|
| `AGENTS.md` | Núcleo enxuto: stack, estrutura, comandos, proibições, git e navegação para `.agents/` | sempre (`always_on`) |
| `.agents/rules/pmw-ecosystem.md` | Mapa do ecossistema: domínios reais, índice de docs, segurança local | sempre (`always_on`) |
| `.agents/rules/project-overrides.md` | Overrides exclusivos do PMW (`IActionResult`, `JsonService`, Options API, regras locais) | sempre (`always_on`) |
| `.agents/rules/fw-*.md` | Regras sincronizadas do Forizi AI Framework (`~/.ai-framework`, não editar aqui) | sempre (`always_on`) |
| `.agents/rules/ui-vuetify.md` | Guia situacional de UI/Vuetify | sob decisão (`model_decision`) |
| `.agents/ecosystem/flow-*.md` | Fluxo ponta a ponta de cada domínio (sem YAML frontmatter) | sob demanda |
| `.agents/agents/<nome>/agent.md` | Persona, `tools:` explícitas válidas e política de delegação (`model: inherit`) | ao selecionar/invocar |
| `.agents/skills/<nome>/SKILL.md` | Procedimentos invocáveis via `/<nome>` + `references/` para docs pesados | sob demanda |
| `.agents/hooks.json` + `.agents/hooks/*.mjs` | Guardas de execução (`PreToolUse`) e validação pós-turno (`Stop`) | runtime |
| `.agents/mcp_config.json` | Servidores MCP essenciais (sem Playwright/Chrome DevTools; usar `/browser`) | runtime |

## Regras ao escrever

- **Sem duplicar**: se a informação já existe em outro arquivo, referencie em vez de repetir.
- **Orçamento de contexto**: `AGENTS.md` + todas as rules `always_on` custam tokens em toda conversa (limite de 24 KB por rule e 20.000 tokens no total) — mantenha enxuto.
- Fluxos vão em `.agents/ecosystem/flow-*.md`; boilerplates pesados em `.agents/skills/<skill>/references/`; análises históricas/técnicas longas em `docs/`.
- Toda regra deve refletir o **código real investigado** (nunca dedução) e ter uma única interpretação.
- Nomes de arquivos e skills em kebab-case e em português (exceto `testing` / `pipeline`).

## Quando documentar uma descoberta

Documente apenas se ambas as condições valerem:
1. Houve investigação real no código-fonte.
2. O comportamento/regra não está documentado e impacta alterações futuras.

Nunca documente: bug pontual já corrigido sem regra recorrente, dado volátil (ID/token/URL temporária) ou ajuste cosmético sem impacto técnico.

## Checklist

- [ ] Arquivo certo pelo tipo (`AGENTS.md` × `rules/` × `ecosystem/` × `skills/` × `agents/`)
- [ ] Zero duplicidade entre arquivos
- [ ] `.agents/rules/pmw-ecosystem.md` atualizado se um novo fluxo ou domínio foi criado
- [ ] Regras compartilháveis entre projetos roteadas via `/aprender` para `~/.ai-framework`
- [ ] Exemplos baseados no código real do PMW
- [ ] Cada rule em `.agents/rules/` com frontmatter válido (`trigger` + `description`) e < 24 KB
