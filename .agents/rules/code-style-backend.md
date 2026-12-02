---
trigger: always_on
description: Padrão obrigatório de código para backend .NET 9 C# no ProjectManagerWeb (PMW).
---

# Code Style — Backend .NET 9 C#

Boilerplates completos (Controller, `JsonService`, exclusão no Windows): `.agents/skills/validar-code-style/references/backend-boilerplates.md`. Leia antes de criar um arquivo novo.

## Proibido

- Comentários no código — nomes auto-documentados. Zero comentários, inclusive de seção/bloco.
- `if` de uma linha COM chaves `{}` — early return incluso:
  - Certo: `if (item is null) return NotFound();`
  - Errado: `if (item is null) { return NotFound(); }`
- `if`/`else` — use ternário para 2 caminhos ou `switch`/dicionário mapeado para múltiplos.
- AutoMapper — mapeamento manual sempre.
- Expor entidade na response — use DTO.
- Lógica de negócio no controller ou acesso direto a JSON no controller — sempre via `Service`/`JsonService`.
- `.Result` ou `.Wait()` — `async`/`await` sempre.
- Engolir exceção (`catch` vazio) — sempre trate ou relance (exceto fallback intencional de IIS/shell/WebSocket).
- Construtor tradicional quando primary constructor resolve.
- `ActionResult<T>` — use `IActionResult` em todos os endpoints.

## Controle de fluxo e Async

- Early return; sem `if`s aninhados.
- `async`/`await` sempre; sufixo `Async` em métodos assíncronos.

## Controllers e JsonServices

- **Controllers**: finos (só orquestração), `ControllerBase`, primary constructor, retorno `IActionResult`.
- **JsonServices**: concorrência protegida por `SemaphoreSlim(1, 1)` com `LerListaDoArquivoAsync(bool locked)` e `GravarListaNoArquivoAsync(lista, bool locked)` (`locked: true` quando já dentro do semáforo).
- **Upsert explícito**:
  - `PastaJsonService.AddAsync`: upsert (substitui se mesmo diretório)
  - `RepositorioJsonService.AddAsync`: lança exceção se URL duplicada
  - `IDEJsonService.AddAsync` / `SiteIISJsonService.AddAsync`: lança exceção se nome duplicado (case-insensitive)

## DTOs e Nomenclatura

- `XRequestDTO` (input POST/PUT), `XResponseDTO` (response quando difere), `XDTO` (quando serve para ambos).
- PascalCase: classes, interfaces (prefixo `I`), constantes. camelCase: parâmetros e variáveis. Nomes em português (`ObterTodas`, `Cadastrar`, `Clonar`).

## Shell, processos externos e exclusão Windows

- Usar `ShellExecute.ExecutarComando()` / `IShellProvider` / `IShellExecutor`.
- **Abrir pasta no gerenciador de arquivos**: sempre `IShellProvider.AbrirDiretorio(caminho)` / `ComandoService.AbrirDiretorio` (nunca montar `xdg-open`/`explorer` avulso — no Linux `xdg-open` pode retornar sucesso sem abrir nada).
- **IIS**: `Verb = "runas"` e tratar `TimeoutException` com fallback.
- **Exclusão de diretórios no Windows**: remover `FileAttributes.ReadOnly` recursivamente antes de `Directory.Delete` (arquivos `.git` falham com `Access Denied`).

## Migrations

Sistema próprio em `MigrationService` (sem EF Core): criar `Migration_00X_Nome()` e registrar em `ExecuteMigrationsAsync()`. Scripts manuais em `backend/migrations/`.

## Camadas

`Controller → Service / JsonService → arquivo JSON` (`RequestDTO → Service → ResponseDTO`).
