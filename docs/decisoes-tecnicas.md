# FraldaControl — Decisões Técnicas

**Status:** vigente  
**Versão:** 1.6  
**Data:** 19/12/2026  
**Documento de produto:** [planejamento-produto.md](planejamento-produto.md)  
**Runbook operacional:** [runbook-operacao.md](runbook-operacao.md)

> Este é o documento central das decisões técnicas do FraldaControl. Escopo, regras de negócio, modelo de domínio e experiência do usuário permanecem no planejamento de produto. Em caso de conflito, este documento prevalece em temas técnicos; o planejamento prevalece em comportamento do produto.

---

## 1. Como usar este documento

- Cada decisão tem um identificador `DT-xx` e um status: **Aceita**, **Proposta** ou **Pendente**.
- Uma decisão só muda com atualização deste documento, incremento de versão e registro da data.
- O índice completo está na seção 14; as pendências técnicas, na seção 15.
- O modelo de entidades e as regras de negócio estão no planejamento de produto (seção 5) e não são repetidos aqui.

| Versão | Data | Alterações |
|---|---|---|
| 1.0 | 10/12/2026 | Versão inicial das decisões técnicas. |
| 1.1 | 15/12/2026 | Ferramentas de qualidade (DT-36), fronteira do Identity (DT-37), erros/health/correlation (DT-38) e solução `.slnx` (DT-39), definidas na implementação da Fase 0. |
| 1.2 | 16/12/2026 | Fase 1 (Cadastros) concluída: estrutura da solução, mapeamento EF, auditoria, harness de integração, seed de tamanhos e critérios de saída atualizados. |
| 1.3 | 16/12/2026 | Fase 2 (Estoque) concluída: padrões globais 20/50, fuso fixo `America/Sao_Paulo`, permissões e dashboard confirmados, mapeamento EF, concorrência/retry, seed, testes Web e critérios de saída atualizados. |
| 1.4 | 17/12/2026 | Fase 3 (Configuração e acesso) concluída: configuração de estoque por produto com fallback global, guarda de exclusão, gestão de usuários, troca de senha, invalidação de sessão, matriz de permissões validada e critérios de saída atualizados. |
| 1.5 | 18/12/2026 | Fase 4 (Produção) implementada e documentada: backup com `VACUUM INTO`, snapshot de inicialização, backup diário, download pelo Admin, pipeline de publish/deploy, hardening de hospedagem e runbook operacional; provisionamento na Azure e validação em produção pendentes. |
| 1.6 | 19/12/2026 | Fase 4 (Produção) validada em produção na Azure (Canada East, plano F1 Linux): deploy, smoke tests, persistência após reinício, backup manual e diário, restauração, revisão de logs e segurança registrados no runbook. Escopo do F1 confirmado: sem Always On, health check da plataforma não configurado e backup diário sujeito à aplicação ativa; SCM Basic Auth habilitado apenas para publicação (FTP/FTPS desabilitado). |

## 2. Princípios técnicos

1. **Simplicidade primeiro:** o produto atende uma família e tem baixo volume de dados; evitar complexidade cerimonial.
2. **Fonte única de verdade:** o saldo é sempre derivado das movimentações.
3. **Segurança por padrão:** autenticação obrigatória, HTTPS, cookies seguros, segredos fora do repositório.
4. **Fronteiras claras:** domínio isolado de infraestrutura e de UI.
5. **Testabilidade:** regras de negócio testáveis sem banco; fluxos críticos cobertos por integração.
6. **Operação recuperável:** backup testado e procedimento de restauração definido.
7. **Sem dependências desnecessárias:** nada de MediatR, AutoMapper, repositório genérico, SPA ou Docker no MVP.

## 3. Stack e dependências

| Item | Tecnologia | Versão | Observação |
|---|---|---|---|
| Runtime | .NET | 10 LTS (C# 14) | Versão de suporte de longo prazo |
| Web | ASP.NET Core MVC + Razor Views | 10 | Server-side rendering |
| UI | Bootstrap | 5.x | Responsivo, mobile-first |
| ORM | EF Core | 10 | Code-first + migrations |
| Banco | SQLite | — | Arquivo local em dev; `/home/data` na Azure |
| Autenticação | ASP.NET Core Identity | 10 | EF stores + roles |
| Testes | xUnit + `Microsoft.AspNetCore.Mvc.Testing` | — | Domínio e integração |
| CI/CD | GitHub Actions | — | Build, teste, publish e deploy |
| Hospedagem | Azure App Service (Linux) | — | Runtime .NET 10 |

**Não utilizados no MVP:** MediatR, CQRS, AutoMapper, repositório genérico, FluentValidation, Serilog, Docker, SPA (React/Vue/Angular), API pública e testes E2E de UI.

**Decisão DT-01:** adotar a stack acima, com versões fixadas no projeto e sem introduzir dependências fora desta lista sem atualização deste documento.

## 4. Arquitetura da solução

### 4.1 Camadas

```mermaid
flowchart TB
    subgraph Apresentacao
        WEB["FraldaControl.Web<br/>Controllers, Views, ViewModels, Identity UI"]
    end
    subgraph Nucleo
        APP["FraldaControl.Application<br/>Casos de uso, DTOs, interfaces, Result"]
        DOM["FraldaControl.Domain<br/>Entidades, enums, regras, exceções"]
    end
    subgraph Infraestrutura
        INF["FraldaControl.Infrastructure<br/>EF Core, repositórios, migrations, seed"]
    end

    WEB --> APP
    WEB -. "composição/DI" .-> INF
    INF --> APP
    APP --> DOM
    INF --> DOM
```

**Regras de dependência:**

- `Domain` não depende de nenhum outro projeto.
- `Application` depende apenas de `Domain`.
- `Infrastructure` implementa as interfaces de `Application` e referencia `Domain`.
- `Web` depende de `Application` e de `Infrastructure` apenas no ponto de composição (`Program.cs`).

### 4.2 Projetos e responsabilidades

| Projeto | Responsabilidade | Referencia |
|---|---|---|
| `FraldaControl.Domain` | Entidades, enums, invariantes, serviços de domínio, exceções | — |
| `FraldaControl.Application` | Casos de uso, DTOs, interfaces de repositório/unit of work, `Result`, validações de aplicação | Domain |
| `FraldaControl.Infrastructure` | `DbContext`, configurações EF, repositórios, migrations, seed, Identity stores, backup | Application, Domain |
| `FraldaControl.Web` | Controllers, ViewModels, Views, filtros, composição de DI, configuração | Application, Infrastructure |
| `FraldaControl.Domain.Tests` | Testes unitários de domínio | Domain |
| `FraldaControl.IntegrationTests` | Testes de integração da aplicação web e do banco | Web |

### 4.3 Estrutura da solução

```text
FraldaControl.slnx
src/
  FraldaControl.Domain/
    Comum/
    Entidades/
    Enums/
    Servicos/
  FraldaControl.Application/
    Abstractions/
      Persistencia/
    Common/
    DTOs/
    Servicos/
  FraldaControl.Infrastructure/
    CopiasBanco/
    Health/
    Identity/
    Persistence/
      Configurations/
      Migrations/
      Repositorios/
      Seed/
  FraldaControl.Web/
    Apresentacao/
    Configuracao/
    Controllers/
    Identity/
    Middleware/
    ViewModels/
    Views/
    wwwroot/
    Program.cs
    appsettings.json
tests/
  FraldaControl.Domain.Tests/
    Entidades/
    Servicos/
  FraldaControl.IntegrationTests/
    Cadastros/
    Configuracao/
    Estoque/
    Infraestrutura/
    Producao/
    Usuarios/
    Web/
docs/
  planejamento-produto.md
  decisoes-tecnicas.md
  runbook-operacao.md
```

- A solução usa o formato `.slnx` (DT-39). A Fase 1 ocupou os diretórios de domínio, aplicação, repositórios EF e seed com os cadastros. A Fase 2 acrescentou enums e `AvaliadorEstoque` no domínio, DTOs e serviços de estoque na aplicação, repositórios de estoque, executor transacional e interceptor SQLite na infraestrutura, e o helper `ApresentacaoEstoque`, controllers/views de movimentações e testes Web na Web. A Fase 3 acrescentou `ConfiguracaoEstoque` no domínio, DTOs e `ServicoConfiguracoes` na aplicação, repositórios de configuração e `UsuarioAdminService` na infraestrutura, e controllers/views de configurações, usuários e troca de senha na Web. A Fase 4 acrescentou `IBackupBancoService` e `BackupBancoDto` na aplicação, `CopiasBanco` (`BackupBancoService`, snapshot de inicialização e backup diário) na infraestrutura, o download de backup na Web, o pipeline de publish/deploy no GitHub Actions e o runbook operacional em `docs/runbook-operacao.md`.
- `Infrastructure/Identity` implementa o Identity e é acessado pela Web por `IAutenticacaoService` e `IUsuarioAdminService` (DT-37).

### 4.4 Fluxo de uma requisição

```text
Controller (MVC)
  → caso de uso (Application)
    → interface de repositório (Application)
      → implementação EF Core (Infrastructure)
        → SQLite
  ← Result/DTO
← ViewModel
← Razor View
```

- Controllers não acessam `DbContext` diretamente.
- Casos de uso não conhecem detalhes de HTTP, Razor ou EF Core.
- Consultas de leitura podem usar projeções diretas (`IQueryable`) encapsuladas em query services de `Application`, sem carregar entidades completas.

### 4.5 Decisões de arquitetura

| ID | Decisão | Consequência |
|---|---|---|
| DT-02 | Clean Architecture em quatro projetos + dois de teste | Fronteiras explícitas; um pouco mais de estrutura inicial |
| DT-03 | ASP.NET Core MVC com Razor; sem SPA e sem API pública | Uma única aplicação, deploy simples, menos JavaScript |
| DT-04 | Casos de uso explícitos em serviços de aplicação; sem MediatR/CQRS | Fluxo rastreável; menos abstração |
| DT-05 | Repositórios específicos por agregado; sem repositório genérico | Interfaces pequenas e nomeadas; menos "magia" |
| DT-06 | Mapeamento manual com extension methods; sem AutoMapper | Menos dependências e erros silenciosos |
| DT-07 | `Result`/`Result<T>` para falhas esperadas; `DomainException` para invariantes | Erros de negócio previsíveis e testáveis |
| DT-08 | `TimeProvider` injetado e `ICurrentUserService` em `Application` | Testes de data/hora e auditoria sem acoplamento à Web |
| DT-37 | O Identity fica em `Infrastructure`; a Web depende apenas de `IAutenticacaoService` (Application) e a Infrastructure implementa com `SignInManager` | Controllers e ViewModels não conhecem tipos do Identity; o fluxo de login é testável |
| DT-39 | Solução no formato `.slnx` (padrão do SDK 10), usada por build, teste e formatação no CI | Arquivo de solução compacto; Visual Studio 2022 17.14+ e Rider 2025.1+ |

## 5. Persistência e modelo de dados

As entidades, campos, relacionamentos e regras de negócio estão no planejamento de produto (seção 5). Esta seção define como eles são implementados.

### 5.1 Identificadores

| ID | Decisão | Consequência |
|---|---|---|
| DT-09 | Chaves primárias e estrangeiras `Guid`, geradas pela aplicação com `Guid.CreateVersion7()` | IDs únicos sem auto-incremento; ordenação temporal e melhor localidade de índice |

- Nenhum `Id` é gerado pelo banco.
- `Guid v7` é obrigatório para novas entidades; não usar `Guid.NewGuid()` (v4) em chaves.
- No SQLite, `Guid` é persistido como `TEXT` (padrão do provider). A otimização para `BLOB` não faz parte do MVP.
- `ApplicationUser` e `ApplicationRole` usam `Guid` como chave e inicializam `Id` no construtor.
- `ConfiguracaoGlobal` é uma linha única identificada por um `Guid` fixo conhecido (constante da aplicação) — **DT-16**.

### 5.2 Mapeamento EF Core

| ID | Decisão | Consequência |
|---|---|---|
| DT-10 | Uma classe `IEntityTypeConfiguration<T>` por entidade, aplicada por assembly | Mapeamento explícito e organizado |
| | Relacionamentos com `DeleteBehavior.Restrict` | Histórico protegido contra exclusões em cascata |
| | Índices únicos com `COLLATE NOCASE` em nomes e combinações | Unicidade sem diferenciar maiúsculas |
| | `CHECK constraints` para quantidades, valores e limites de estoque | Defesa adicional no banco |

- `FraldaControlDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`.
- Unicidades: `Marca.Nome`, `Tamanho.Descricao`, `Tamanho.Ordem`, `Produto (MarcaId, TamanhoId, Descricao)` e `ConfiguracaoEstoque.ProdutoId`.
- Índices de consulta: `Produtos (MarcaId)`, `Produtos (TamanhoId)`, `MovimentacoesEstoque (ProdutoId, DataHora)`, `MovimentacoesEstoque (DataHora)`, `MovimentacoesEstoque (Tipo)` e `MovimentacoesEstoque (RegistradoPorUsuarioId)`.
- `CHECK` mínimos: `Ordem > 0` em `Tamanhos`, `UnidadesPorPacote BETWEEN 1 AND 200` em `Produtos`, `Quantidade > 0`, `QuantidadeUnidades > 0` e `ValorCentavos IS NULL OR ValorCentavos >= 0` em `MovimentacoesEstoque`, `EstoqueMinimoPadrao >= 0` e `EstoqueIdealPadrao >= EstoqueMinimoPadrao` em `ConfiguracoesGlobais`, `EstoqueMinimo >= 0` e `EstoqueIdeal >= EstoqueMinimo` em `ConfiguracoesEstoque`.
- `MovimentacoesEstoque` tem FKs `Restrict` para `Produtos` e `ApplicationUser`; `ConfiguracoesEstoque` tem FK `Restrict` para `Produtos`. `DataHora` é convertida para UTC no SQLite (grava `UtcDateTime` e reconstrói `DateTimeOffset` com offset zero).
- `ConfiguracaoGlobal` é uma linha única com `Id` fixo `11111111-1111-1111-1111-111111111111` e `ValueGeneratedNever()` (DT-16).
- `ConfiguracaoEstoque` é opcional e única por produto; a remoção física da configuração é permitida somente pela ação explícita de remover, voltando ao padrão global (DT-40).
- **DT-13:** enums persistidos como texto; datas em UTC; valores monetários em centavos (`long`); quantidades em `int`.

### 5.3 Saldo derivado

| ID | Decisão | Consequência |
|---|---|---|
| DT-11 | Saldo calculado por consulta agrupada; nenhuma coluna materializada | Fonte única de verdade, sem dessincronização |
| DT-40 | Configuração por produto (`ConfiguracaoEstoque`) opcional, com fallback para `ConfiguracaoGlobal`; remover a configuração volta ao padrão global | Ajuste fino por produto sem duplicar defaults |

- Consulta base: `SUM(CASE WHEN Tipo = 'Entrada' THEN QuantidadeUnidades ELSE -QuantidadeUnidades END)` agrupada por `ProdutoId`.
- Dashboard e listagens usam projeções `AsNoTracking` com o saldo já agregado, evitando N+1.
- Pacotes fechados e unidades avulsas são derivados na aplicação (`saldo / UnidadesPorPacote` e `saldo % UnidadesPorPacote`); o fator usado é o atual do produto, enquanto o histórico preserva o snapshot de `QuantidadeUnidades`.
- Situação (crítico, atenção, OK) é avaliada apenas para produtos ativos com os limites efetivos de cada produto: o mínimo/ideal próprio quando existe configuração, ou os padrões globais quando não existe. Produtos inativos ficam sem situação e fora dos alertas.
- O fallback é aplicado na consulta e na apresentação: `ConfiguracaoProdutoDto` expõe os limites efetivos, a origem (padrão global ou configuração própria) e, quando houver, os limites próprios.
- O total geral do dashboard soma os saldos positivos de **todos** os produtos, inclusive inativos; os contadores de crítico/atenção e a lista "Precisa repor" consideram apenas produtos ativos.
- Se o volume crescer, avaliar tabela de saldo com recálculo — fora do MVP.

### 5.4 Concorrência e integridade

| ID | Decisão | Consequência |
|---|---|---|
| DT-12 | Escritas de movimentação serializadas por `SemaphoreSlim` em processo, dentro de transação, com `busy_timeout=5000` | Evita saldo negativo por corrida em instância única |
| | Journal padrão do SQLite; sem WAL em `/home` na Azure | WAL não é confiável em filesystem de rede |
| | Uma única instância do App Service | SQLite não suporta escrita concorrente entre instâncias |

- A validação de saldo e a gravação ocorrem na mesma transação, executada por `ExecutorEscritaEstoque` sob um `SemaphoreSlim(1, 1)` singleton compartilhado no processo.
- Em falha de negócio (`Result` sem sucesso) ou exceção, a transação é revertida e o `ChangeTracker` é limpo, preservando os dados originais.
- Em edição/exclusão, o saldo resultante é recalculado considerando o efeito antigo e o novo. A edição pode trocar o produto: a origem é validada para não ficar negativa, o destino precisa estar ativo e o produto atual pode permanecer mesmo inativo.
- Excluir uma entrada é bloqueado se o saldo resultante ficar negativo; excluir uma saída sempre é permitido.
- Falha de lock (`SQLITE_BUSY`/`SQLITE_LOCKED`, códigos 5 e 6) é tratada com até 3 tentativas e espera crescente (100 ms, 200 ms), retornando `CodigosErro.BancoOcupado` com mensagem amigável.
- `SqliteBusyTimeoutInterceptor` aplica `PRAGMA busy_timeout = 5000` em cada conexão SQLite.
- O EF Core 10 cria bancos SQLite em WAL por padrão; a inicialização executa `PRAGMA journal_mode = 'delete'` após as migrations para manter o journal padrão na Azure.
- Scale-out permanece bloqueado enquanto o banco for SQLite. Migração para Azure SQL é o caminho de saída (DT-35).

### 5.5 Auditoria e exclusão lógica

| ID | Decisão | Consequência |
|---|---|---|
| DT-14 | `SaveChanges` sobrescrito/interceptor preenche `CriadoEm` e `AtualizadoEm` com `TimeProvider` | Auditoria consistente sem código repetido |
| | `RegistradoPorUsuarioId` preenchido via `ICurrentUserService` | Rastreabilidade das movimentações |
| DT-15 | Cadastros com histórico usam `Ativo = false` em vez de exclusão física | Histórico preservado e reversível |

- Exclusão física só é permitida quando não há dependências.
- Produto inativo não recebe novas movimentações nem entra nos alertas; o Admin ainda pode corrigir o histórico.
- Produto com movimentações ou `ConfiguracaoEstoque` não pode ser excluído (`CodigosErro.ProdutoEmUso`); a UI oculta a exclusão e orienta a desativar, e o POST direto continua bloqueado. A configuração pode ser removida explicitamente, voltando ao padrão global, após o que a exclusão volta a ser permitida se não houver movimentações.
- Reativação é permitida a qualquer momento.
- O snapshot `QuantidadeUnidades` é preservado quando a edição altera apenas data/hora, valor ou motivo; é recalculado com o `UnidadesPorPacote` atual do produto quando muda produto, embalagem ou quantidade.
- O motivo é normalizado (trim; vazio vira nulo) e limitado a 200 caracteres; valor é opcional, não negativo e persistido em centavos com arredondamento `AwayFromZero`.
- A auditoria é aplicada em `FraldaControlDbContext.SaveChanges`/`SaveChangesAsync` sobre entidades `IEntidadeAuditavel`, usando `TimeProvider` em UTC: `CriadoEm` e `AtualizadoEm` são preenchidos na inclusão, e apenas `AtualizadoEm` na alteração. Em `MovimentacaoEstoque`, o usuário responsável é obtido via `ICurrentUserService` (claim `NameIdentifier`) e obrigatório na criação.

### 5.6 Migrations e evolução do schema

| ID | Decisão | Consequência |
|---|---|---|
| DT-17 | Migrations versionadas em `Infrastructure/Persistence/Migrations`; aplicadas na inicialização com retry; somente para frente | Schema reproduzível, sem `EnsureCreated` |

- Comando de criação: `dotnet ef migrations add <Nome> -p src/FraldaControl.Infrastructure -s src/FraldaControl.Web`.
- Nunca editar uma migration já aplicada; criar uma nova.
- A inicialização gera um snapshot `pre-deploy` antes das migrations quando o banco já existe; para restaurações e cópias externas, ver o [runbook operacional](runbook-operacao.md).
- Rollback = restaurar backup + reimplantar o artefato anterior.

### 5.7 Arquivos e connection strings

| Ambiente | Banco | Backups |
|---|---|---|
| Desenvolvimento | `src/FraldaControl.Web/fraldacontrol.dev.db` | `src/FraldaControl.Web/backups/` |
| Testes | Arquivo temporário exclusivo por fábrica de teste | Subpasta temporária da fábrica de teste |
| Produção | `Data Source=/home/data/fraldacontrol.db` | `/home/backups` |

- Os arquivos `*.db`, `*.db-shm` e `*.db-wal`, além das pastas `src/FraldaControl.Web/keys/` e `src/FraldaControl.Web/backups/`, estão no `.gitignore`.
- Diretórios de dados, chaves e backup são criados quando necessários (inicialização, persistência de chaves ou geração de backup).

## 6. Segurança e identidade

### 6.1 Identidade e papéis

| ID | Decisão | Consequência |
|---|---|---|
| DT-18 | ASP.NET Core Identity com `ApplicationUser : IdentityUser<Guid>` e `ApplicationRole : IdentityRole<Guid>`; papéis `Admin` e `Usuario` | Autenticação e autorização nativas, com chaves `Guid` |
| DT-19 | Cadastro público fechado; primeiro Admin por seed; Admin cria contas e redefine senhas; sem confirmação ou recuperação por e-mail | Controle de acesso centralizado e sem dependência de SMTP |
| DT-41 | Gestão de usuários pelo Admin: papel definido apenas na criação; desativar/reativar e redefinir senha; Admin não desativa a própria conta nem o último Admin ativo | Controle centralizado sem troca de papel fora do fluxo de criação |

- O seed do Admin só executa se não existir nenhum usuário no papel `Admin`.
- Se não houver Admin e as credenciais de seed não estiverem configuradas, a aplicação falha ao iniciar com mensagem clara.
- Sem confirmação de e-mail e sem "esqueci minha senha" no MVP.
- Admin lista usuários com nome, e-mail, papel, status e data de criação. A criação valida nome (até 120 caracteres), e-mail único, senha na política vigente e papel `Admin` ou `Usuario`; o papel não é editável depois da criação.
- Desativar é lógica (`Ativo = false`), bloqueia o login e atualiza o `SecurityStamp`; reativar reabilita o login. O Admin não pode desativar a própria conta nem o último Admin ativo.
- Admin redefine a senha diretamente via token de redefinição do Identity (`ResetPasswordAsync`), sujeita à política de senha; o usuário pode trocá-la depois em "Alterar senha" informando a senha atual, a nova senha e a confirmação.

### 6.2 Política de senha e sessão

| ID | Decisão | Consequência |
|---|---|---|
| DT-20 | Senha com mínimo de 10 caracteres, contendo letras e números; sem caractere especial obrigatório; lockout após 5 tentativas por 5 minutos | Equilíbrio entre segurança e uso familiar |
| DT-21 | Cookies `HttpOnly`, `Secure` em produção, `SameSite=Lax`, expiração deslizante de 7 dias; "lembrar-me" por 30 dias | Sessão segura e conveniente em dispositivos próprios |

- `SecurityStampValidatorOptions.ValidationInterval = 5 minutos` em execução normal e `TimeSpan.Zero` no ambiente `Testing`, para refletir desativação e mudança de senha (inclusive nos testes).
- Desativar e reativar um usuário atualizam o `SecurityStamp` (`UpdateSecurityStampAsync`), invalidando sessões ativas no intervalo acima.
- A redefinição de senha pelo Admin usa `ResetPasswordAsync` do Identity; a troca da própria senha valida a senha atual com `ChangePasswordAsync` e renova a sessão atual com `RefreshSignInAsync`.
- Cookie de autenticação `FraldaControl.Auth`; `AcessoNegadoPath` em `/conta/acesso-negado`.
- `SignInManager` personalizado recusa usuários com `Ativo = false` mesmo com senha correta (DT-22).

### 6.3 Autorização

| ID | Decisão | Consequência |
|---|---|---|
| DT-22 | Fallback policy `[Authorize]` global; ações públicas apenas login e health check; usuário inativo não autentica | Nenhuma rota nova fica aberta por esquecimento |
| DT-42 | Usuário comum não edita nem exclui movimentações, inclusive as próprias; somente o Admin corrige o histórico | Rastreabilidade preservada e pendência da Fase 2 encerrada |

**Matriz de permissões:**

| Área | Admin | Usuário |
|---|---|---|
| Dashboard e consulta de saldos | Sim | Sim |
| Consultar produtos, marcas e tamanhos | Sim | Sim |
| Criar/editar/desativar marcas, tamanhos e produtos | Sim | Não |
| Criar movimentações | Sim | Sim |
| Editar/excluir movimentações | Sim | Não |
| Configurações de estoque (globais e por produto) | Sim | Não |
| Gestão de usuários | Sim | Não |
| Alterar a própria senha | Sim | Sim |

- A permissão do Usuário editar/excluir as próprias movimentações foi decidida na Fase 3 (DT-42): não é permitida; a criação fica liberada a ambos e edição/exclusão são restritas ao Admin, com ações administrativas ocultas na UI para o Usuário.
- Configurações de estoque e gestão de usuários exigem papel `Admin`; a troca da própria senha exige apenas autenticação. O fallback policy global mantém novas rotas fechadas por padrão.
- Requisições anônimas são redirecionadas para `/conta/login`; usuário autenticado sem permissão é redirecionado para `/conta/acesso-negado`, que explica a restrição e oferece retorno ao dashboard.
- Permissões são validadas por testes HTTP cobrindo rotas públicas, autenticadas e administrativas (GET e POST) para anônimo, Usuário e Admin.
- As rotas de movimentação seguem `{id:guid}` em edição/exclusão; o formulário recebe data/hora e valor como texto e os converte no controller antes de chamar a aplicação.

### 6.4 Proteção da aplicação

| ID | Decisão | Consequência |
|---|---|---|
| DT-23 | Antiforgery obrigatório em POST + ViewModels específicos (sem binding direto de entidades) | Proteção contra CSRF e overposting |
| DT-24 | HTTPS Only no App Service, HSTS em produção, `UseHttpsRedirection`, `UseForwardedHeaders` e cookies `Secure` | Tráfego criptografado atrás do proxy da Azure |
| DT-25 | Segredos apenas em App Service settings/Key Vault (produção) e user-secrets (desenvolvimento); nenhum segredo no repositório | Redução de vazamento de credenciais |

- Data Protection com key ring persistido em `/home/keys` (produção) e `SetApplicationName("FraldaControl")`.
- Fora de `Development`, ficam ativos `UseForwardedHeaders`, `UseExceptionHandler`, `UseHsts` e `UseHttpsRedirection`. O App Service termina HTTPS e envia `X-Forwarded-For`/`X-Forwarded-Proto`; a aplicação aceita esses cabeçalhos com `ForwardLimit = 1` e `KnownIPNetworks`/`KnownProxies` limpos para funcionar atrás do proxy gerenciado.
- Cookies de autenticação usam `CookieSecurePolicy.Always` fora de `Development`/`Testing` (DT-21). O cookie antiforgery padrão do ASP.NET Core não define `Secure` explicitamente; o acesso HTTP é redirecionado pela plataforma (`httpsOnly=true`) e o cookie de autenticação permanece com `Secure`, `HttpOnly` e `SameSite=Lax`. Avaliar `AntiforgeryOptions.Cookie.SecurePolicy = Always` como hardening pós-MVP.
- Em produção, `Seed:AdminPassword` usa referência da Key Vault resolvida pela managed identity do App Service; nenhum segredo é versionado.
- Acesso administrativo à Azure restrito; senha inicial do Admin trocada no primeiro acesso e segredo da Key Vault atualizado após a troca.
- No MVP o key ring de Data Protection fica persistido em `/home/keys` sem encryptor XML adicional (aviso `No XML encryptor configured` esperado nos logs); o diretório fica restrito ao App Service e ao acesso administrativo. Criptografia das chaves com Key Vault exigiria nova dependência e fica para o pós-MVP.
- Logs não devem conter senhas, tokens ou dados sensíveis.

## 7. Validação, erros e logs

| ID | Decisão | Consequência |
|---|---|---|
| DT-26 | Validação em três camadas: DataAnnotations nos ViewModels, regras de aplicação (`Result`) e invariantes de domínio (`DomainException`) | UI amigável, regras centralizadas e domínio íntegro |
| DT-27 | Controllers convertem `Result` em `ModelState`/`TempData`; middleware global trata exceções e registra logs com correlation ID | Mensagens claras em pt-BR e rastreabilidade |
| DT-38 | Página de erro MVC única em `/erro` e `/erro/{codigo}`, correlation ID em `X-Correlation-ID` e health check anônimo em `/health` | Erros consistentes, rastreáveis e sem stack trace em produção |

- Validação client-side é conveniência, nunca a única barreira.
- Mensagens de negócio em pt-BR, orientadas à ação (ex.: "Estoque insuficiente: disponível 12, solicitado 20.").
- Formulários de configurações e usuários usam DataAnnotations e convertem `Result` em erros de campo ou `TempData`, com mensagens claras para limites inválidos, e-mail duplicado, papel inválido, senha fora da política, usuário inexistente e operações não permitidas.
- Nesta fase, o controller de movimentações mapeia códigos de erro de estoque para os campos do formulário (`ProdutoId` para produto inexistente/inativo, `DataHora` para data futura, `Quantidade` para estoque insuficiente) e usa `TempData` para mensagens de sucesso/erro após redirecionamento.
- Erros de rota/requisição inexistente ou inválida respondem 400/404, e falhas inesperadas 500; validações de formulário MVC reexibem a página com os erros. Requisições não autenticadas redirecionam para `/conta/login`; usuário autenticado sem permissão é redirecionado para `/conta/acesso-negado`.
- Em produção, sem stack trace na tela; página amigável e log detalhado no servidor.
- O correlation ID é reaproveitado do cabeçalho da requisição quando válido ou gerado (Guid); aparece no log, na resposta e na página de erro como código de rastreio.
- Rotas inexistentes respondem 404 com a página de erro mesmo para visitantes anônimos, sem redirecionar para o login.
- A página de erro aceita reexecução de POST e ignora antiforgery, preservando o status original (ex.: 400 de validação CSRF ou de formulário) em vez de responder 405.
- `Result` carrega código estável + mensagem, permitindo testes sem depender de texto.

## 8. Convenções de código e UI

| ID | Decisão | Consequência |
|---|---|---|
| DT-28 | UI pt-BR, responsiva, com Bootstrap; cultura `pt-BR`, moeda `R$`, fuso `America/Sao_Paulo`; datas persistidas em UTC e convertidas na apresentação | Consistência de formato e de horário |
| DT-29 | Rotas de entidade com restrição `{id:guid}`; escrita somente via POST + antiforgery | URLs alinhadas ao tipo das chaves e proteção CSRF |

- Identificadores de código em português sem acentos; `nullable` habilitado; `async/await` em toda I/O; `CancellationToken` nos casos de uso.
- Entidades de domínio não são expostas diretamente às Views; usar ViewModels.
- Entrada monetária em reais no formulário, convertida para centavos na aplicação e formatada na saída.
- `ApresentacaoEstoque` centraliza o fuso fixo `America/Sao_Paulo` (com fallback para Windows), a conversão local ↔ UTC, a formatação de datas (`dd/MM/yyyy HH:mm`), moeda (`R$`), quantidades (`2 pacotes (60 un.)`), saldo (`2 pacotes fechados + 12 unidades avulsas`) e badges, além do parsing tolerante de data/hora e valor (`59,90` ou `59.90`).
- O filtro de período de movimentações usa datas locais na UI, convertendo o início do dia local para UTC e o fim para o início do dia seguinte (fim exclusivo).
- Produto inativo aparece desabilitado no select de movimentação, exceto o produto atual durante a edição, que pode permanecer selecionado; trocar para um produto inativo é rejeitado.
- O menu administrativo do Admin exibe Configurações e Usuários; o menu do usuário autenticado exibe Alterar senha.
- A tela de configurações mostra padrões globais editáveis e a lista de produtos com limites efetivos, origem (padrão global ou configuração própria) e ações de configurar, editar e remover; a tela do produto permite salvar a configuração própria ou removê-la.
- A tela de usuários lista nome, e-mail, papel, status e data de criação, com ações de redefinir senha, desativar e reativar; o formulário de criação permite escolher Admin ou Usuario.
- Produtos com movimentações ou configuração de estoque não exibem a ação Excluir na lista nem nos detalhes; a UI orienta a desativar.
- Sem framework JavaScript de SPA; JavaScript apenas para melhorias pontuais.
- Tabelas responsivas com rolagem horizontal em telas pequenas; formulários em coluna única.

## 9. Testes e qualidade

| ID | Decisão | Consequência |
|---|---|---|
| DT-30 | xUnit para domínio e `WebApplicationFactory` + SQLite em arquivo temporário para integração; sem testes E2E de UI no MVP | Regras e fluxos críticos protegidos com baixo custo |
| DT-36 | Ferramentas de qualidade desde a Fase 0: Central Package Management, analyzers do SDK com warnings como erro, `.editorconfig` e `dotnet format --verify-no-changes` no CI | Build reprodutível e estilo consistente sem revisão manual |

- `Directory.Packages.props` centraliza as versões; `Directory.Build.props` aplica `nullable`, warnings como erro, analyzers e `ContinuousIntegrationBuild` no CI.
- `global.json` fixa o SDK `10.0.405` com `rollForward: latestFeature`.
- "Cultura invariável no build" significa build determinístico no CI; a aplicação em execução usa `pt-BR` (DT-28).
- Código gerado em `Infrastructure/Persistence/Migrations/*.cs` é isento da regra CA1861 no `.editorconfig`.
- Os projetos de teste foram criados vazios na Fase 0 e, na Fase 1, passaram a cobrir o domínio de cadastros e os fluxos de integração; a Fase 2 acrescentou domínio de estoque, integração transacional e testes Web via HTTP; a Fase 3 acrescentou domínio de configuração de estoque, integração de configurações/fallback/guarda de exclusão, gestão de usuários e senha e testes Web da matriz de permissões; a Fase 4 acrescentou testes de backup, retenção, snapshot de inicialização, download pelo Admin e cabeçalhos encaminhados.
- Os testes de integração usam `FabricaAplicacao` (`WebApplicationFactory<Program>`) com SQLite em arquivo temporário, `DataProtection:KeysPath` temporário, `Backup:Diretorio` em subpasta temporária, `Backup:DiarioAtivo=false`, ambiente `Testing` (com `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero`) e Admin de seed próprio; a fábrica limpa os pools do SQLite e remove o diretório ao ser descartada. Nenhum teste grava `keys/`, `.db` ou backups no repositório.
- Os testes Web usam `HttpTestes` (cliente sem redirecionamento automático, extração de token antiforgery e decodificação de HTML) e `WebEstoqueHelper` para semear movimentações; casos de integração de estoque usam `EstoqueHelper` e `UsuarioAtualTeste`.

**Domínio:**

- Saldo com entradas e saídas.
- Conversão pacote → unidades e snapshot, incluindo preservação/recomposição na edição.
- Status de estoque nos limites exatos (crítico, atenção, OK).
- Saída maior que o saldo, data futura, quantidade e valor inválidos.
- Regras de exclusão e desativação.
- Configuração mínimo/ideal (`ConfiguracaoGlobal` e `ConfiguracaoEstoque`), incluindo mínimo > ideal, produto obrigatório e padrões globais 20/50.

**Integração:**

- Login/logout e redirecionamento para login.
- Autorização por papel (Usuário não acessa cadastros/configurações/usuários nem edição/exclusão de movimentações).
- CRUD de marca, tamanho e produto com unicidade.
- Filtros, vínculos ativos/inativos e bloqueio de exclusão de marca/tamanho com produtos.
- Auditoria em UTC (`CriadoEm`/`AtualizadoEm`).
- Entrada em pacote com saldo correto e snapshot.
- Rejeição de saída que deixaria saldo negativo, com a mensagem exata de estoque insuficiente.
- Edição/exclusão de movimentação com revalidação de saldo, rollback em falha e troca de produto validando origem/destino.
- Concorrência: duas saídas simultâneas não deixam saldo negativo; conexões aplicam `busy_timeout = 5000`.
- Dashboard com total de saldos positivos de todos os produtos, alertas apenas de ativos, ordenação de "Precisa repor" e últimas 10 movimentações.
- Listagem de movimentações com filtros por produto, tipo, período e usuário e paginação de 50 itens.
- Seed de tamanhos e `ConfiguracaoGlobal` idempotentes, sem sobrescrever valores existentes.
- Bloqueio de exclusão de produto com movimentações ou configuração e preservação do snapshot ao alterar `UnidadesPorPacote`.
- Configuração global editável, configuração por produto com fallback, remoção e validação de limites.
- Gestão de usuários: listagem, criação com papéis, e-mail duplicado, política de senha, desativação/reativação, bloqueio de autodesativação e do último Admin ativo, redefinição de senha e invalidação de sessão via `SecurityStamp`.
- Troca da própria senha em serviço e via HTTP, com validação de senha atual, confirmação e política.
- Testes Web de dashboard, produtos, movimentações (permissões, CRUD, filtros, paginação, fuso, valores, saldo insuficiente, produto inativo e antiforgery).
- Testes Web de configurações, usuários, conta e matriz de permissões Admin × Usuário × anônimo para todas as rotas sensíveis (GET e POST), incluindo acesso negado.
- Backup via `VACUUM INTO`: arquivo SQLite válido com os dados, retenção removendo backups antigos, preservação do mais recente e snapshot `pre-deploy` na inicialização quando o banco já existe.
- Download de backup pelo Admin: anônimo redirecionado ao login, Usuário redirecionado ao acesso negado, Admin recebe arquivo SQLite válido com `Cache-Control: no-store` e o temporário é removido após o envio.
- Cabeçalhos encaminhados atrás do proxy: `X-Forwarded-Proto: https` é aceito e a resposta inclui HSTS.
- Banco isolado por fábrica de teste e removido ao final.

**Meta:** cobertura alta no domínio (próxima de 100% das regras) e fluxos críticos de integração cobertos. Sem testes E2E de navegador no MVP; os fluxos Web são cobertos por testes de integração HTTP com `WebApplicationFactory`.

## 10. Configuração e bootstrap

### 10.1 Configurações

| Chave | Desenvolvimento | Produção |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` | `Production` |
| `ConnectionStrings:Default` | `appsettings.Development.json` (`Data Source=fraldacontrol.dev.db`) | App Service setting (`Data Source=/home/data/fraldacontrol.db`) |
| `DataProtection:KeysPath` | `keys` (pasta do projeto, ignorada pelo Git) | `/home/keys` |
| `Backup:Diretorio` | `backups` (pasta do projeto, ignorada pelo Git) | `/home/backups` |
| `Backup:DiarioAtivo` | `false` em `appsettings.Development.json` (e desabilitado em `Testing`) | `true` (padrão fora de Development/Testing) |
| `Backup:IntervaloHoras` | padrão `24` | `24` (opcional, mínimo 1h) |
| `Backup:RetencaoDias` | padrão `7` | `7` (opcional, mínimo 1 dia) |
| `Seed:AdminEmail` | user-secrets | App Service setting / Key Vault |
| `Seed:AdminPassword` | user-secrets | App Service setting / Key Vault (referência) |
| `Seed:AdminNomeCompleto` | opcional (padrão "Administrador") | opcional |

- `appsettings.json` não contém connection string; a ausência da chave encerra a inicialização com mensagem explicando onde configurá-la.
- No App Service, chaves com `:` são definidas como variáveis de ambiente substituindo `:` por `__` (ex.: `ConnectionStrings__Default`, `DataProtection__KeysPath`, `Backup__Diretorio`, `Seed__AdminPassword`).
- O serviço de backup exige `Backup:Diretorio` configurado e falha com mensagem explícita se estiver ausente; a senha de seed do Admin deve ser referenciada da Key Vault via managed identity (DT-25).
- `dotnet user-secrets init` já está aplicado ao projeto Web; o `UserSecretsId` não é segredo.

### 10.2 Sequência de inicialização

1. Criar o diretório do banco (dados) e o diretório de chaves, se necessário.
2. Se o arquivo do banco já existir, gerar um snapshot `pre-deploy-*.db` em `Backup:Diretorio` antes das migrations; na primeira execução (banco inexistente) essa etapa é ignorada. Falha no snapshot é registrada como aviso e não impede a inicialização.
3. Aplicar migrations pendentes com retry (5 tentativas com espera crescente) e forçar `journal_mode = 'delete'`.
4. Garantir os papéis `Admin` e `Usuario`.
5. Executar seed idempotente:
   - Admin inicial, se não houver usuário no papel `Admin` (credenciais obrigatórias).
   - Tamanhos RN (1), P (2), M (3), G (4) e XG (5), por descrição, sem duplicar; se a ordem estiver ocupada por outro tamanho, registra aviso e pula o padrão.
   - `ConfiguracaoGlobal` (mínimo 20 e ideal 50) criada de forma idempotente pelo `Id` fixo, sem sobrescrever valores existentes e mesmo quando já existe um Admin.
6. Iniciar o pipeline HTTP e o `BackgroundService` de backup diário (quando habilitado), que gera `diario-*.db` a cada `Backup:IntervaloHoras` (padrão 24h), com o primeiro backup após o intervalo.

- Seed não cria marcas nem produtos.
- Em produção, migrations e seed rodam na única instância; não há execução concorrente.
- Falha de migration ou falta de credenciais de seed encerra a inicialização; o health check não fica saudável.

## 11. Deploy e operação

### 11.1 Topologia

| ID | Decisão | Consequência |
|---|---|---|
| DT-31 | Azure App Service (Linux), runtime .NET 10, plano F1 (gratuito) em Canada East, **1 instância**, sem Always On no F1, HTTPS Only, TLS 1.2+, FTPS desabilitado e `/health` validado (health check da plataforma indisponível no F1) | Simplicidade e baixo custo, compatível com SQLite |

- Domínio `*.azurewebsites.net` no MVP; domínio personalizado é opcional. Access Restrictions por IP podem ser usadas conforme a necessidade.
- Deployment slots e scale-out não são usados com SQLite (o swap pode trocar o arquivo em uso e múltiplas instâncias geram escritas concorrentes).
- `/health` verifica a aplicação e o acesso ao banco e é exercitado nos smoke tests; no F1 o recurso de health check gerenciado da plataforma não é configurado.
- Produção (provisionada em 18/12/2026): App Service `fraldacontrol-prod`, plano `asp-fraldacontrol-prod` F1 Linux em Canada East, região `canadaeast`. O F1 não oferece Always On e pode suspender a instância após ~20 min sem tráfego; o backup diário só executa enquanto a aplicação está ativa e o timer reinicia a cada subida. A cópia manual pelo Admin e o snapshot `pre-deploy` continuam disponíveis; se a rotina diária contínua for necessária, avaliar B1 com Always On.
- SCM Basic Auth Publishing Credentials habilitado exclusivamente para publicação via publish profile/ZipDeploy; FTP/FTPS permanece desabilitado.
- App settings de produção: `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Default="Data Source=/home/data/fraldacontrol.db"`, `DataProtection__KeysPath=/home/keys`, `Backup__Diretorio=/home/backups`, `Backup__DiarioAtivo=true`, `Backup__IntervaloHoras=24`, `Backup__RetencaoDias=7`, `Seed__AdminEmail` e `Seed__AdminPassword` como referência da Key Vault resolvida por managed identity.
- Provisionamento, configuração do Key Vault, deploy, backup, restauração e smoke tests estão no [runbook operacional](runbook-operacao.md).

### 11.2 Pipeline

| ID | Decisão | Consequência |
|---|---|---|
| DT-32 | GitHub Actions: restore → verificação de formatação → build Release → test → publish → deploy com `azure/webapps-deploy` e publish profile em secret | Entrega reproduzível e testada antes do deploy |

- Workflow `.github/workflows/ci.yml`, disparado por push e pull request para `main`.
- `build-test` executa restore, `dotnet format --verify-no-changes`, build Release, testes, publish do projeto Web e upload do artefato `fraldacontrol-web` com `actions/upload-artifact@v4`.
- O job `deploy` depende de `build-test`, executa somente em push para `main`, baixa o artefato e publica com `azure/webapps-deploy@v3`, usando `vars.AZURE_WEBAPP_NAME` e `secrets.AZURE_WEBAPP_PUBLISH_PROFILE`. A concorrência `deploy-producao` não cancela um deploy em andamento.
- Pull requests executam somente build e testes; falha em teste bloqueia o deploy.
- Migrations e seed executam na inicialização; o pipeline não altera o banco diretamente.
- O artefato publicado é imutável; rollback reimplanta a versão anterior (e restaura o backup se houver mudança de schema incompatível), conforme o [runbook operacional](runbook-operacao.md).

### 11.3 Backup e restauração

| ID | Decisão | Consequência |
|---|---|---|
| DT-33 | Snapshot na inicialização antes das migrations (pré-deploy) e backup diário com `VACUUM INTO`, download manual pelo Admin e retenção configurável (padrão 7 dias, preservando o mais recente) | Recuperação possível em caso de corrupção ou erro de migração |

- **Sem backup testado, o MVP não vai para produção.**
- `IBackupBancoService`/`BackupBancoService` executa `VACUUM INTO` em uma conexão SQLite própria com `busy_timeout = 5000`, até 3 tentativas com backoff em `SQLITE_BUSY`/`SQLITE_LOCKED` e semáforo próprio para evitar backups simultâneos.
- A retenção roda após cada backup: remove arquivos `*.db` mais antigos que `Backup:RetencaoDias` (padrão 7 dias), sempre preservando o mais recente e registrando avisos em falhas de exclusão.
- O snapshot `pre-deploy-*.db` é gerado por `BackupInicializacao` antes das migrations quando o banco já existe (primeira execução é ignorada); falha no snapshot é logada como aviso e a inicialização continua.
- O backup diário é executado por `ServicoBackupDiario` (`BackgroundService`) a cada `Backup:IntervaloHoras` (padrão 24h), habilitado por padrão fora de Development/Testing e desabilitado via `Backup:DiarioAtivo=false`.
- O botão **"Baixar backup"** em `/configuracoes` chama `POST /configuracoes/backup`, restrito ao Admin, com antiforgery; gera um backup `manual-*.db`, responde com `Cache-Control: no-store` e remove o arquivo temporário após o envio.
- Em produção os backups ficam em `/home/backups`, persistido pelo App Service; a cópia externa no MVP é feita pelo download manual do Admin (Blob Storage fica para evolução pós-MVP).
- Restauração: preservar o banco atual, parar a aplicação, substituir o conteúdo de `/home/data/fraldacontrol.db` pelo snapshot via Kudu VFS com o app parado (sem `rm`/`mv` com o arquivo aberto no Azure Files), remover `-wal`/`-shm`/`-journal` remanescentes, iniciar a aplicação na versão compatível e validar o health check e os smoke tests, conforme o [runbook operacional](runbook-operacao.md).

### 11.4 Logs e observabilidade

| ID | Decisão | Consequência |
|---|---|---|
| DT-34 | `ILogger` + log stream do App Service; correlation ID por requisição; Application Insights apenas em fase futura | Diagnóstico suficiente sem custo adicional no MVP |

- Não registrar senhas, tokens, connection strings ou dados pessoais desnecessários.
- Erros de migration, lock e falha de health check devem ser logados com contexto.
- O correlation ID é devolvido em `X-Correlation-ID` e exibido na página de erro como código de rastreio (DT-38).
- O App Service mantém application logging em filesystem no log stream e em `/home/LogFiles` (`*_docker.log`, `StartupLogs/*_success.log` e `StartupLogs/.sources/*_containerStream.log`), com retenção operacional de 30 dias; backups usam retenção padrão de 7 dias. A operação dos logs está no [runbook operacional](runbook-operacao.md).
- O aviso `Failed to determine the https port for redirect` do `HttpsRedirectionMiddleware` é esperado no Linux (TLS encerrado no proxy; redirecionamento HTTP→HTTPS feito pela plataforma com `httpsOnly=true`). O aviso `No XML encryptor configured` do Data Protection também é esperado no MVP (key ring persistido em `/home/keys` sem criptografia adicional).

### 11.5 Migração para Azure SQL

| ID | Decisão | Consequência |
|---|---|---|
| DT-35 | Migrar para Azure SQL se houver necessidade de mais de uma instância, erros recorrentes de lock, volume/latência acima do aceitável ou exigência de SLA | Queries devem permanecer independentes de provider |

- Evitar SQL cru e recursos exclusivos do SQLite nos casos de uso.
- `COLLATE NOCASE` é específico do SQLite; a migração exigirá collation case-insensitive equivalente no SQL Server.
- A troca de provider é uma decisão nova, registrada neste documento.

## 12. Roadmap de implementação

Sequência técnica de construção, derivada do roadmap de produto. O MVP corresponde às Fases 0 a 4; o Pós-MVP não faz parte da entrega inicial. Cada fase termina com build e testes verdes, migration aplicável e um resultado demonstrável. Nenhuma fase avança antes dos critérios de saída da anterior.

### 12.1 Visão geral

| Fase | Foco | Entregável demonstrável | Depende de |
|---|---|---|---|
| 0 | Fundação | Aplicação sobe, login funciona e health check responde | — |
| 1 | Cadastros | Marcas, tamanhos e produtos gerenciáveis | 0 |
| 2 | Estoque | Movimentações, saldo e dashboard | 1 |
| 3 | Configuração e acesso | Configuração por produto e gestão de usuários | 2 |
| 4 | Produção | Aplicação publicada na Azure com backup testado | 3 |
| Pós-MVP | Evolução | Consumo, previsão de duração e relatórios | 4 |

```mermaid
flowchart LR
    F0["Fase 0<br/>Fundação"] --> F1["Fase 1<br/>Cadastros"]
    F1 --> F2["Fase 2<br/>Estoque"]
    F2 --> F3["Fase 3<br/>Configuração e acesso"]
    F3 --> F4["Fase 4<br/>Produção"]
    F4 -.-> F5["Pós-MVP<br/>Consumo e relatórios"]
```

**Decisões exercitadas por fase:**

| Fase | Decisões principais |
|---|---|
| 0 | DT-01, DT-02, DT-03, DT-08, DT-17, DT-18, DT-19, DT-20, DT-21, DT-22, DT-24, DT-25, DT-36, DT-37, DT-38, DT-39 |
| 1 | DT-09, DT-10, DT-13, DT-14, DT-15, DT-23, DT-26, DT-27, DT-28, DT-29, DT-30 |
| 2 | DT-11, DT-12, DT-13, DT-15, DT-16, DT-26, DT-27, DT-28, DT-30 |
| 3 | DT-19, DT-20, DT-21, DT-22, DT-23, DT-25, DT-40, DT-41, DT-42 |
| 4 | DT-24, DT-25, DT-31, DT-32, DT-33, DT-34, DT-38 |

### 12.2 Fase 0 — Fundação técnica

**Objetivo:** ter o esqueleto da aplicação funcionando de ponta a ponta, com autenticação, banco e pipeline básico.

**Entregas:**

- Solution `FraldaControl.slnx` com os quatro projetos de `src/` e os dois de `tests/`, respeitando as referências da DT-02 (DT-39).
- Configuração de build: `nullable` habilitado, warnings como erro, analyzers, Central Package Management e `dotnet format` no CI (DT-36).
- `FraldaControlDbContext` vazio, provider SQLite, connection string de desenvolvimento e primeira migration.
- Identity com chaves `Guid`, papéis `Admin` e `Usuario`, login, logout, acesso negado, política de senha, lockout e cookies.
- Seed inicial do Admin para desenvolvimento (credenciais em user-secrets) e falha explícita sem credenciais.
- Layout base com Bootstrap, navegação, páginas de erro e cultura `pt-BR`.
- Middleware de exceções, correlation ID e endpoint `/health`.
- Pipeline de CI com restore, verificação de formatação, build e testes (mesmo que ainda vazios).

**Critérios de saída:**

- [x] `dotnet run` sobe a aplicação e a migration cria o schema no SQLite.
- [x] Login com o Admin de desenvolvimento funciona; logout e acesso negado também.
- [x] `/health` responde com sucesso.
- [x] Build e testes verdes no CI.
- [x] Nenhum segredo versionado.

Fase concluída em 15/12/2026, com validação manual em `http` e `Release`.

### 12.3 Fase 1 — Cadastros

**Objetivo:** permitir que o Admin mantenha o catálogo de marcas, tamanhos e produtos, com unicidade e desativação.

**Entregas:**

- Entidades `Marca`, `Tamanho` e `Produto` com invariantes de domínio e testes unitários.
- Configurações EF com índices únicos `COLLATE NOCASE`, `DeleteBehavior.Restrict` e `CHECK constraints`; migration correspondente.
- Repositórios específicos e casos de uso de CRUD, desativação e reativação, com `Result` para duplicidade e dependências.
- Controllers, ViewModels e Views de marcas, tamanhos e produtos; escrita restrita ao Admin e leitura liberada ao Usuário.
- Seed idempotente dos tamanhos RN, P, M, G e XG.
- Testes de integração de unicidade, ordenação de tamanhos e bloqueio de exclusão de marca/tamanho com produtos.

**Critérios de saída:**

- [x] Admin cria, edita, desativa e reativa marcas, tamanhos e produtos.
- [x] Nomes duplicados são rejeitados sem diferenciar maiúsculas.
- [x] Exclusão de marca/tamanho com produtos é bloqueada e oferece desativação.
- [x] Produto sem dependências pode ser excluído; a regra de bloqueio com movimentações será validada na Fase 2.
- [x] Seed de tamanhos é idempotente.
- [x] Usuário comum não acessa as telas de escrita.

Fase concluída em 16/12/2026, com build e testes de domínio e integração verdes em `Release`.

### 12.4 Fase 2 — Estoque e dashboard

**Objetivo:** registrar entradas e saídas, calcular saldo e exibir a situação do estoque.

**Entregas:**

- Entidade `MovimentacaoEstoque`, enums de tipo, embalagem e situação, conversão pacote → unidades, snapshot de `QuantidadeUnidades` (preservado na edição quando só data/valor/motivo mudam) e `AvaliadorEstoque`, com testes unitários.
- `ConfiguracaoGlobal` com padrões mínimo 20 e ideal 50, `Id` fixo e seed idempotente na inicialização.
- Serviços de consulta de saldo com projeção agrupada, sem coluna materializada, pacotes fechados/unidades avulsas, situação por produto (apenas ativos) e filtro por situação.
- Casos de uso de criação, edição e exclusão de movimentações com transação, serialização por `SemaphoreSlim`, retry em `SQLITE_BUSY`/`SQLITE_LOCKED`, `busy_timeout = 5000`, validação de saldo negativo e bloqueio de produto inativo na criação. Na edição, é permitido trocar o produto (destino ativo; produto atual inativo pode permanecer).
- Listagem de movimentações paginada (50 por página) com filtros por produto, tipo, período e usuário, formulário de criação/edição, ações rápidas de entrada/saída e histórico no detalhe do produto.
- Dashboard com cards (total geral de saldos positivos de todos os produtos, ativos, críticos e atenção apenas de ativos), lista "Precisa repor" (ativos, ordenados por saldo − mínimo), últimas 10 movimentações e ações rápidas, usando os padrões globais 20/50.
- Telas de produtos com saldo, pacotes/avulsos, mínimo/ideal, situação, filtro por situação, ações rápidas e exclusão condicionada a `!PossuiMovimentacoes`; o POST direto também retorna `ProdutoEmUso` e orienta a desativação.
- Fuso fixo `America/Sao_Paulo` na apresentação e nos formulários, com persistência em UTC e filtro de período por datas locais (início inclusivo, fim exclusivo).
- Testes de domínio e integração: conversão de pacote, saída acima do saldo com mensagem exata, edição/exclusão com revalidação, troca de produto, concorrência, seed, dashboard, filtros/paginação e fluxos Web de permissões, formulários e bloqueios.

**Critérios de saída:**

- [x] Entrada em pacote gera o saldo correto em unidades.
- [x] Saída maior que o saldo é rejeitada com mensagem clara.
- [x] Edição e exclusão de movimentação nunca deixam saldo negativo.
- [x] Produto com movimentações não pode ser excluído; a UI oferece desativação.
- [x] Dashboard exibe saldo, pacotes fechados/avulsos e status (OK, atenção, crítico).
- [x] Alertas usam os padrões globais enquanto a configuração por produto não existe.

Fase concluída em 16/12/2026, com build e testes de domínio, integração e Web verdes em `Release`.

> Decisões confirmadas na Fase 2: fuso fixo `America/Sao_Paulo` (UTC no banco); matriz de permissões mantida (Admin e Usuário criam movimentações; somente Admin edita/exclui); dashboard soma saldos positivos de todos os produtos, inclusive inativos, enquanto alertas e contadores consideram apenas ativos; padrões globais 20/50; configuração por produto entra na Fase 3 e consumo diário/"dias restantes" ficam no Pós-MVP.

### 12.5 Fase 3 — Configuração e acesso

**Objetivo:** permitir ajuste fino do estoque por produto e concluir a gestão de usuários e permissões.

**Entregas:**

- Entidade `ConfiguracaoEstoque` (1:1 opcional por produto) com validação de limites, mapeamento único, migration e guarda de exclusão de produto com configuração ou movimentação.
- Tela de configurações globais editáveis pelo Admin e tela de configuração por produto com fallback para os padrões globais, definição, edição e remoção.
- Gestão de usuários pelo Admin: listar, criar, desativar/reativar e redefinir senha, com papel definido na criação.
- Troca da própria senha em `/conta/alterar-senha` e tratamento de usuário inativo com invalidação de sessão via `SecurityStamp`.
- Ajustes de autorização, página de acesso negado, ocultação de exclusão de produto com configuração ou movimentação e mensagens de validação.
- Testes de domínio, integração e Web da matriz de permissões, do fallback de configuração, da guarda de exclusão, da gestão de usuários e da troca de senha.

**Critérios de saída:**

- [x] Produto sem configuração usa mínimo e ideal globais.
- [x] Configuração por produto sobrescreve os padrões e respeita `mínimo <= ideal`.
- [x] Admin cria, desativa e redefine senha de usuários; usuário inativo não autentica.
- [x] Produto com configuração ou movimentação não pode ser excluído; a UI oferece desativação.
- [x] Matriz Admin × Usuário validada por testes.
- [x] Nenhuma rota sensível acessível sem autorização.

Fase concluída em 17/12/2026, com build e testes de domínio, integração e Web verdes em `Release`.

> Decisões confirmadas na Fase 3: configuração por produto opcional com fallback global (DT-40); gestão de usuários pelo Admin com papel fixo na criação, proteção contra autodesativação e último Admin ativo, redefinição de senha e troca da própria senha (DT-41); Usuário comum não edita nem exclui movimentações, inclusive as próprias (DT-42); remover a configuração de produto volta aos padrões globais e produtos com configuração ou movimentação não podem ser excluídos.

### 12.6 Fase 4 — Produção

**Objetivo:** publicar a aplicação na Azure com operação segura, persistência e recuperação.

**Entregas:**

- App Service Linux com .NET 10 em Canada East, plano F1 (gratuito) no MVP, HTTPS Only, TLS 1.2+, FTPS desabilitado, 1 instância, sem deployment slots e sem Always On no F1; `/health` validado nos smoke tests.
- Configurações de produção: connection string em `/home/data`, key ring em `/home/keys`, backups em `/home/backups`, seed do Admin e segredo em Key Vault via managed identity.
- Ajustes de produção: `UseForwardedHeaders` com `ForwardLimit = 1` atrás do proxy, HSTS, `UseHttpsRedirection`, cookies `Secure`, migrations com retry e criação de diretórios.
- Pipeline GitHub Actions com restore, verificação de formatação, build Release, testes, publish em artefato e deploy por publish profile (`AZURE_WEBAPP_NAME` e `AZURE_WEBAPP_PUBLISH_PROFILE`).
- Snapshot pré-deploy, backup diário com `VACUUM INTO`, retenção de 7 dias, download manual pelo Admin e procedimento de restauração documentado.
- Smoke tests em produção: login, cadastros, movimentação, dashboard, reinício, persistência dos dados e restauração.
- Revisão de segurança: segredos em Key Vault/GitHub secrets, headers, cookies, logs sem dados sensíveis e ausência de stack trace em produção.
- Runbook operacional em [runbook-operacao.md](runbook-operacao.md) com provisionamento, deploy, rollback, backup, restauração, smoke tests e diagnóstico.

**Critérios de saída:**

- [x] Aplicação acessível por HTTPS na URL da Azure.
- [x] Dados persistem após reinício e novo deploy.
- [x] Backup e restauração testados com sucesso em produção.
- [x] Health check e logs operacionais funcionando.
- [x] Critérios de aceite do MVP (planejamento de produto, seção 10) atendidos.

Implementação e documentação concluídas em 18/12/2026; validação em produção concluída em 19/12/2026 (App Service `fraldacontrol-prod`, Canada East, plano F1 Linux), com build e testes de domínio, integração e Web verdes em `Release`, deploy via GitHub Actions, smoke tests, persistência após reinício, backup manual e diário, teste de restauração e revisão de logs/segurança registrados na seção 9 do [runbook operacional](runbook-operacao.md).

### 12.7 Pós-MVP

Ordem sugerida, cada item exigindo nova decisão técnica registrada neste documento:

1. **Consumo diário e previsão:** entidade `ConsumoDiario`, média de consumo e dias restantes até o mínimo.
2. **Relatórios e gráficos:** histórico por período, gastos e exportação CSV.
3. **Notificações:** e-mail ou push ao cruzar o estoque mínimo.
4. **Multi-família:** isolamento por família, convites e configuração por unidade.
5. **Melhorias operacionais:** leitura de código de barras, ajuste de inventário e custo médio.

### 12.8 Regras de sequenciamento

- Cada fase termina com CI verde, migration idempotente e demonstração funcional.
- Funcionalidades de fases posteriores não entram antecipadamente, salvo dependência técnica explícita.
- Migrations são somente para frente; todo deploy com mudança de schema deve preservar o snapshot `pre-deploy` gerado na inicialização e, em mudanças relevantes, uma cópia externa validada do banco.
- Cada fatia deve caber em um PR pequeno, com testes e atualização de documentação.
- Mudanças de decisão durante a implementação atualizam este documento antes do código.

## 13. Riscos técnicos e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| SQLite em `/home` da Azure (filesystem de rede) | Corrupção ou lentidão em escrita concorrente | Instância única, journal padrão, `busy_timeout`, backup frequente e plano de migração |
| Escala horizontal acidental | Escritas concorrentes em arquivos diferentes ou locks | Bloquear scale-out e documentar no runbook |
| Concorrência na edição de movimentações | Saldo negativo por corrida | Transação + `SemaphoreSlim` + retry em `SQLITE_BUSY` |
| Perda de chaves de Data Protection | Logout de todos os usuários a cada deploy | Key ring persistido em `/home/keys` |
| Alteração de `UnidadesPorPacote` | Histórico parecer inconsistente | Snapshot de `QuantidadeUnidades` e aviso na UI |
| Fuso horário | Datas erradas no dashboard | UTC no banco e conversão para `America/Sao_Paulo` na apresentação |
| Fragmentação de índice por `Guid` | Queda de performance com volume alto | `Guid.CreateVersion7()` (ordenado no tempo) |
| Falha de migration em produção | Aplicação indisponível | Backup antes do deploy, migration com retry e rollback por artefato + backup |
| Exclusão acidental de histórico | Perda de dados | `Restrict`, desativação, confirmação e backup |
| Limite do plano F1 (sem Always On) | Backup diário atrasa ou não roda enquanto a aplicação dorme | Manter backup manual periódico e `pre-deploy` antes de mudanças de schema; migrar para B1 se a rotina diária contínua for necessária |
| Restauração no Azure Files (SMB) | `rm`/`mv` com o banco aberto falha e pode derrubar o container | Parar a aplicação ou sobrescrever via Kudu VFS com validação de hash e retestar, conforme a seção 7 do runbook |
| Escopo crescer para relatórios/consumo | Atraso no MVP | Backlog separado e critérios de aceite fechados |

## 14. Índice de decisões

| ID | Decisão | Status | Seção |
|---|---|---|---|
| DT-01 | Stack .NET 10 + MVC + EF Core + SQLite + Identity + xUnit + Azure | Aceita | 3 |
| DT-02 | Clean Architecture em quatro projetos + dois de teste | Aceita | 4 |
| DT-03 | MVC com Razor; sem SPA e sem API pública | Aceita | 4 |
| DT-04 | Casos de uso explícitos; sem MediatR/CQRS | Aceita | 4 |
| DT-05 | Repositórios específicos; sem repositório genérico | Aceita | 4 |
| DT-06 | Mapeamento manual; sem AutoMapper | Aceita | 4 |
| DT-07 | `Result` para falhas esperadas + `DomainException` para invariantes | Aceita | 4 |
| DT-08 | `TimeProvider` + `ICurrentUserService` | Aceita | 4 |
| DT-09 | PKs/FKs `Guid` v7 geradas pela aplicação | Aceita | 5.1 |
| DT-10 | Configuração EF por entidade, `Restrict`, índices `NOCASE` e `CHECK` | Aceita | 5.2 |
| DT-11 | Saldo derivado por consulta agrupada | Aceita | 5.3 |
| DT-12 | Concorrência com transação + semáforo + `busy_timeout`; instância única; sem WAL na Azure | Aceita | 5.4 |
| DT-13 | Enums texto, UTC, centavos e quantidades `int` | Aceita | 5.2 |
| DT-14 | Auditoria via `SaveChanges`/interceptor | Aceita | 5.5 |
| DT-15 | Desativação lógica (`Ativo`) para cadastros com histórico | Aceita | 5.5 |
| DT-16 | `ConfiguracaoGlobal` singleton com `Guid` fixo | Aceita | 5.1 |
| DT-17 | Migrations versionadas, aplicadas na inicialização com retry | Aceita | 5.6 |
| DT-18 | Identity com `Guid` e papéis Admin/Usuario | Aceita | 6.1 |
| DT-19 | Cadastro fechado, Admin por seed, sem e-mail | Aceita | 6.1 |
| DT-20 | Política de senha e lockout | Aceita | 6.2 |
| DT-21 | Cookies e sessão | Aceita | 6.2 |
| DT-22 | Autorização global e usuário inativo | Aceita | 6.3 |
| DT-23 | Antiforgery + ViewModels contra overposting | Aceita | 6.4 |
| DT-24 | HTTPS, HSTS, forwarded headers e cookies seguros | Aceita | 6.4 |
| DT-25 | Segredos fora do repositório e key ring persistido | Aceita | 6.4 |
| DT-26 | Validação em três camadas | Aceita | 7 |
| DT-27 | Tratamento de erros e logs com correlation ID | Aceita | 7 |
| DT-28 | UI pt-BR, cultura/fuso e formatação | Aceita | 8 |
| DT-29 | Rotas `{id:guid}` e escrita via POST + antiforgery | Aceita | 8 |
| DT-30 | Testes de domínio + integração; sem E2E no MVP | Aceita | 9 |
| DT-31 | Azure App Service Linux (plano F1, Canada East), 1 instância, sem Always On no F1, HTTPS, TLS 1.2+ e `/health` validado | Aceita | 11.1 |
| DT-32 | Pipeline GitHub Actions com deploy por publish profile | Aceita | 11.2 |
| DT-33 | Backup diário/pré-deploy com `VACUUM INTO`, download pelo Admin e retenção padrão de 7 dias | Aceita | 11.3 |
| DT-34 | Logs via `ILogger`; Application Insights depois | Aceita | 11.4 |
| DT-35 | Gatilhos e diretrizes para migrar para Azure SQL | Aceita | 11.5 |
| DT-36 | Ferramentas de qualidade no build (CPM, analyzers, `dotnet format`) | Aceita | 9 |
| DT-37 | Identity em `Infrastructure` atrás de `IAutenticacaoService` | Aceita | 4.5 |
| DT-38 | Páginas de erro MVC, correlation ID e `/health` | Aceita | 7 |
| DT-39 | Solução no formato `.slnx` | Aceita | 4.3 |
| DT-40 | Configuração de estoque por produto com fallback global | Aceita | 5.3 |
| DT-41 | Gestão de usuários e senha pelo Admin; papel fixo na criação | Aceita | 6.1 |
| DT-42 | Usuário não edita/exclui movimentações, inclusive as próprias | Aceita | 6.3 |

## 15. Pendências técnicas

Itens ainda não fechados:

1. **Cópia externa automática de backups:** armazenamento em Blob Storage fica para evolução pós-MVP; no MVP a cópia externa é feita pelo download manual do Admin.
2. **Gatilho de migração para Azure SQL:** acompanhar os critérios da DT-35 (mais de uma instância, locks recorrentes, volume/latência acima do aceitável ou exigência de SLA).
3. **Hardening pós-MVP:** avaliar `AntiforgeryOptions.Cookie.SecurePolicy = Always` e criptografia das chaves de Data Protection com Key Vault (exigiria dependência adicional).

Itens resolvidos na Fase 4: provisionamento na Azure em Canada East (Resource Group `rg-fraldacontrol-prod`, plano F1 Linux `asp-fraldacontrol-prod`, App Service `fraldacontrol-prod`, Key Vault `kv-fraldacontrol-prod` com RBAC e managed identity), configuração do GitHub Actions, deploy, smoke tests, persistência após reinício, backup manual e diário, restauração, revisão de logs e segurança — todos registrados na seção 9 do [runbook operacional](runbook-operacao.md) em 18 e 19/12/2026. Também foram resolvidos na Fase 4: botão "Baixar backup" via `VACUUM INTO` para o Admin (DT-33); adoção de `*.azurewebsites.net` no MVP com Access Restrictions por IP opcionais; retenção de 7 dias para backups (configurável) e 30 dias para logs. A permissão do Usuário para editar/excluir as próprias movimentações foi resolvida na Fase 3 (DT-42).

**Limitação aceita do F1:** o plano gratuito não oferece Always On nem health check gerenciado da plataforma; a instância pode dormir após ~20 min sem tráfego e o backup diário só roda enquanto a aplicação está ativa (o timer reinicia a cada subida). O backup manual pelo Admin e o snapshot `pre-deploy` continuam sendo as cópias garantidas; migrar para B1 com Always On fica como decisão futura somente se a rotina diária contínua for necessária.

## 16. Referências

- [Planejamento de produto](planejamento-produto.md): visão, escopo, modelo de domínio, regras de negócio, UX e critérios de aceite.
- [Runbook operacional](runbook-operacao.md): provisionamento, configuração do GitHub, deploy, rollback, backup, restauração, smoke tests e logs.
- [Registro da entrevista](planejamento-produto.md#11-registro-da-entrevista): histórico das decisões de produto e técnicas.
