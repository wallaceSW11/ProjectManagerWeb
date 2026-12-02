# Fluxo: Sites IIS e Deploy

Recurso exclusivo de **Windows** — a exibição na UI é controlada por `featuresStore.iis` e `featuresStore.deploy` (vindos de `GET /api/versao/features`).

## Dois controllers separados

| Controller | Rota | Responsabilidade |
|------------|------|------------------|
| `SiteIISController` | `/api/sites-iis` | CRUD de sites configurados em `SiteIIS.json` + deploy automatizado |
| `IISController` | `/api/iis` | Controle direto de sites reais do IIS via `appcmd.exe` (list/start/stop/restart) |

## Estrutura — SiteIIS

```
SiteIISDTO / SiteIISRequestDTO
├── Identificador: Guid
├── Titulo: string              → nome de exibição
├── Nome: string                → nome do site no IIS (usado no appcmd)
├── PastaRaiz: string           → diretório raiz do IIS
├── Pastas: PastaDeployDTO[]    → pastas a publicar
└── PoolsAplicacao: string[]    → pools a parar/iniciar/reciclar

PastaDeployDTO
├── Identificador: Guid
├── DiretorioTrabalho: string   → onde executar o publish
├── ComandoPublish: string      → comando de build
├── CaminhoOrigem: string       → pasta gerada pelo build
├── CaminhoDestino: string      → (legado)
└── NomePastaDestino: string    → subpasta dentro de PastaRaiz ({PastaRaiz}\{NomePastaDestino})
```

## Fluxo de Deploy (`POST /api/sites-iis/{id}/atualizar`)

Orquestrado por `DeployIISService.AtualizarSiteAsync()`:
1. **Build**: para cada pasta executa `Set-Location {dir}` + `Invoke-Expression '{ComandoPublish}'`. Aborta se `$LASTEXITCODE -ne 0`.
2. **Parar serviços**: `appcmd stop site "{Nome}"` + `appcmd stop apppool "{pool}"` para cada pool.
3. **Backup e cópia**: renomeia a pasta atual com timestamp (nunca deleta) e copia a nova versão via `Copy-Item`.
4. **Iniciar serviços**: `appcmd start site "{Nome}"` + `appcmd start apppool "{pool}"` + `appcmd recycle apppool "{pool}"`.

Script salvo em `{BancoPath}\deploy-logs\deploy_{Nome}_{timestamp}.ps1`, executado com elevação UAC (`Verb = "runas"`), retornando imediatamente com log parcial.

## Controle de sites reais (`IISService`)

- **Listagem (`GET /api/iis/sites`)**: 3 estratégias em fallback com cache de 5s (`_cacheSites`):
  1. `appcmd.exe list site` com `RedirectStandardOutput` (timeout 3s)
  2. Fallback: `cmd.exe /C appcmd > arquivo.txt` com `Verb = "runas"` (timeout 5s)
  3. Último recurso: `netstat` para detectar portas ativas
- **Ações**: `iniciar`, `parar`, `reiniciar` via `appcmd` com `Verb = "runas"` (timeout 10s).

## Regras de negócio

- Nome do site é único — `SiteIISJsonService.AddAsync` rejeita duplicata (case-insensitive).
- `GET /api/sites-iis` retorna resumo; detalhes completos via `GET /api/sites-iis/{id}`.
- Deploy exige UAC no Windows e sempre gera backup com timestamp antes da cópia.

## Endpoints

```
GET    /api/sites-iis                   → lista resumo
GET    /api/sites-iis/{id}              → detalhe
POST   /api/sites-iis                   → cadastra
PUT    /api/sites-iis/{id}              → atualiza
DELETE /api/sites-iis/{id}              → remove
POST   /api/sites-iis/{id}/atualizar    → executa deploy

GET    /api/iis/sites                   → lista sites reais do IIS
POST   /api/iis/sites/{nome}/iniciar    → inicia site
POST   /api/iis/sites/{nome}/parar      → para site
POST   /api/iis/sites/{nome}/reiniciar  → reinicia site
POST   /api/iis/sites/acao              → ação genérica { NomeSite, Acao }
```

## Arquivos envolvidos

```
frontend/src/views/SitesIISView.vue
frontend/src/components/sitesiis/*.vue
frontend/src/components/sites/SitesGerenciamento.vue
frontend/src/stores/siteIIS.ts
frontend/src/services/SiteIISService.ts
frontend/src/services/IISService.ts
frontend/src/models/SiteIISModel.ts
frontend/src/models/SiteModel.ts
frontend/src/types/index.ts                    → ISite
backend/src/Controllers/SiteIISController.cs
backend/src/Controllers/IISController.cs
backend/src/Services/SiteIISJsonService.cs
backend/src/Services/DeployIISService.cs
backend/src/Services/IISService.cs
backend/src/DTOs/SiteIISDTO.cs
backend/src/Utils/ShellExecute.cs
```
