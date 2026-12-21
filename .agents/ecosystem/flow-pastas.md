# Fluxo: Pastas (Tela Principal)

Tela principal do PMW (`/`). Lista diretórios físicos dentro do `diretorioRaiz` configurado (e de suas pastas centralizadoras) e permite executar comandos, menus, abrir IDEs/terminais, fixar, ocultar e excluir pastas.

## Listagem

`GET /api/pastas` → `PastaService.ObterTodas()`

### Pastas centralizadoras (abas)

1. Lê `diretorioRaiz`, `diretoriosOcultos` e `pastasCentralizadoras` via `ConfiguracaoService`.
2. Se `diretorioRaiz` for nulo/vazio → retorna lista vazia (sem fallback).
3. Com pastas centralizadoras configuradas:
   - Lista diretórios dentro de cada pasta centralizadora → `NomeAba = nome da pasta centralizadora`.
   - Lista diretórios na raiz (excluindo as centralizadoras) → `NomeAba = "Raiz"`.
4. Sem pastas centralizadoras: todos os diretórios da raiz recebem `NomeAba = "Raiz"`.
5. Remove de `pastas.json` entradas cujo diretório não existe mais no disco.
6. Para cada diretório físico:
   - Sem registro em `pastas.json` → retorna `PastaResponseDTO` mínima (`Diretorio`, `NomeAba`).
   - Com registro → resolve repositório + agregados, monta `ProjetoDisponivelDTO` (com `Comandos`, `NomeIDE`, `IdentificadorRepositorioAgregado`) e preenche `UrlBaseGestorTarefas`.
7. Retorna ordenado por fixadas (`Fixada`/`OrdemFixada`) e `Indice`.

## Endpoints — `PastaController` (`/api/pastas`)

```
GET    /api/pastas                         → lista pastas do disco + metadados
POST   /api/pastas                         → cadastra pasta (upsert em PastaJsonService por Diretorio)
PUT    /api/pastas/indices                 → reordena pastas normais
PATCH  /api/pastas/projetos/expandido      → persiste Projeto.Expandido em repositorios.json
PUT    /api/pastas/{id}/fixar              → fixa pasta no topo
PUT    /api/pastas/{id}/desfixar           → desfixa pasta
PUT    /api/pastas/reordenar-fixadas       → reordena pastas fixadas
GET    /api/pastas/ocultas                 → lista diretórios ocultos (Configuracao.json)
POST   /api/pastas/ocultar                 → adiciona diretório a DiretoriosOcultos
POST   /api/pastas/restaurar               → remove diretório de DiretoriosOcultos
DELETE /api/pastas                         → remove atributos ReadOnly, apaga diretório do disco e remove de pastas.json
```

> **Exclusão no Windows**: `PastaController.ExcluirDiretorio` limpa `FileAttributes.ReadOnly` recursivamente antes de `Directory.Delete` (necessário para arquivos em `.git`).

## Endpoints — `ComandoController` (`/api/comandos`)

```
POST /api/comandos                         → executa comandos selecionados dos projetos (INSTALAR, INICIAR, BUILDAR, ABRIR_NA_IDE)
POST /api/comandos/avulso                  → executa comando livre com perfil de terminal, GitHubToken e complemento
POST /api/comandos/abrir-diretorio         → abre pasta no gerenciador de arquivos do SO (via IShellProvider.AbrirDiretorio)
POST /api/comandos/abrir-historico         → abre o histórico de comandos executados
GET  /api/comandos/historico               → retorna os registros recentes de comandos-executados.txt (ordem reversa e segredos mascarados)
POST /api/comandos/menu                    → executa menu do repositório (APLICAR_ARQUIVO, APLICAR_PASTA, COMANDO_AVULSO)
POST /api/comandos/abrir-pasta-ide         → abre pasta raiz na IDE configurada (com --profile se suportado)
POST /api/comandos/reverter-skip-worktree  → remove skip-worktree/assume-unchanged dos arquivos ignorados na pasta
```

### Comportamento de comandos e execução cross-platform

- `INSTALAR`, `INICIAR`, `BUILDAR`, `ABRIR_NA_IDE` e menus rodam via `IShellProvider` (`WindowsShellProvider` no Windows com PowerShell/Windows Terminal; `LinuxShellProvider` no Linux com `TerminalEmulatorFactory`: Ptyxis ou Ghostty).
- O botão **Executar** em `PastasView.vue` dispara sequencialmente `IDE` do diretório → `CLI` do diretório → projetos na ordem exibida na tela, com os comandos de cada projeto ordenados no padrão de apresentação (`INSTALAR` → `INICIAR` → `BUILDAR` → `ABRIR_NA_IDE`, reforçado também em `ComandoService.ExecutarComando` usando o `GitHubToken` do repositório alvo de cada projeto) e emite uma única notificação (`Comando solicitado`).
- O menu de contexto da pasta (`CardPasta.vue`) oferece o atalho **Editar repositório**, navegando para `/repositorios?editar={repositorioId}&origem=pastas` e abrindo o repositório diretamente em modo de edição; ao salvar (com sucesso) ou cancelar, retorna para `/` (Pastas).
- `ABRIR_DIRETORIO`: sempre via `IShellProvider.AbrirDiretorio(caminho)` — no Linux detecta o gerenciador instalado (nautilus, dolphin, nemo, thunar, pcmanfm) antes de cair em `xdg-open`.
- Menus `APLICAR_ARQUIVO` validam que `Destino` permaneça dentro do diretório da pasta (bloqueando caminhos absolutos e `..`), respeitam pastas existentes com ponto no nome e, com `IgnorarGit = true`, aplicam `skip-worktree` via `ExecutarGit` (`ArgumentList`, `-c core.quotepath=false`, UTF-8, timeout de 30s, `ls-files -- ":(icase,literal)..."` usando o caminho canônico do índice, `ls-files -v -z` na reversão e logs em `ShellExecute.LogComando`), reversível via `POST /api/comandos/reverter-skip-worktree`.

## Link do gestor de tarefas

Se a pasta tiver `codigo` e o repositório tiver `urlBaseGestorTarefas`, `CardPasta.vue` renderiza o título como link `{urlBase}/{codigo}` em nova aba e botão para copiar a URL.

## Frontend

```
frontend/src/views/PastasView.vue
frontend/src/components/pastas/CardPasta.vue
frontend/src/components/pastas/PastaCadastro.vue
frontend/src/components/pastas/PastasOcultas.vue
frontend/src/services/PastasService.ts
frontend/src/services/ComandosService.ts
frontend/src/models/PastaModel.ts
frontend/src/types/index.ts              → IPasta, IProjeto, IMenu, IClone
```

## Backend

```
backend/src/Controllers/PastaController.cs
backend/src/Controllers/ComandoController.cs
backend/src/Services/PastaService.cs
backend/src/Services/PastaJsonService.cs
backend/src/Services/ComandoService.cs
backend/src/Services/ConfiguracaoService.cs
backend/src/Services/RepositorioJsonService.cs
backend/src/Services/IDEJsonService.cs
backend/src/DTOs/Pasta*.cs, ComandoAvulsoRequestDTO.cs, MenuRequestDTO.cs, AbrirPastaIDERequestDTO.cs, ReverterSkipWorktreeRequestDTO.cs, HistoricoComandoResponseDTO.cs
backend/src/Enuns/ETipoComando.cs, ETipoMenu.cs
backend/src/Utils/ShellExecute.cs, IShellProvider.cs, LinuxShellProvider.cs, WindowsShellProvider.cs
```
