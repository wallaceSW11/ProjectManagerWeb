# Fluxo: Clone de Repositório Git

Clona um repositório (e opcionalmente agregados) em um diretório local, cria/faz checkout da branch desejada e registra a pasta resultante em `pastas.json`.

## Frontend

- Componente: `frontend/src/components/clone/CloneGit.vue`
- Model: `frontend/src/models/CloneModel.ts` → `IClone`
- Service: `frontend/src/services/CloneService.ts` → `clonar(clone: IClone)` e `verificarBranch(...)`

Campos do formulário (`IClone`):
- `codigoTarefaInput`: código completo da tarefa (ex.: `FATWEB123`) — no blur dispara `processarCodigoTarefa()`
- `repositorio`: `IRepositorio` selecionado — obrigatório
- `diretorioRaiz`: caminho base (vem da `useConfiguracaoStore`). **Ajustado automaticamente** se o repositório possui `pastaCentralizadora`
- `codigo`: código do projeto (ex.: `PMW-123`) — compõe o nome da pasta
- `descricao`: descrição curta — compõe o nome da pasta (espaços → `_`)
- `tipo`: `'nenhum' | 'feature' | 'bug' | 'hotfix'` — prefixo da branch criada
- `branch`: branch de origem para checkout
- `criarBranchRemoto`: se `true`, cria nova branch local a partir da `branch` de origem
- `baixarAgregados`: se `true`, clona também agregados
- `historicoCompleto`: se `false` (padrão), usa `--filter=blob:none --single-branch`
- `salvarNoStorage`: flag de UI — não enviada ao backend

### Autopreenchimento via código de tarefa

1. Ao abrir o modal, lê o clipboard. Se casar com padrão de código (letras+números, ex.: `FATWEB123`), cola no campo de código da tarefa.
2. No blur, extrai as iniciais (`FATWEB`) e consulta `GET /api/repositorios/codigos-tarefa/{iniciais}`.
3. Se encontrado, preenche automaticamente repositório (ajustando `diretorioRaiz` com `pastaCentralizadora`), branch (`codigoTarefa.branchPrincipal` ou `repositorio.branchBase`), checkboxes (`criarBranchRemoto`, `clonarAgregados`, `historicoCompleto`) e tipo (se `habilitarTipos` for `false`, seta `'nenhum'`).
4. O usuário pode ajustar qualquer campo manualmente.
5. Ao processar o código da tarefa, se a branch não for base, consulta `GET /api/clones/verificar-branch`: se não existir no remote (e não houver erro de conexão/SSH), marca automaticamente `criarBranchRemoto = true` com hint informativo.
6. Se o usuário desmarcar manualmente `criarBranchRemoto`, reconsulta `GET /api/clones/verificar-branch`; se ainda não existir, exibe erro e bloqueia o botão **Clonar**. Ao clicar em **Clonar**, revalida caso `criarBranchRemoto` esteja `false`.

### Foco automático

- Clipboard com código → foco em **Descrição**
- Sem código → foco em **Código da tarefa**

### Pasta centralizadora no diretório

- Com `pastaCentralizadora = "Pessoal"`: `{diretorioRaiz}/Pessoal/{Codigo}_{Descricao}/{NomeRepo}`
- Sem `pastaCentralizadora`: `{diretorioRaiz}/{Codigo}_{Descricao}/{NomeRepo}`

## Backend

- Controller: `backend/src/Controllers/CloneController.cs`
- Services: `CloneService`, `PastaService`, `RepositorioJsonService`

Endpoints:
```
GET  /api/clones/verificar-branch?url=...&branch=...&caminhoChaveSSH=...  → { existe, erro }
POST /api/clones                                                          → clona e cadastra PastaCadastroRequestDTO
```

Body do `POST /api/clones`:
`CloneRequestDTO { DiretorioRaiz, Codigo, Descricao, Tipo, Branch, RepositorioId, CriarBranchRemoto, BaixarAgregados, BaixarSomenteAgregados, HistoricoCompleto }`

### Lógica do `CloneService.Clonar()`

1. Monta `diretorioCompleto` via `MontarDiretorioClone(DiretorioRaiz, Codigo, Descricao)` (rejeitando separadores de caminho e path traversal `..`) e cria a árvore de diretórios se não existir.
2. Busca o repositório principal em `RepositorioJsonService` e valida `Url` (`EhUrlGitSegura`) e `CaminhoChaveSSH` (`EhCaminhoChaveSSHSeguro`).
3. Se `!EhBranchBase(clone.Branch)`:
   - Valida a segurança do nome (`EhRefGitSegura` com `\A...\z` e bloqueio de `/`, `//`, `..`, `-` inicial e `.lock`) incondicionalmente para branches não-base, normalizando `clone.Branch` com `Trim()`.
   - Verifica existência da branch no remote via `VerificarBranchExisteAsync` (`git ls-remote --heads -- <url> <branch>`, executado via `ProcessStartInfo.ArgumentList` em `GitCommandRunner`), usando `CaminhoChaveSSH` se configurado. Se não existir e `CriarBranchRemoto = false`, lança exceção.
   - Detecta a branch principal do remote via `ResolverBranchPrincipalAsync` (`git ls-remote --symref -- <url> HEAD`), com fallback para `gitPrincipal.BranchBase` caso venha vazio (ambos validados por `EhRefGitSegura`). Se a branch não existir e `branchPrincipal` também estiver vazio, lança exceção.
4. Injeta `GIT_SSH_COMMAND` (escapado) quando `CaminhoChaveSSH` está configurado; `GH_TOKEN` é injetado uma única vez por `ShellExecute.ExecutarComando` com aspas simples escapadas.
5. Monta o script em `MontarScript()` (escapando diretório, URL e nome do repo com `ShellExecute.EscaparValorShell` e `--` antes da URL) combinando `BranchBase` e `BranchesAdicionais` via `ObterBranchesExtras()` e executa via `ShellExecute.ExecutarComando()`.
6. Se `BaixarAgregados = true`, itera sequencialmente cada `Guid` em `gitPrincipal.Agregados`:
   - Se a branch não-base existir no agregado, clona a branch principal (ou `agregado.BranchBase` em fallback) e faz fetch/checkout da branch não-base, aplicando também `ObterBranchesExtras(agregado.BranchBase, agregado.BranchesAdicionais)`.
   - Se não existir e `CriarBranchRemoto = true`, clona a branch principal do agregado (pulando o agregado caso não seja possível detectá-la) e cria a nova branch local com o nome informado (com prefixo `Tipo/` quando `Tipo != "nenhum"` e ainda não prefixado).
   - Caso contrário, clona a branch principal do agregado com `CriarBranchRemoto = false`.
7. Após `Clonar()`, o `CloneController` chama `PastaService.Cadastrar()` para registrar a pasta em `pastas.json`.

### Branches base vs não-base (`MontarScript`)

```csharp
internal static bool EhBranchBase(string branch) =>
    branch is "develop" or "dev" or "main" or "master";
```

- **Branch base (`EhBranchBase == true`)**: clona diretamente `--branch {clone.Branch}`.
- **Branch não-base (`branchPrincipal` detectada)**: clona `--branch {branchPrincipal}`. Se `branchOrigemExisteNoRemoto == true`, executa `git fetch origin {clone.Branch}; git checkout -b {clone.Branch} FETCH_HEAD;` (mantendo a branch principal disponível localmente para merge/rebase). Se `branchOrigemExisteNoRemoto == false` e `CriarBranchRemoto == true`, pula o fetch da branch inexistente e a utiliza como base do nome da nova branch local.
- **Clone rápido (`HistoricoCompleto == false`)**: adiciona `--filter=blob:none --single-branch`.
- **Criar branch de trabalho (`CriarBranchRemoto == true`)**: valida `Tipo` contra a allowlist (`nenhum`, `feature`, `bugfix`, `hotfix`) e o nome final contra `EhRefGitSegura`; gera `git checkout -b {nomeBase}` (quando `Tipo == "nenhum"` ou `nomeBase` já começa com `{Tipo}/`) ou `git checkout -b {Tipo}/{nomeBase}`, onde `nomeBase` é `clone.Branch` quando não-base e inexistente no remote, ou `clone.Codigo` nos demais casos. A branch é criada apenas localmente para posterior publicação no remote pelo usuário.
- **Branches extras (`BranchBase` + `BranchesAdicionais`)**: unificadas via `ObterBranchesExtras` (validando refs seguras) para cada branch distinta da clonada e da principal; quando `HistoricoCompleto == false`, executa `git remote set-branches --add origin {extra}` (para registrar o refspec no `remote.origin.fetch` do `--single-branch`) e `git fetch origin refs/heads/{extra}:refs/remotes/origin/{extra}`; em todos os modos, executa `git branch --track {extra} origin/{extra}` para criar a branch local já rastreando `origin/{extra}` (visível no VS Code em `Pull from...` e atualizada em futuros fetches).
- **Pós-clone (`ComandoAposClone`)**: se configurado no repositório, concatena ao final do script.

## Arquivos envolvidos

```
frontend/src/components/clone/CloneGit.vue
frontend/src/models/CloneModel.ts
frontend/src/services/CloneService.ts
frontend/src/services/RepositoriosService.ts      → buscarCodigoTarefa()
frontend/src/types/index.ts                       → IClone, ICodigoTarefa
backend/src/Controllers/CloneController.cs
backend/src/Controllers/RepositorioController.cs  → GET codigos-tarefa/{iniciais}
backend/src/Services/CloneService.cs
backend/src/Services/GitCommandRunner.cs
backend/src/Services/IGitCommandRunner.cs
backend/src/DTOs/CloneRequestDTO.cs
backend/src/DTOs/CodigoTarefaDTO.cs
backend/src/Services/PastaService.cs
backend/src/Services/RepositorioJsonService.cs
backend/src/Utils/ShellExecute.cs
```
