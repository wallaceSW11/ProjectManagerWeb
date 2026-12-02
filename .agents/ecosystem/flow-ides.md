# Fluxo: IDEs

Ferramentas de desenvolvimento configuráveis no PMW. Qualquer ferramenta que possa ser aberta via linha de comando.

## Estrutura

```
IDEDTO
├── Identificador: Guid
├── Nome: string                    → nome de exibição (ex.: "VS Code")
├── ComandoParaExecutar: string     → comando shell (ex.: "code .")
└── AceitaPerfilPersonalizado: bool → suporta --profile "nome"
```

## IDEs padrão (Migration 001)

| Nome | Comando | Aceita Perfil |
|------|---------|---------------|
| VS Code | `code .` | sim |
| Kiro | `kiro .` | sim |
| Delphi | `bds -pDelphi -rBDSERP110203` | não |

## Como a IDE é usada

- **Abrir projeto específico** (`POST /api/comandos`): usa `Projeto.Comandos.IDEIdentificador`. Se `AceitaPerfilPersonalizado` e `Projeto.PerfilVSCode` preenchido, adiciona `--profile "perfil"`.
- **Abrir pasta raiz** (`POST /api/comandos/abrir-pasta-ide`): usa `Repositorio.IDEIdentificador` e `Repositorio.PerfilVSCode`.
- **Hierarquia**: configuração do projeto prevalece sobre a do repositório.
- **Perfis disponíveis**: detectados automaticamente para VS Code e Kiro via `GET /api/configuracoes/perfis-ide?ide=...`.

## Regras de negócio

- Nome é único — `IDEJsonService.AddAsync` lança exceção se duplicado (case-insensitive).
- Não permite excluir IDE em uso — `DELETE /api/ides/{id}` retorna `409 Conflict` se algum projeto ou repositório referenciar a IDE.

## Endpoints — `IDEController` (`/api/ides`)

```
GET    /api/ides       → lista todas
GET    /api/ides/{id}  → busca por id
POST   /api/ides       → cadastra
PUT    /api/ides/{id}  → atualiza
DELETE /api/ides/{id}  → remove (409 se em uso)
```

## Arquivos envolvidos

```
frontend/src/views/IDEsView.vue
frontend/src/components/comum/SelectPerfilIDE.vue
frontend/src/services/IDEsService.ts
frontend/src/models/IDEModel.ts
frontend/src/types/index.ts              → IIDE
backend/src/Controllers/IDEController.cs
backend/src/Services/IDEJsonService.cs
backend/src/Services/IIDEJsonService.cs
backend/src/DTOs/IDEDTO.cs
backend/src/Services/MigrationService.cs → Migration_001_AddIDEs
```
