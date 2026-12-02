---
name: testing
description: Guia oficial de testes do PMW — padrões reais do projeto de testes .NET 9 (xUnit, FluentAssertions, NSubstitute, Coverlet) e status/validação do frontend. Use apenas quando solicitado explicitamente via /testing ou dentro de /pipeline.
---

# Skill: testing (`/testing`)

> **Regra do projeto**: nunca crie ou execute testes unitários durante implementação comum. Esta skill só deve ser usada quando o usuário invocar `/testing` explicitamente ou durante `/pipeline`.

## 1. Backend — .NET 9 (`backend/tests/ProjectManagerWeb.Tests/`)

### Stack real (`ProjectManagerWeb.Tests.csproj`)
- **Framework**: `xunit` 2.7.0 (`[Fact]`, `[Theory]`, `[InlineData]`)
- **Asserções**: `FluentAssertions` 6.12.0 (`resultado.Should().Be(...)`)
- **Mocks**: `NSubstitute` 5.1.0 (`Substitute.For<IServico>()`)
- **Cobertura**: `coverlet.collector` 6.0.0 (`backend/Coverage.runsettings`)
- **Global Usings já configurados no `.csproj`**: `Xunit`, `FluentAssertions`, `NSubstitute` (não repetir `using` nos arquivos).
- **`InternalsVisibleTo`**: `ProjectManagerWeb.csproj` expõe `internal` para `ProjectManagerWeb.Tests`.

### Estrutura de pastas
```
backend/tests/ProjectManagerWeb.Tests/
├── Controllers/       → ex.: UsoControllerTests.cs
├── Services/          → ex.: CloneServiceTests.cs, ConfiguracaoServiceTests.cs, UsoRecursosServiceTests.cs
└── Utils/             → ex.: PathHelperTests.cs, LinuxShellProviderTests.cs, Terminais/ScriptTerminalPosixTests.cs
```

### Convenções reais do repositório
1. **Agrupamento por método via nested classes**: classe externa (`NomeClasseTests`) mantém setup compartilhado (`_sut`, mocks, pasta temp); cada método testado vira uma subclasse pública herdando da externa (`public class NomeMetodo : NomeClasseTests`).
2. **Nomenclatura orientada a cenário de negócio**:
   - `Deve_<acao>_quando_<cenario_de_negocio>`
   - `Nao_deve_<acao>_quando_<cenario_de_negocio>`
   - Descreva comportamento, nunca detalhes internos (ex.: `quando_branch_nao_existe`, não `quando_exit_code_128`).
3. **Isolamento de disco e shell (construtores `internal` + `IDisposable`)**:
   - Serviços que tocam JSON/disco expõem construtor `internal` para caminho temporário (ex.: `ConfiguracaoService(string test_filePath)`, `UsoJsonService(logger, diretorioUso)`, `RelatorioUsoService(..., Action<string> abrirArquivo)`).
   - A classe de teste implementa `IDisposable`, cria `Path.Combine(Path.GetTempPath(), "pmw-tests-" + Guid.NewGuid())` no construtor e apaga no `Dispose()`.
   - Nunca chamar `Process.Start` real nem ler/escrever `%APPDATA%\PMW` ou `~/.config/PMW`.
4. **Code style nos testes**: zero comentários, `if` de 1 linha sem chaves, sem `Console.WriteLine` (use `ITestOutputHelper` se precisar).

### Critério de valor — o que testar vs não testar

| Testar sempre | Não testar nunca |
|---|---|
| Lógica de negócio, validações e regras | DTO, record ou model de dados puro |
| Cálculos, agregações e conversões com regra | Mapeamento trivial campo → campo sem regra |
| Parsers de arquivo/output de comando e montagem de scripts | Enum, constante, interface, DI/options |
| Ramificações, fronteiras (`>=` vs `>`, retenção, intervalos) | Sanidade de ambiente (`> 0`, `<= ProcessorCount`) |
| Tratamento de erro, exceções e fallback de dado legado | Serialização JSON ou comportamento do framework |

**Teste de corte**: se este teste fosse apagado, qual bug de negócio deixaria de ser pego? Se a resposta for "nenhum", não escreva.

### Comandos
```bash
dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj --no-restore
# Filtro por classe específica:
dotnet test backend/tests/ProjectManagerWeb.Tests/ProjectManagerWeb.Tests.csproj --no-restore --filter "FullyQualifiedName~CloneServiceTests"
```
**NUNCA** execute `test-coverage.sh`.

## 2. Frontend — Vue 3 + TypeScript (`frontend/`)

O frontend **atualmente não possui suíte de testes unitários** (não há Vitest/Jest configurado em `frontend/package.json`). Não instale frameworks de teste unitário nem crie arquivos `.spec.ts`/`.test.ts` sem pedido explícito do usuário.

Validação oficial do frontend:
```bash
cd frontend
pnpm run format:check
pnpm run type-check
pnpm run build
```
Para validação visual, console, rede e fluxos de UI em runtime, use o `/browser` nativo do Antigravity (não instale ou use Playwright MCP / Chrome DevTools MCP).
