# FraldaControl — Runbook de Operação

**Status:** vigente  
**Versão:** 1.0  
**Data:** 18/12/2026  
**Documentos relacionados:** [decisoes-tecnicas.md](decisoes-tecnicas.md) e [planejamento-produto.md](planejamento-produto.md)

---

## 1. Escopo e topologia

Procedimentos operacionais do FraldaControl em produção. A aplicação roda no **Azure App Service (Linux)** com runtime **.NET 10**, conforme as decisões DT-31 a DT-34.

| Item | Configuração |
|---|---|
| Hospedagem | Azure App Service Linux, runtime .NET 10 |
| Plano | Basic (B1) ou superior |
| Instâncias | **1** — scale-out bloqueado enquanto o banco for SQLite |
| Always On | Habilitado |
| HTTPS | HTTPS Only e TLS mínimo 1.2 |
| Endereço | `https://<app-name>.azurewebsites.net` |
| Health check | `/health` |
| Deployment slots | Não usados (o swap pode trocar o banco em uso) |
| Banco | SQLite em `/home/data/fraldacontrol.db` |
| Chaves de Data Protection | `/home/keys` |
| Backups | `/home/backups` |
| Logs | Log stream do App Service e `/home/LogFiles` |

O diretório `/home` é persistido pelo App Service entre reinícios e deploys. Ainda assim, ele não substitui uma cópia externa do banco.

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
az group create --name <resource-group> --location <region>

az appservice plan create \
  --name <plan-name> \
  --resource-group <resource-group> \
  --sku B1 \
  --is-linux

az webapp create \
  --name <app-name> \
  --resource-group <resource-group> \
  --plan <plan-name> \
  --runtime "DOTNETCORE:10.0"
```

### 3.2 Ajustes de hospedagem

No portal do Azure, ou pelos comandos equivalentes, confirme:

- **HTTPS Only** habilitado.
- **TLS mínimo 1.2**.
- **Always On** habilitado.
- **Scale out** manual em **1 instância** (não habilitar autoscale).
- **Health check** apontando para `/health`.
- **FTPS** desabilitado (`Disabled`).
- **Application logging** em filesystem, nível Information, com retenção de **30 dias**.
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
  --always-on true \
  --min-tls-version 1.2 \
  --ftps-state Disabled
```

Configure o caminho do health check em **Monitoramento > Health check** (ou no equivalente de CLI da sua versão) com o valor `/health`.

Para os logs:

```bash
az webapp log config \
  --resource-group <resource-group> \
  --name <app-name> \
  --application-logging filesystem \
  --level information \
  --retention-in-days 30
```

### 3.3 Key Vault e senha inicial do Admin

A senha de seed do Admin deve ficar em uma Key Vault e ser consumida pelo App Service por meio de managed identity (DT-25).

1. Crie a Key Vault e o segredo da senha inicial:

```bash
az keyvault create \
  --name <vault-name> \
  --resource-group <resource-group> \
  --location <region>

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

3. Conceda à identidade permissão de leitura de segredos na Key Vault (RBAC). Se a Key Vault usar access policies, conceda a permissão **Get secret** à mesma identidade:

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
- O seed do Admin só cria o usuário se **não existir nenhum Admin**; a senha inicial deve ser trocada no primeiro acesso em **Alterar senha**.
- `Backup__DiarioAtivo` é `true` por padrão fora de Development/Testing; mantê-lo explícito documenta a configuração.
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

### 5.2 Rollback de aplicação

- **Sem mudança de schema incompatível:** reexecute o workflow bem-sucedido da versão anterior no GitHub Actions (**Re-run jobs**). O deploy reimplanta o artefato daquela execução. Alternativamente, faça `git revert` do commit problemático e publique a reversão pela `main`.
- **Com mudança de schema ou suspeita de corrupção de dados:** restaure o backup anterior conforme a seção 7 e reimplante o artefato compatível com o snapshot restaurado. Migrations são somente para frente; não tente reverter schema manualmente.

---

## 6. Backup e cópia externa

### 6.1 Rotinas implementadas

| Tipo | Quando ocorre | Prefixo do arquivo | Observação |
|---|---|---|---|
| Pré-deploy | Na inicialização, antes das migrations, se o banco já existe | `pre-deploy-*.db` | Falha é registrada como aviso e não bloqueia a inicialização |
| Diário | A cada `Backup:IntervaloHoras` (padrão 24h), com `Backup:DiarioAtivo=true` | `diario-*.db` | Primeiro backup ocorre após o intervalo; não é gerado imediatamente ao subir |
| Manual | Botão **Baixar backup** em `/configuracoes` (Admin) | `manual-*.db` | O arquivo temporário é apagado após o envio |

- Todos usam `VACUUM INTO`, o que gera um snapshot consistente do SQLite.
- Os arquivos ficam em `Backup:Diretorio` — em produção, `/home/backups`.
- A retenção padrão é de **7 dias** (`Backup:RetencaoDias`), sempre preservando o backup mais recente.
- O download manual responde com `Cache-Control: no-store` e é restrito ao papel `Admin`, com antiforgery.

### 6.2 Verificar backups no App Service

```bash
az webapp ssh \
  --resource-group <resource-group> \
  --name <app-name>
```

Dentro do App Service:

```bash
ls -lh /home/backups
```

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

1. Obtenha o snapshot desejado: use uma cópia baixada anteriormente (seção 6.3) ou localize um arquivo em `/home/backups` pelo Kudu ou SSH.
2. Se o snapshot estiver apenas na sua máquina, envie-o pelo **Advanced Tools (Kudu) > Debug console / File Manager** para `/home/backups/<arquivo>.db`.
3. Acesse o shell do App Service (a aplicação precisa estar em execução para o SSH responder):

```bash
az webapp ssh \
  --resource-group <resource-group> \
  --name <app-name>
```

4. Preserve o banco atual e prepare o snapshot restaurado sem sobrescrever o arquivo em uso:

```bash
cd /home/data
cp fraldacontrol.db "fraldacontrol.db.antes-restauracao-$(date -u +%Y%m%d%H%M%S)"
cp /home/backups/<arquivo>.db fraldacontrol.db.restauracao
rm -f fraldacontrol.db-wal fraldacontrol.db-shm fraldacontrol.db-journal
ls -lh fraldacontrol.db.restauracao
```

5. Substitua o banco e saia do SSH:

```bash
mv -f fraldacontrol.db.restauracao fraldacontrol.db
exit
```

6. Reinicie o App Service imediatamente para descartar conexões abertas para o arquivo anterior:

```bash
az webapp restart \
  --resource-group <resource-group> \
  --name <app-name>
```

7. Valide o health check e os smoke tests:

```bash
curl -fsS https://<app-name>.azurewebsites.net/health
```

Resposta esperada: `Healthy`.

8. Confirme nos logs que a aplicação subiu sem erro de migration ou banco corrompido.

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
- [ ] Scripts e CSS do Bootstrap carregam corretamente.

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

Ao final dos testes em produção, desative os cadastros criados para o teste (marcas, tamanhos e produtos com movimentações não podem ser excluídos; usuários de teste podem ser desativados).

---

## 9. Registro de validação em produção

Preencher após executar o provisionamento e os procedimentos deste runbook. Enquanto os itens estiverem pendentes, os critérios de saída da Fase 4 em [decisoes-tecnicas.md](decisoes-tecnicas.md) permanecem abertos.

| Validação | Data | Responsável | Resultado |
|---|---|---|---|
| Provisionamento e configuração do App Service | Pendente | — | — |
| Key Vault, managed identity e GitHub Actions | Pendente | — | — |
| Primeiro deploy e smoke tests | Pendente | — | — |
| Reinício e persistência dos dados | Pendente | — | — |
| Backup manual pelo Admin e validação local | Pendente | — | — |
| Teste de restauração | Pendente | — | — |
| Revisão de logs e segurança | Pendente | — | — |

---

## 10. Logs, manutenção e diagnóstico

- **Log stream:** `az webapp log tail --resource-group <resource-group> --name <app-name>` ou **Log stream** no portal.
- **Arquivos de log:** `/home/LogFiles` (acesse via Kudu ou `az webapp ssh`).
- **Retenção operacional:** 30 dias para logs; 7 dias para backups (ajustável em `Backup:RetencaoDias`).
- **Health check:** o App Service consulta `/health`, que verifica a aplicação e o acesso ao banco.
- **Reinício:** `az webapp restart --resource-group <resource-group> --name <app-name>`.
- **Logs esperados na inicialização:** migrations aplicadas, snapshot `pre-deploy` criado (quando o banco existe) e seed idempotente; após 24h de execução, o backup diário registra o arquivo `diario-*.db` gerado.
- **Não** devem aparecer nos logs: senhas, tokens, connection strings, conteúdo de secrets ou dados pessoais desnecessários.

### 10.1 Diagnóstico rápido

| Sintoma | Verificação |
|---|---|
| App não inicia | Log stream; credenciais de seed ausentes quando não há Admin; falta de `Backup:Diretorio`; falha de migration; permissão em `/home` |
| Health check `Unhealthy` | Banco inacessível/corrompido, migration pendente ou erro de conexão; logs da aplicação |
| Deploy falha | Secret `AZURE_WEBAPP_PUBLISH_PROFILE`, variável `AZURE_WEBAPP_NAME`, publish profile expirado/rotacionado ou falha em `build-test` |
| Backup não aparece | `Backup__Diretorio`, permissão de escrita e logs de retenção; lembre que o backup diário só ocorre após 24h |
| Erro de banco ocupado | Escritas concorrentes ou backup em andamento; o serviço já tenta novamente com backoff |
| Sessões encerradas após deploy | Confirmar `/home/keys` em `DataProtection__KeysPath` e volume persistente |

### 10.2 Limitações operacionais

- **Não habilitar scale-out** nem deployment slots enquanto o banco for SQLite (DT-12 e DT-31).
- Se houver necessidade de mais de uma instância, locks recorrentes, volume/latência acima do aceitável ou exigência de SLA, avaliar a migração para Azure SQL conforme DT-35.

---

## 11. Referências

- [Decisões técnicas](decisoes-tecnicas.md) — DT-24, DT-25 e DT-31 a DT-34.
- [Planejamento de produto](planejamento-produto.md) — critérios de aceite do MVP.
- [README](../README.md) — comandos locais e configuração do repositório.
