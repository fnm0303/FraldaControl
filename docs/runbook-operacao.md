# FraldaControl — Runbook de Operação

**Status:** vigente  
**Versão:** 1.1  
**Data:** 19/12/2026  
**Documentos relacionados:** [decisoes-tecnicas.md](decisoes-tecnicas.md) e [planejamento-produto.md](planejamento-produto.md)

---

## 1. Escopo e topologia

Procedimentos operacionais do FraldaControl em produção. A aplicação roda no **Azure App Service (Linux)** com runtime **.NET 10**, conforme as decisões DT-31 a DT-34.

| Item | Configuração |
|---|---|
| Hospedagem | Azure App Service Linux, runtime .NET 10 |
| Região | Canada East (`canadaeast`) |
| Plano | **F1 (gratuito)** no MVP; B1 ou superior apenas se precisar de Always On |
| Instâncias | **1** — scale-out bloqueado enquanto o banco for SQLite |
| Always On | Não disponível no F1 (a aplicação pode dormir após ~20 min sem tráfego) |
| HTTPS | HTTPS Only e TLS mínimo 1.2; FTPS desabilitado |
| Endereço | `https://<app-name>.azurewebsites.net` (produção: `https://fraldacontrol-prod.azurewebsites.net`) |
| Health check | Endpoint `/health` validado nos smoke tests; recurso de health check da plataforma não configurado no F1 |
| SCM | SCM Basic Auth Publishing Credentials habilitado para publish profile/ZipDeploy; FTP/FTPS desabilitados |
| Deployment slots | Não usados (o swap pode trocar o banco em uso) |
| Banco | SQLite em `/home/data/fraldacontrol.db` |
| Chaves de Data Protection | `/home/keys` |
| Backups | `/home/backups` |
| Logs | Log stream do App Service e `/home/LogFiles` (`*_docker.log`, `StartupLogs/*_success.log` e `StartupLogs/.sources/*_containerStream.log`) |

O diretório `/home` é persistido pelo App Service entre reinícios e deploys. Ainda assim, ele não substitui uma cópia externa do banco.

**Limitação do plano F1:** sem Always On, o App Service pode suspender a instância após cerca de 20 minutos sem tráfego. O primeiro acesso após a ociosidade pode levar ~30 segundos (cold start) e também executa a inicialização com snapshot `pre-deploy`. O backup diário (`Backup:DiarioAtivo=true`) só executa enquanto a aplicação está ativa e o timer reinicia a cada subida/reinício/cold start; a primeira execução ocorre após `Backup:IntervaloHoras` (padrão 24h). O download manual de backup continua disponível sempre que a aplicação responde. Se a rotina diária precisar rodar de forma contínua, avalie migrar para B1 e habilitar Always On.

---

## 2. Convenções

- `<app-name>`, `<resource-group>`, `<plan-name>`, `<vault-name>` e `<region>` são placeholders.
- **Nunca** versionar senhas, publish profile, connection strings com credenciais ou conteúdo da Key Vault.
- Os exemplos de linha de comando usam Bash no Azure Cloud Shell; os mesmos ajustes podem ser feitos no portal do Azure.
- O nome do App Service é único em toda a Azure; escolha um nome disponível antes de provisionar.

---

## 3. Provisionamento do Azure (uma vez)

### 3.1 Criar os recursos

Confirme o runtime disponível para Linux antes de criar o App Service:

```bash
az webapp list-runtimes --os-type linux
```

Depois crie o grupo de recursos, o plano e o App Service:

```bash
az group create --name <resource-group> --location canadaeast

az appservice plan create \
  --name <plan-name> \
  --resource-group <resource-group> \
  --sku F1 \
  --is-linux

az webapp create \
  --name <app-name> \
  --resource-group <resource-group> \
  --plan <plan-name> \
  --runtime "DOTNETCORE:10.0"
```

O MVP de produção usa `canadaeast` e o plano `F1` (gratuito). O F1 não oferece Always On; use `--sku B1` ou superior somente se precisar de Always On.

### 3.2 Ajustes de hospedagem

No portal do Azure, ou pelos comandos equivalentes, confirme:

- **HTTPS Only** habilitado.
- **TLS mínimo 1.2**.
- **FTPS** desabilitado (`Disabled`).
- **Always On**: indisponível no F1; habilitar apenas em B1 ou superior.
- **Scale out** manual em **1 instância** (não habilitar autoscale).
- **Health check** da plataforma: indisponível no F1; o endpoint `/health` da aplicação permanece ativo e é validado nos smoke tests.
- **Application logging** em filesystem, nível Information, com retenção de **30 dias** configurada no portal/ARM.
- **SCM Basic Auth Publishing Credentials** habilitado (o FTP/FTPS continua desabilitado), necessário para obter um publish profile válido para ZipDeploy.
- Sem deployment slots.
- Opcionalmente, **Access Restrictions** para limitar o acesso administrativo (SCM) e o acesso público conforme a necessidade da família.

Exemplos de CLI:

```bash
az webapp update \
  --resource-group <resource-group> \
  --name <app-name> \
  --https-only true

az webapp config set \
  --resource-group <resource-group> \
  --name <app-name> \
  --min-tls-version 1.2 \
  --ftps-state Disabled
```

Para os logs (a CLI 2.94.1 não aceita `--retention-in-days`; a retenção de 30 dias deve ser configurada no portal ou via ARM):

```bash
az webapp log config \
  --resource-group <resource-group> \
  --name <app-name> \
  --application-logging filesystem \
  --level information
```

Para habilitar o SCM Basic Auth Publishing Credentials via ARM (mantendo o FTP desabilitado):

```bash
az rest --method PUT \
  --url "https://management.azure.com/subscriptions/<subscription-id>/resourceGroups/<resource-group>/providers/Microsoft.Web/sites/<app-name>/basicPublishingCredentialsPolicies/scm?api-version=2024-04-01" \
  --body '{"properties":{"allow":true}}'

az rest --method PUT \
  --url "https://management.azure.com/subscriptions/<subscription-id>/resourceGroups/<resource-group>/providers/Microsoft.Web/sites/<app-name>/basicPublishingCredentialsPolicies/ftp?api-version=2024-04-01" \
  --body '{"properties":{"allow":false}}'
```

Em produção (18/12/2026): App Service `fraldacontrol-prod`, `httpsOnly=true`, `minTlsVersion=1.2`, `ftpsState=Disabled`, `alwaysOn=false`, `healthCheckPath=null` e `scm` com `allow=true`.

### 3.3 Key Vault e senha inicial do Admin

A senha de seed do Admin deve ficar em uma Key Vault e ser consumida pelo App Service por meio de managed identity (DT-25).

1. Crie a Key Vault e o segredo da senha inicial:

```bash
az keyvault create \
  --name <vault-name> \
  --resource-group <resource-group> \
  --location canadaeast \
  --enable-rbac-authorization true

az keyvault secret set \
  --vault-name <vault-name> \
  --name fraldacontrol-admin-password \
  --value '<senha com 10+ caracteres, letras e números>'
```

2. Habilite a identidade gerenciada atribuída pelo sistema no App Service:

```bash
az webapp identity assign \
  --resource-group <resource-group> \
  --name <app-name>
```

3. Conceda à identidade permissão de leitura de segredos na Key Vault (RBAC). Se a Key Vault usar access policies (criada sem `--enable-rbac-authorization true`), conceda a permissão **Get secret** à mesma identidade:

```bash
PRINCIPAL_ID=$(az webapp identity show \
  --resource-group <resource-group> \
  --name <app-name> \
  --query principalId -o tsv)

VAULT_ID=$(az keyvault show \
  --name <vault-name> \
  --query id -o tsv)

az role assignment create \
  --assignee-object-id "$PRINCIPAL_ID" \
  --assignee-principal-type ServicePrincipal \
  --role "Key Vault Secrets User" \
  --scope "$VAULT_ID"
```

No modo access policy, o equivalente é `az keyvault set-policy --name <vault-name> --object-id "$PRINCIPAL_ID" --secret-permissions get`.

### 3.4 App settings obrigatórios

Configure as variáveis de ambiente do App Service. O separador `:` da configuração .NET vira `__` no nome da variável.

```bash
az webapp config appsettings set \
  --resource-group <resource-group> \
  --name <app-name> \
  --settings \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__Default="Data Source=/home/data/fraldacontrol.db" \
    DataProtection__KeysPath=/home/keys \
    Backup__Diretorio=/home/backups \
    Backup__DiarioAtivo=true \
    Backup__IntervaloHoras=24 \
    Backup__RetencaoDias=7 \
    Seed__AdminEmail="<e-mail do Admin inicial>" \
    "Seed__AdminPassword=@Microsoft.KeyVault(SecretUri=https://<vault-name>.vault.azure.net/secrets/fraldacontrol-admin-password/)"
```

Observações:

- `ASPNETCORE_ENVIRONMENT=Production` é o padrão do App Service, mas deixá-lo explícito evita ambiguidades.
- O seed do Admin só cria o usuário se **não existir nenhum Admin**; a senha inicial deve ser trocada no primeiro acesso em **Alterar senha**. Depois da troca, atualize o segredo `fraldacontrol-admin-password` na Key Vault com a nova senha (a referência versionless passa a resolvê-la no próximo reinício; o seed só recria o Admin se o banco estiver vazio).
- `Backup__DiarioAtivo` é `true` por padrão fora de Development/Testing; mantê-lo explícito documenta a configuração. No F1, a rotina diária depende de a aplicação estar ativa (ver limitação na seção 1).
- A retenção de backups é de **7 dias** por padrão e sempre preserva o backup mais recente.
- Se a referência da Key Vault não for resolvida, verifique a identidade gerenciada, a permissão na Key Vault e reinicie o App Service.

---

## 4. Configuração do GitHub Actions

O workflow `.github/workflows/ci.yml` executa:

1. **build-test** em pushes e pull requests para `main`: restore, verificação de formatação, build Release, testes, publish do projeto Web e upload do artefato `fraldacontrol-web`.
2. **deploy** somente em push para `main`, após `build-test` passar: baixa o artefato e publica no App Service.

Configure no repositório GitHub, em **Settings > Secrets and variables > Actions**:

| Tipo | Nome | Conteúdo |
|---|---|---|
| Variable | `AZURE_WEBAPP_NAME` | Nome do App Service (`<app-name>`) |
| Secret | `AZURE_WEBAPP_PUBLISH_PROFILE` | Conteúdo XML do publish profile do App Service |

Para obter o publish profile pela CLI:

```bash
az webapp deployment list-publishing-profiles \
  --resource-group <resource-group> \
  --name <app-name> \
  --xml
```

Em algumas versões da CLI/API, o perfil retornado vem mascarado com `REDACTED` (especialmente com o SCM Basic Auth Publishing Credentials desabilitado). Nesse caso, habilite a política `scm` (seção 3.2), mantendo o FTP/FTPS desabilitado, e obtenha o XML pelo portal (**Download publish profile**) ou pelo endpoint ARM `POST .../sites/<app-name>/publishxml?api-version=2024-04-01`, usando o `publishProfile` com `publishMethod=ZipDeploy`.

Cole o XML completo no secret `AZURE_WEBAPP_PUBLISH_PROFILE`.

- Enquanto a variável e o secret não estiverem configurados, um push na `main` fará o job de deploy falhar. Configure-os antes de avançar a `main`.
- O workflow não abre PR nem altera o banco diretamente; migrations e seed rodam na inicialização da aplicação.
- O artefato publicado é imutável e o deploy é serializado pelo grupo de concorrência `deploy-producao`.

---

## 5. Deploy e rollback

### 5.1 Deploy normal

1. Faça merge/push na `main`.
2. Acompanhe o workflow **CI** no GitHub Actions.
3. Confirme que `build-test` e `deploy` concluíram com sucesso.
4. Durante a inicialização, a aplicação:
   - cria os diretórios necessários;
   - gera um snapshot `pre-deploy-*.db` se o banco já existir;
   - aplica migrations pendentes com retry;
   - executa o seed idempotente;
   - inicia o backup diário quando habilitado.
5. Execute os smoke tests da seção 8.

Acompanhe a inicialização pelos logs:

```bash
az webapp log tail \
  --resource-group <resource-group> \
  --name <app-name>
```

No Linux, os logs ficam em `/home/LogFiles/StartupLogs/`: `*_success.log` (snapshot da inicialização bem-sucedida), `.sources/*_containerStream.log` (saída da aplicação em tempo real, incluindo snapshots e backup diário) e `../*_docker.log` (status do container). Acesse pelo Kudu (**Advanced Tools > Debug console / File Manager**) ou via API VFS. O aviso `Failed to determine the https port for redirect` do `HttpsRedirectionMiddleware` é esperado no App Service Linux (o TLS termina no proxy e o redirecionamento HTTP→HTTPS é feito pela plataforma com `httpsOnly=true`).

### 5.2 Rollback de aplicação

- **Sem mudança de schema incompatível:** reexecute o workflow bem-sucedido da versão anterior no GitHub Actions (**Re-run jobs**). O deploy reimplanta o artefato daquela execução. Alternativamente, faça `git revert` do commit problemático e publique a reversão pela `main`.
- **Com mudança de schema ou suspeita de corrupção de dados:** restaure o backup anterior conforme a seção 7 e reimplante o artefato compatível com o snapshot restaurado. Migrations são somente para frente; não tente reverter schema manualmente.

---

## 6. Backup e cópia externa

### 6.1 Rotinas implementadas

| Tipo | Quando ocorre | Prefixo do arquivo | Observação |
|---|---|---|---|
| Pré-deploy | Na inicialização, antes das migrations, se o banco já existe | `pre-deploy-*.db` | Falha é registrada como aviso e não bloqueia a inicialização |
| Diário | A cada `Backup:IntervaloHoras` (padrão 24h), com `Backup:DiarioAtivo=true` | `diario-*.db` | Primeiro backup ocorre após o intervalo; não é gerado imediatamente ao subir. No F1 só roda enquanto a aplicação está ativa |
| Manual | Botão **Baixar backup** em `/configuracoes` (Admin) | `manual-*.db` | O arquivo temporário é apagado após o envio |

- Todos usam `VACUUM INTO`, o que gera um snapshot consistente do SQLite.
- Os arquivos ficam em `Backup:Diretorio` — em produção, `/home/backups`.
- A retenção padrão é de **7 dias** (`Backup:RetencaoDias`), sempre preservando o backup mais recente.
- O download manual responde com `Cache-Control: no-store` e é restrito ao papel `Admin`, com antiforgery.
- No F1 sem Always On, a aplicação pode dormir após ~20 min sem tráfego; a rotina diária é interrompida e o timer reinicia na próxima subida. O backup manual e o snapshot `pre-deploy` (em restart, deploy ou cold start) continuam sendo as cópias de segurança garantidas nessa janela.

### 6.2 Verificar backups no App Service

Via SSH (com a aplicação em execução):

```bash
az webapp ssh \
  --resource-group <resource-group> \
  --name <app-name>
```

Dentro do App Service:

```bash
ls -lh /home/backups
```

Pelo Kudu, use **Advanced Tools > Debug console** ou a API VFS em `https://<app-name>.scm.azurewebsites.net/api/vfs/backups/`.

### 6.3 Cópia externa

O `/home` é persistido, mas a cópia externa é obrigatória para recuperação em caso de perda do App Service:

1. Entre como Admin e abra **Configurações**.
2. Em **Backup do banco de dados**, clique em **Baixar backup**.
3. Guarde o arquivo `.db` fora do App Service (por exemplo, armazenamento pessoal seguro).
4. Faça o download antes de deploys com mudança de schema e periodicamente (sugestão: semanalmente e após mudanças relevantes).

A cópia automática para Blob Storage fica para evolução pós-MVP; no MVP a cópia externa é o download manual pelo Admin.

---

## 7. Restauração do banco

> **Atenção:** a restauração substitui o banco atual por um snapshot. Tudo o que foi gravado depois do snapshot será perdido. Faça isso em janela de baixo uso e registre o resultado na seção 9.

> **Importante no Azure Files (SMB):** **não** remova (`rm`) nem renomeie (`mv`) `/home/data/fraldacontrol.db` com a aplicação em execução. O SQLite mantém o arquivo aberto e o compartilhamento bloqueia a operação; tentativa desse tipo pode causar `ContainerStartupFailure` (exit 134). Pare o App Service antes de trocar o arquivo. Com o app parado, o site principal responde `403`, mas o Kudu (VFS e command API) continua disponível (comportamento validado em produção em 19/12/2026).

1. Obtenha o snapshot desejado: use uma cópia baixada anteriormente (seção 6.3) ou localize um arquivo em `/home/backups` pelo Kudu ou SSH. Se o snapshot estiver apenas na sua máquina, valide-o localmente antes do envio (`PRAGMA integrity_check` = `ok`) e envie-o pelo **Advanced Tools (Kudu) > Debug console / File Manager** (ou VFS PUT) para `/home/backups/<arquivo>.db`.
2. Pare o App Service para liberar o banco. Confirme o estado `Stopped`:

```bash
az webapp stop \
  --resource-group <resource-group> \
  --name <app-name>

az webapp show \
  --resource-group <resource-group> \
  --name <app-name> \
  --query state -o tsv
```

3. Preserve o banco atual para rollback, baixando-o pelo Kudu (**File Manager > `/home/data/fraldacontrol.db` > Download**) ou por VFS GET em `https://<app-name>.scm.azurewebsites.net/api/vfs/data/fraldacontrol.db`. Guarde o arquivo fora do App Service.
4. Remova arquivos auxiliares do SQLite, se existirem (pelo Kudu > Debug console):

```bash
rm -f /home/data/fraldacontrol.db-wal /home/data/fraldacontrol.db-shm /home/data/fraldacontrol.db-journal
```

5. Substitua o conteúdo de `/home/data/fraldacontrol.db` pelo snapshot com o app parado. Pelo Kudu, envie o snapshot com o nome `fraldacontrol.db` para `/home/data`, confirmando a sobrescrita; ou via VFS PUT (credenciais de publicação do App Service, nunca versionadas):

```bash
curl -fsS -X PUT \
  -u "<scm-user>:<scm-password>" \
  -H "If-Match: *" \
  --data-binary @<arquivo>.db \
  "https://<app-name>.scm.azurewebsites.net/api/vfs/data/fraldacontrol.db"
```

Resposta esperada: `204` ao sobrescrever o arquivo existente (`201` se for criado). Uma cópia idêntica de verificação também pode ser comparada por hash; confirme no Debug console do Kudu:

```bash
md5sum /home/data/fraldacontrol.db
ls -l /home/data/fraldacontrol.db
```

6. Inicie o App Service e acompanhe a subida (no F1, a primeira resposta após o `start` pode levar ~30–60s):

```bash
az webapp start \
  --resource-group <resource-group> \
  --name <app-name>

curl -fsS https://<app-name>.azurewebsites.net/health
```

Resposta esperada: `Healthy`. No F1, a primeira resposta após o `start` pode levar ~30–60s; repita a consulta se necessário. Na inicialização, a aplicação gera um novo snapshot `pre-deploy-*.db` do banco restaurado antes das migrations e do seed (quando o banco existe).

7. Execute os smoke tests da seção 8 e confirme:
   - login com a senha vigente no snapshot funciona;
   - senha alterada depois do snapshot é rejeitada;
   - dados/marcadores criados depois do snapshot não existem;
   - dados anteriores ao snapshot permanecem (produto, saldo, usuários).
8. Confirme nos logs (`StartupLogs/.sources/*_containerStream.log`) que a aplicação subiu sem erro de migration ou banco corrompido e registre o resultado na seção 9.

Para validar um backup baixado localmente antes da restauração (se tiver `sqlite3` instalado):

```bash
sqlite3 <arquivo>.db "PRAGMA integrity_check;"
```

Resultado esperado: `ok`.

---

## 8. Smoke tests em produção

Executar após o primeiro deploy, após cada deploy relevante e ao final de um teste de restauração.

### 8.1 Aplicação e segurança

- [ ] `GET https://<app-name>.azurewebsites.net/health` responde `200` com `Healthy`.
- [ ] Acesso via `http://` redireciona para `https://`.
- [ ] Resposta HTTPS contém `Strict-Transport-Security`.
- [ ] Certificado HTTPS válido para `*.azurewebsites.net`.
- [ ] Página de erro em produção não exibe stack trace e mostra o código de rastreio.
- [ ] Cookie de autenticação aparece com `Secure`, `HttpOnly` e `SameSite=Lax`.
- [ ] Scripts e CSS do Bootstrap carregam corretamente (`/lib/bootstrap/...` e `/css/site.css` retornam `200`).

### 8.2 Fluxo funcional

- [ ] Login com o Admin inicial funciona; a senha inicial é trocada no primeiro acesso.
- [ ] Logout funciona e rota autenticada redireciona para `/conta/login` quando anônimo.
- [ ] Admin cria um usuário de teste e confirma que ele consegue entrar.
- [ ] Admin cria marca, tamanho e produto de teste.
- [ ] Entrada em pacote gera saldo correto em unidades.
- [ ] Saída maior que o saldo é rejeitada com mensagem clara.
- [ ] Dashboard exibe o produto, saldo, pacotes/unidades e situação correta.
- [ ] Admin baixa um backup em **Configurações** e o arquivo `.db` é aberto/validado localmente.
- [ ] Dados criados permanecem após reiniciar o App Service (`az webapp restart`).
- [ ] Dados permanecem após um novo deploy.
- [ ] Usuário comum não acessa rotas administrativas nem o download de backup.
- [ ] Restauração em produção preserva os dados do snapshot, rejeita a senha anterior ao snapshot e remove marcadores criados depois dele.

Ao final dos testes em produção, desative os cadastros criados para o teste (marcas, tamanhos e produtos com movimentações não podem ser excluídos; usuários de teste podem ser desativados).

---

## 9. Registro de validação em produção

Validações concluídas em produção (App Service `fraldacontrol-prod`, Canada East, plano F1 Linux) em 18 e 19/12/2026. Os valores de estoque referem-se aos cadastros criados para os smoke tests.

| Validação | Data | Responsável | Resultado |
|---|---|---|---|
| Provisionamento e configuração do App Service | 18/12/2026 | Felipe | Concluído — `rg-fraldacontrol-prod`, `asp-fraldacontrol-prod` (F1 Linux) e `fraldacontrol-prod` em Canada East, runtime .NET 10; HTTPS Only, TLS 1.2+, FTPS `Disabled`, 1 instância, `alwaysOn=false`, `healthCheckPath=null` e logs filesystem Information. |
| Key Vault, managed identity e GitHub Actions | 18/12/2026 | Felipe | Concluído — `kv-fraldacontrol-prod` (RBAC, soft delete) com `Key Vault Secrets User` para a identidade gerenciada do App Service; segredo `fraldacontrol-admin-password` atualizado após a troca de senha do Admin; `AZURE_WEBAPP_NAME` e `AZURE_WEBAPP_PUBLISH_PROFILE` configurados; SCM Basic Auth habilitado apenas para publicação (publish profile real; FTP/FTPS desabilitado). |
| Primeiro deploy e smoke tests | 18/12/2026 | Felipe | Concluído — workflow CI run `50363564011` (attempt 2, commit `a4e1423`) com `build-test` e `deploy` verdes; `/health` 200 `Healthy` com HSTS e `X-Correlation-ID`; HTTP→HTTPS 301; anônimo→login; 404 e 500 sem stack trace; assets 200; cookies; marca, tamanho e produto de teste; entrada de 5 pacotes = 50 unidades; saída acima do saldo rejeitada; usuário comum bloqueado em rotas administrativas; logout. |
| Reinício e persistência dos dados | 18/12/2026 | Felipe | Concluído — `az webapp restart` às 19:00 UTC; snapshot `pre-deploy-20261218-190006-573.db` (204800 bytes, `integrity_check=ok`); após a subida, login do Admin, produto, saldo de 50 unidades e usuário de teste persistiram. Persistência também confirmada após `stop`/`start` em 19/12/2026. |
| Backup manual pelo Admin e validação local | 18/12/2026 | Felipe | Concluído — `POST /configuracoes/backup` retornou 200, 204800 bytes, `Content-Type application/vnd.sqlite3`, `Cache-Control: no-store` e `Content-Disposition attachment; filename=manual-*.db`; arquivo baixado com `integrity_check=ok`, `journal_mode=delete` e contagens esperadas (2 usuários, 2 papéis, 1 produto, 1 movimentação, 6 tamanhos, 1 marca e 1 configuração global). |
| Backup diário | 18/12/2026 | Felipe | Concluído — com `Backup__IntervaloHoras=1`, gerou `diario-20261218-201502-926.db` às 20:15 UTC (204800 bytes, `integrity_check=ok`, `journal_mode=delete`; 2 usuários, 1 produto, 1 movimentação, 6 tamanhos, 1 marca e 1 configuração global); `Backup__IntervaloHoras` restaurado para `24` às 20:20 UTC com reinício e novo `pre-deploy-20261218-202116-257.db`; limitação do F1 documentada (executa somente com a aplicação ativa). |
| Teste de restauração (snapshot A) | 18/12/2026 | Felipe | Concluído — snapshot A (pós-troca de senha) restaurado via Kudu VFS PUT sobre `/home/data/fraldacontrol.db` (HTTP 204) + `az webapp restart`; login com a senha nova funcionou, senha inicial rejeitada, produto, saldo de 50 unidades e usuário de teste preservados, marcador criado após o snapshot ausente; banco baixado com `integrity_check=ok` (1 produto, 0 marcadores, 1 movimentação de entrada, 2 usuários) e novo `pre-deploy-20261218-191252-649.db`. Aprendizado: `rm`/`mv` no banco com o app em execução falharam no Azure Files/SMB e causaram `ContainerStartupFailure` (exit 134); o banco original foi preservado. |
| Procedimento revisado de restauração (app parado + Kudu) | 19/12/2026 | Felipe | Concluído — `az webapp stop` (estado `Stopped`, site principal 403), Kudu VFS e command API acessíveis (200), VFS PUT do banco com app parado (HTTP 204, MD5 idêntico ao arquivo baixado), `az webapp start`, `/health` 200 `Healthy`, novo `pre-deploy-20261219-133155-881.db` e dados preservados. |
| Revisão de logs e segurança | 18/12/2026 | Felipe | Concluído — logs de inicialização (`*_success.log`) e stream do container (`.sources/*_containerStream.log`) revisados: sem senhas, segredo da Key Vault, connection string ou stack trace não tratado; avisos esperados `No XML encryptor configured` e `Failed to determine the https port for redirect`; `fail: HealthChecks` e exit 134 somente durante as tentativas de restauração com `rm`/`mv`; senha inicial rejeitada, segredo da Key Vault atualizado e cookie antiforgery sem `Secure` registrado como hardening pós-MVP. |

---

## 10. Logs, manutenção e diagnóstico

- **Log stream:** `az webapp log tail --resource-group <resource-group> --name <app-name>` ou **Log stream** no portal.
- **Arquivos de log:** `/home/LogFiles` — `*_docker.log` (status do container), `StartupLogs/*_success.log` (snapshot da inicialização) e `StartupLogs/.sources/*_containerStream.log` (saída da aplicação em tempo real, incluindo snapshots e backup diário), acessíveis via Kudu ou `az webapp ssh`.
- **Retenção operacional:** 30 dias para logs (portal/ARM); 7 dias para backups (ajustável em `Backup:RetencaoDias`).
- **Health check:** no F1 o recurso de health check da plataforma não é configurado; `/health` continua sendo o endpoint público de verificação da aplicação e do acesso ao banco, usado nos smoke tests.
- **Reinício:** `az webapp restart --resource-group <resource-group> --name <app-name>` (ou `stop`/`start`).
- **Logs esperados na inicialização:** `Hosting environment: Production`, `Now listening`, migrations aplicadas, snapshot `pre-deploy` criado (quando o banco existe) e seed idempotente; após `Backup:IntervaloHoras` com a aplicação ativa, o backup diário registra o arquivo `diario-*.db` gerado.
- **Avisos esperados (não são falha):** `No XML encryptor configured` (key ring de Data Protection persistido em `/home/keys` sem criptografia adicional de XML no MVP) e `Failed to determine the https port for redirect` (TLS encerrado no proxy; redirecionamento HTTP→HTTPS feito pelo `httpsOnly` da plataforma).
- **Não** devem aparecer nos logs: senhas, tokens, connection strings, conteúdo de secrets ou dados pessoais desnecessários.

### 10.1 Diagnóstico rápido

| Sintoma | Verificação |
|---|---|
| App não inicia | Log stream; credenciais de seed ausentes quando não há Admin; falta de `Backup:Diretorio`; falha de migration; permissão em `/home` |
| Health check `Unhealthy` | Banco inacessível/corrompido, migration pendente ou erro de conexão; logs da aplicação |
| Deploy falha | Secret `AZURE_WEBAPP_PUBLISH_PROFILE`, variável `AZURE_WEBAPP_NAME`, publish profile com `REDACTED`/SCM Basic Auth desabilitado, publish profile expirado/rotacionado ou falha em `build-test` |
| Backup não aparece | `Backup__Diretorio`, permissão de escrita e logs de retenção; lembre que o backup diário só ocorre após `Backup:IntervaloHoras` e, no F1, somente enquanto a aplicação está ativa |
| Erro de banco ocupado | Escritas concorrentes ou backup em andamento; o serviço já tenta novamente com backoff |
| Sessões encerradas após deploy | Confirmar `/home/keys` em `DataProtection__KeysPath` e volume persistente |

### 10.2 Limitações operacionais

- **Não habilitar scale-out** nem deployment slots enquanto o banco for SQLite (DT-12 e DT-31).
- No **F1** não há Always On nem health check configurável na plataforma; a aplicação pode dormir após ~20 min sem tráfego, atrasando o backup diário até a próxima subida.
- **Restauração no Azure Files:** não remover nem renomear o banco com o app em execução; o arquivo aberto pelo SQLite bloqueia `rm`/`mv` no compartilhamento SMB e pode derrubar o container (exit 134). Siga a seção 7.
- Se houver necessidade de mais de uma instância, locks recorrentes, volume/latência acima do aceitável, Always On contínuo ou exigência de SLA, avaliar a migração para Azure SQL conforme DT-35.

---

## 11. Referências

- [Decisões técnicas](decisoes-tecnicas.md) — DT-24, DT-25 e DT-31 a DT-34.
- [Planejamento de produto](planejamento-produto.md) — critérios de aceite do MVP.
- [README](../README.md) — comandos locais e configuração do repositório.
