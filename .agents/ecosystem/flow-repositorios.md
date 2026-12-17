# Fluxo: Repositórios

Entidade central do PMW. Representa um repositório Git com subprojetos, agregados, menus rápidos, perfis de marcação, IDE padrão, credenciais/SSH, branches adicionais e códigos de tarefa.

## Estrutura do domínio

```
RepositorioRequestDTO
├── Identificador: Guid
├── Url: string                          → URL do Git (única — chave de deduplicação)
├── Nome: string                         → nome do diretório criado pelo git clone
├── Titulo: string                       → nome de exibição na UI
├── Cor: string?                         → cor do card (ex.: "#1976d2")
├── BranchBase: string?                  → branch principal (develop, dev, main)
├── IDEIdentificador: Guid?              → IDE padrão para abrir a pasta raiz
├── PerfilVSCode: string?                → perfil VSCode/Kiro padrão
├── Indice: int                          → posição na ordenação
├── Subdiretorio: string?                → subpasta de trabalho para monorepos
├── CliComando: string?                  → CLI para abrir (Kiro, Claude, etc.)
├── CliComandoComplementar: string?      → argumentos extras para a CLI
├── PerfilTerminal: string?              → perfil do terminal
├── ComplementoTerminal: string?         → complemento de comando ao abrir terminal
├── AbrirWorkspace: bool                 → abrir workspace ou pasta (default true)
├── Projetos: ProjetoDTO[]               → subprojetos com comandos
├── Agregados: Guid[]?                   → outros repositórios clonados junto
├── Menus: MenuDTO[]?                    → ações rápidas nas pastas
├── Perfis: PerfilMarcacaoDTO[]?         → perfis de marcação
├── CodigosTarefa: CodigoTarefaDTO[]?    → autopreenchimento no clone
├── UrlBaseGestorTarefas: string?        → link do Jira, YouTrack, etc.
├── PastaCentralizadora: string?         → pasta centralizadora que agrupa clones
├── CaminhoChaveSSH: string?             → chave SSH específica (GIT_SSH_COMMAND)
├── GitHubToken: string?                 → token exportado como GH_TOKEN
├── BranchesAdicionais: string[]?        → refs extras buscadas no clone rápido
└── ComandoAposClone: string?            → comando executado ao fim do clone
```

### Subentidades

```
ProjetoDTO
├── Identificador: Guid
├── Nome: string
├── Subdiretorio: string?
├── PerfilVSCode: string?
├── PerfilTerminal: string?
├── ComplementoTerminal: string?
├── ArquivoCoverage: string?
├── Expandido: bool
├── Indice: int
└── Comandos: ComandoDTO { Instalar, Iniciar, Buildar, IDEIdentificador }

MenuDTO
├── Identificador: Guid
├── Titulo: string
├── Tipo: string                         → APLICAR_ARQUIVO | APLICAR_PASTA | COMANDO_AVULSO
├── Arquivos: ArquivosDTO[]?             → { Arquivo, Destino, IgnorarGit }
├── Pastas: PastaDTO[]?                  → { Origem, Destino }
├── Comandos: string[]?
├── Ativo: bool
└── Indice: int

PerfilMarcacaoDTO
├── Identificador: Guid
├── Nome: string
├── Projetos: PerfilMarcacaoProjetoDTO[] → { IdentificadorProjeto, Comandos[] }
├── AbrirIDE: bool
├── AbrirCLI: bool
├── ExecutarAposAplicar: bool
└── Indice: int

CodigoTarefaDTO
├── Identificador: Guid
├── Iniciais: string                     → ex.: "FATWEB", "TC"
├── BranchPrincipal: string
├── CriarBranchRemoto: bool
├── ClonarAgregados: bool
├── BaixarHistoricoCompleto: bool
├── HabilitarTipos: bool
└── TiposHabilitados: string[]?          → ["feature", "bugfix", "hotfix"]
```

## Regras de negócio

- **URL única**: `RepositorioJsonService.AddAsync` lança exceção se a URL já existir.
- **`Nome`**: deve coincidir com o nome da pasta criada pelo `git clone`.
- **Update preserva ID**: `UpdateAsync` usa `with { Identificador = identificador }` — o `Guid` da rota prevalece.
- **Agregados**: referenciados por `Guid`; impactam clone (baixam no mesmo diretório), pastas (exibem projetos dos agregados) e comandos (diretório resolvido pelo `Nome` do agregado).
- **Aba Tarefas**: `CodigosTarefa` e `UrlBaseGestorTarefas` são editados na aba Tarefas do cadastro (`TarefasCadastro.vue`) e persistidos junto com o repositório ou pelos endpoints dedicados de códigos de tarefa.
- **Atalho direto para edição**: `RepositoriosView.vue` aceita a query `?editar={id}` na montagem para abrir diretamente o repositório correspondente em modo de edição (usado pelo atalho no menu da pasta em `CardPasta.vue`).

## Endpoints — `RepositorioController` (`/api/repositorios`)

```
GET    /api/repositorios                              → lista todos ordenados por Indice
POST   /api/repositorios                              → cadastra (rejeita URL duplicada)
PUT    /api/repositorios/{id}                         → atualiza (preserva Identificador)
DELETE /api/repositorios/{id}                         → remove
PUT    /api/repositorios/indices                      → reordena
GET    /api/repositorios/codigos-tarefa/{iniciais}    → busca código de tarefa + repositório
POST   /api/repositorios/{id}/codigos-tarefa          → adiciona código de tarefa
PUT    /api/repositorios/{id}/codigos-tarefa/{codId}  → atualiza código de tarefa
DELETE /api/repositorios/{id}/codigos-tarefa/{codId}  → remove código de tarefa
```

## Arquivos envolvidos

```
frontend/src/views/RepositoriosView.vue
frontend/src/components/repositorios/*.vue
frontend/src/components/repositorios/menuItemCadastro/*.vue
frontend/src/services/RepositoriosService.ts
frontend/src/models/RepositorioModel.ts
frontend/src/models/ProjetoModel.ts
frontend/src/models/MenuModel.ts
frontend/src/models/PerfilMarcacaoModel.ts
frontend/src/models/PerfilMarcacaoProjetoModel.ts
frontend/src/types/index.ts
backend/src/Controllers/RepositorioController.cs
backend/src/Services/RepositorioJsonService.cs
backend/src/DTOs/RepositorioRequestDTO.cs
backend/src/DTOs/RepositorioIndiceRequestDTO.cs
backend/src/DTOs/CodigoTarefaDTO.cs
```
