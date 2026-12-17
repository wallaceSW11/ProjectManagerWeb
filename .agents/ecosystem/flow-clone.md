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
5. Se `criarBranchRemoto` for `false`, valida se a branch existe no remote via `GET /api/clones/verificar-branch`.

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

1. Monta `diretorioCompleto = Path.Combine(DiretorioRaiz, $"{Codigo}_{Descricao.Replace(" ", "_")}")` e cria a árvore de diretórios se não existir.
2. Busca o repositório principal em `RepositorioJsonService`.
3. Se `!EhBranchBase(clone.Branch)`:
   - Valida existência da branch no remote via `VerificarBranchExisteAsync` (`git ls-remote --heads`), usando `CaminhoChaveSSH` se configurado. Lança exceção se não existir.
   - Detecta a branch principal do remote via `DetectarBranchPrincipalAsync` (`git ls-remote --symref "{url}" HEAD`), com fallback para `gitPrincipal.BranchBase` caso venha vazio.
4. Injeta `GH_TOKEN` (`GitHubToken`) e `GIT_SSH_COMMAND` (`CaminhoChaveSSH`) quando configurados no repositório.
5. Monta o script em `MontarScript()` combinando `BranchBase` e `BranchesAdicionais` via `ObterBranchesExtras()` e executa via `ShellExecute.ExecutarComando()`.
6. Se `BaixarAgregados = true`, itera sequencialmente cada `Guid` em `gitPrincipal.Agregados`:
   - Se a branch não-base existir no agregado, clona a branch principal (ou `agregado.BranchBase` em fallback) e faz fetch/checkout da branch não-base, aplicando também `ObterBranchesExtras(agregado.BranchBase, agregado.BranchesAdicionais)`.
   - Caso contrário, clona a branch principal do agregado com `CriarBranchRemoto = false`.
7. Após `Clonar()`, o `CloneController` chama `PastaService.Cadastrar()` para registrar a pasta em `pastas.json`.

### Branches base vs não-base (`MontarScript`)

```csharp
internal static bool EhBranchBase(string branch) =>
    branch is "develop" or "dev" or "main" or "master";
```

- **Branch base (`EhBranchBase == true`)**: clona diretamente `--branch {clone.Branch}`.
- **Branch não-base (`branchPrincipal` detectada)**: clona `--branch {branchPrincipal}`, depois executa `git fetch origin {clone.Branch}; git checkout -b {clone.Branch} FETCH_HEAD;` (mantendo a branch principal disponível localmente para merge/rebase).
- **Clone rápido (`HistoricoCompleto == false`)**: adiciona `--filter=blob:none --single-branch`.
- **Criar branch de trabalho (`CriarBranchRemoto == true`)**: `git checkout -b {Codigo}` (quando `Tipo == "nenhum"`) ou `git checkout -b {Tipo}/{Codigo}`.
- **Branches extras (`BranchBase` + `BranchesAdicionais`)**: unificadas via `ObterBranchesExtras` (validando refs seguras) para cada branch distinta da clonada e da principal; quando `HistoricoCompleto == false`, executa `git fetch origin refs/heads/{extra}:refs/remotes/origin/{extra}` e, em todos os modos, executa `git branch {extra} origin/{extra}` para deixá-las disponíveis localmente no `git branch`.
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
