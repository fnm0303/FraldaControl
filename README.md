# FraldaControl

Aplicação web para uma única família controlar o estoque de fraldas de bebê. O planejamento de produto, as decisões técnicas e o runbook operacional ficam em [`docs/`](docs).

**Status:** Fases 0 (Fundação), 1 (Cadastros), 2 (Estoque), 3 (Configuração e acesso) e 4 (Produção) concluídas. A Fase 4 foi publicada e validada em produção na Azure em 18 e 19/12/2026; o registro está na seção 9 do [runbook operacional](docs/runbook-operacao.md).

## Requisitos

- .NET SDK **10.0.405** ou superior (fixado em `global.json`).
- Ferramentas locais do repositório: `dotnet tool restore`.
- HTTPS de desenvolvimento: `dotnet dev-certs https --trust`.
- IDE com suporte ao formato `.slnx` (Visual Studio 2022 17.14+ ou superior, Rider 2025.1+). Em qualquer ambiente com o SDK 10, os comandos `dotnet` funcionam normalmente.

## Primeira execução

As credenciais do Admin inicial **não** ficam no repositório. Configure-as em user-secrets antes de subir a aplicação:

```powershell
dotnet tool restore

dotnet user-secrets set "Seed:AdminEmail" "admin@fraldacontrol.local" --project src/FraldaControl.Web
dotnet user-secrets set "Seed:AdminPassword" "<senha com 10+ caracteres, letras e números>" --project src/FraldaControl.Web

dotnet run --project src/FraldaControl.Web
```

Acesse a URL exibida no console. Sem um Admin cadastrado e sem as credenciais de seed, a aplicação falha ao iniciar com uma mensagem explicando o que configurar.

O banco de desenvolvimento é criado em `src/FraldaControl.Web/fraldacontrol.dev.db`. As chaves de Data Protection ficam em `src/FraldaControl.Web/keys/` e os backups em `src/FraldaControl.Web/backups/`; todos são ignorados pelo Git. Em `Development` o backup diário fica desabilitado; ao iniciar com um banco já existente é gerado um snapshot pré-deploy, e o Admin pode baixar uma cópia do banco pelo botão **Baixar backup** em **Configurações**.

## Comandos

```powershell
dotnet build FraldaControl.slnx -c Release
dotnet test FraldaControl.slnx -c Release
dotnet format FraldaControl.slnx
dotnet tool restore
```

Migrations (a aplicação aplica as pendentes na inicialização):

```powershell
dotnet ef migrations add <Nome> -p src/FraldaControl.Infrastructure -s src/FraldaControl.Web
```

## Produção

Em produção a aplicação está publicada em **https://fraldacontrol-prod.azurewebsites.net**, no App Service Linux `fraldacontrol-prod` (plano **F1**, Canada East), com SQLite em `/home/data/fraldacontrol.db`, chaves em `/home/keys` e backups em `/home/backups`. O F1 não oferece Always On: a instância pode dormir após ~20 min sem tráfego e o backup diário só roda enquanto a aplicação está ativa; o backup manual pelo Admin e o snapshot pré-deploy de cada deploy/restart continuam disponíveis.

O workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml) restaura, verifica a formatação, compila e testa em `Release`; em push na `main`, publica o projeto Web como artefato e faz o deploy no Azure App Service.

Antes de avançar a `main`, configure no GitHub em **Settings > Secrets and variables > Actions**:

- **Variable** `AZURE_WEBAPP_NAME`: nome do App Service.
- **Secret** `AZURE_WEBAPP_PUBLISH_PROFILE`: XML do publish profile do App Service.

Para o deploy por publish profile, o SCM Basic Auth Publishing Credentials deve estar habilitado (o FTP/FTPS permanece desabilitado). Se a CLI retornar o perfil com `REDACTED`, obtenha o XML pelo portal ou pelo endpoint ARM `publishxml`, conforme o runbook.

O provisionamento do App Service, o Key Vault, as app settings de produção (`/home/data`, `/home/keys`, `/home/backups`), o deploy, o rollback, o backup/restauração e os smoke tests estão no [runbook operacional](docs/runbook-operacao.md).

## Estrutura

```text
src/
  FraldaControl.Domain/          Entidades, enums, invariantes
  FraldaControl.Application/     Casos de uso, DTOs, abstrações
  FraldaControl.Infrastructure/  EF Core, Identity, migrations, seed, backup
  FraldaControl.Web/             Controllers, Views, composição
tests/
  FraldaControl.Domain.Tests/
  FraldaControl.IntegrationTests/
docs/
  planejamento-produto.md
  decisoes-tecnicas.md
  runbook-operacao.md
```

## Fases

O roadmap técnico está na seção 12 de [`docs/decisoes-tecnicas.md`](docs/decisoes-tecnicas.md). As Fases 0 e 1 entregam a fundação técnica, o login e os cadastros de marcas, tamanhos e produtos; a Fase 2 entrega movimentações, saldo derivado, dashboard e alertas de estoque com os padrões globais 20/50; a Fase 3 entrega configuração de estoque por produto com fallback global, gestão de usuários pelo Admin, troca de senha e matriz de permissões validada por testes; a Fase 4 entrega snapshot pré-deploy, backup manual e diário com `VACUUM INTO`, download de backup pelo Admin, reforço de hospedagem para a Azure (cabeçalhos encaminhados, HSTS, HTTPS e cookies seguros), pipeline de publish/deploy e o [runbook operacional](docs/runbook-operacao.md). A Fase 4 está concluída em produção na Azure (Canada East, plano F1), com validação registrada na seção 9 do runbook.
