---
name: pipeline
description: Pipeline completa de entrega no PMW — diff com main, análise de testes, code review (estilo + sincronização do ecossistema), criação/execução de testes, atualização de docs, commit e PR contra main.
---

# Skill: pipeline (`/pipeline`)

Fluxo completo de entrega: diff → análise de testes → code review + auditoria do ecossistema → testes → ajustes/docs + commit → push e PR contra `main`.

## Comportamento

- Tudo em português, direto e sem enrolação.
- **Fluxo 100% automático** — não pergunte nada ao usuário (nem mensagem de commit, nem confirmação).
- Autorizado a `git add`, `git commit`, `git push` e `gh pr create` (sobrescreve a proibição geral de git).
- Autorizado a criar, modificar e rodar testes unitários (`dotnet test`).
- **NUNCA** rode `test-coverage.sh` (apenas `dotnet test`).

## Workflow

### 0. Configurar conta `gh`

```bash
gh auth switch --user wallaceSW11
```

### 1. Análise do diff

```bash
git fetch origin main
git log main..HEAD --oneline --no-decorate
git diff main..HEAD --stat
git diff main..HEAD -- '*.cs' '*.vue' '*.ts' 'infra/*' 'bootstrap.*' | head -500
```

Identifique:
- Arquivos `.cs` novos ou modificados (`Controllers`, `Services`, `DTOs`, `Utils`, `Program.cs`)
- Arquivos `.vue` e `.ts` do frontend (`views`, `components`, `stores`, `services`, `models`, `router`)
- Scripts de infraestrutura (`bootstrap.*`, `infra/*`, `Atualizar_PMW.ps1`)
- Testes existentes em `backend/tests/ProjectManagerWeb.Tests/`

### 2. Decidir se precisa de teste

Consulte `.agents/skills/testing/SKILL.md` e aplique o critério de valor: **arquivo novo não é motivo para teste**; teste apenas lógica de negócio, cálculos, parsers, montagem de scripts/comandos, ramificações, fronteiras de regra e fallbacks. Nunca teste DTO/record puro, enum, constante, DI ou comportamento de framework.

### 3. Code Review (estilo + auditoria do ecossistema)

1. **Code style**: aplique o checklist de `.agents/skills/validar-code-style/SKILL.md` nos arquivos modificados (complementando o hook `.agents/hooks/code-style-guard.mjs`). Se houver alterações em scripts de infra, delegue validação ao subagente `infra-reviewer` via `invoke_subagent`.
2. **Auditoria obrigatória do ecossistema**: compare o diff contra `.agents/rules/pmw-ecosystem.md` e os fluxos em `.agents/ecosystem/flow-*.md`:
   - Algum endpoint, DTO, regra de negócio, arquivo JSON ou comportamento de fluxo documentado mudou?
   - Algum novo controller, serviço, view, store ou fluxo foi criado e ainda não consta no mapa `.agents/rules/pmw-ecosystem.md` ou em um `flow-*.md`?
   - Liste exatamente quais arquivos `.agents/ecosystem/flow-*.md` e/ou `.agents/rules/pmw-ecosystem.md` precisam de atualização.

### 4. Criar/atualizar testes (se necessário)

Se a etapa 2 identificou regras que precisam de teste no backend:
- Invoque o subagente `testador` via `invoke_subagent` com instruções precisas sobre **qual regra de negócio** proteger e qual arquivo em `backend/tests/ProjectManagerWeb.Tests/` criar ou atualizar.
- Rode a suíte:

```bash
dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj --no-restore
```

Se houver falhas, corrija e repita até todos passarem.

### 5. Ajustar, sincronizar ecossistema e validar build

Antes de commitar:
1. Corrija todas as violações de code style encontradas na etapa 3.
2. **Atualize os `.agents/ecosystem/flow-*.md` afetados e o mapa `.agents/rules/pmw-ecosystem.md`** detectados na auditoria da etapa 3 (crie novo `flow-*.md` se um novo domínio/módulo tiver sido introduzido).
3. Se houver alterações no frontend, rode formatação e checagem de tipos:
   ```bash
   cd frontend && pnpm run format && pnpm run type-check
   ```
4. Se houver alterações no backend, valide o build:
   ```bash
   dotnet build backend/ProjectManagerWeb.csproj
   ```

### 6. Commit (se houver mudanças)

Verifique `git status` e `git diff --stat`. Se houver alterações não commitadas (correções, testes, atualização do ecossistema):
- Analise `git diff --cached --stat` e `git diff --cached` para montar mensagem atômica no padrão `tipo(escopo): descrição em pt-br`.
```bash
git add -A
git commit -m "tipo(escopo): descrição em pt-br"
```

### 7. Push e criar PR

```bash
git push origin "$(git branch --show-current)"
```

> Push usa SSH pelo alias `origin` (`git@github-wallacesw11:...`), não `gh`.

Use `git log main..HEAD --oneline` e `git diff --stat main..HEAD` e crie o PR contra `main`:

```bash
gh pr create --base main --title "tipo(escopo): descrição" --body "$(cat <<'EOF'
## O que mudou

### `{arquivos principais}`
{descrição concisa das mudanças}

### Ecossistema / Docs
{fluxos atualizados ou "Sem alterações de contrato"}

### Testes
{novos testes ou "Não aplicável"}

## Como testar
{comandos ou passos}
EOF
)"
```

### 8. Retornar a URL do PR

### 9. Restaurar conta `gh` (sempre executar, mesmo em caso de erro)

```bash
gh auth switch --user wallace-deeprocket
```
