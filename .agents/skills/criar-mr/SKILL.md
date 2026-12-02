---
name: criar-mr
description: Cria um Pull Request no GitHub contra a branch main (commit opcional, push via SSH e gh pr create com troca/restauração da conta gh).
---

# Skill: criar-mr (`/criar-mr`)

Use quando quiser criar um Pull Request contra `main` sem rodar a pipeline completa de testes.

## Comportamento

- Autorizado a `git add`, `git commit`, `git push` e `gh pr create` (sobrescreve a proibição geral).
- Tudo em português, direto sem enrolação.

## Workflow

### 1. Verificar estado do git

```bash
git status
git log --oneline -5
git branch --show-current
```

### 2. Commit (se houver alterações não commitadas)

Pergunte ao usuário: "Há X arquivos não commitados. Descreva o que foi feito para eu montar a mensagem de commit."

Formato: `tipo(escopo): descrição em pt-br`

```bash
git add -A
git commit -m "tipo(escopo): descrição"
```

### 3. Push

```bash
git push origin "$(git branch --show-current)"
```

> Push usa SSH via alias `origin` (`git@github-wallacesw11:...`), não `gh` — ver `AGENTS.md` → *Contas git e push*.

### 4. Criar PR (trocando e restaurando conta `gh`)

```bash
gh auth switch --user wallaceSW11
```

Use `git log main..HEAD --oneline` e `git diff --stat main..HEAD` para montar o corpo e crie o PR com `gh pr create --base main`:

```markdown
## O que mudou

### `{arquivos principais}`
{descrição concisa das mudanças}

### Correções de bugs
{se houver}

## Como testar
{comandos ou passos}
```

Título do PR: `tipo(escopo): descrição`.

### 5. Restaurar conta `gh` (sempre executar) e retornar a URL do PR

```bash
gh auth switch --user wallace-deeprocket
```
