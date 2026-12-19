# FraldaControl — Planejamento de Produto

**Status:** rascunho aprovado na entrevista inicial  
**Versão:** 1.5  
**Data:** 19/12/2026  
**Responsável:** Felipe  
**Documento técnico:** [decisoes-tecnicas.md](decisoes-tecnicas.md) — fonte única das decisões de stack, arquitetura, persistência, segurança, testes e deploy  
**Runbook operacional:** [runbook-operacao.md](runbook-operacao.md)

---

## 1. Resumo executivo

O FraldaControl é uma aplicação web para uma única família controlar o estoque de fraldas de bebê. O usuário cadastra marcas, tamanhos e produtos, registra entradas (compras) e saídas (consumo, perdas, doações) e acompanha o saldo atual em unidades, incluindo a visão de pacotes fechados e unidades avulsas. Produtos abaixo do estoque mínimo ou ideal são destacados no dashboard para evitar ruptura.

O produto será entregue como aplicação web responsiva, acessível de qualquer navegador e dispositivo, com login obrigatório, papéis de **Admin** e **Usuário** e dados compartilhados por toda a família. O MVP cobre o núcleo de estoque; consumo diário, previsão de duração e relatórios ficam para a próxima fase.

## 2. Problema e proposta de valor

### Problema

O controle de fraldas costuma ser feito "de cabeça" ou em anotações soltas. Isso gera compras duplicadas, falta de fraldas no tamanho certo e dificuldade de saber quanto ainda existe antes de uma nova compra.

### Proposta de valor

- Saber, em segundos, quantas fraldas existem por produto (marca + tamanho).
- Ver o estoque como o dia a dia enxerga: **pacotes fechados + unidades avulsas**.
- Ser avisado visualmente antes de o estoque acabar.
- Manter histórico de entradas e saídas com correção segura de erros.
- Acessar de qualquer dispositivo, com login e dados compartilhados pela família.

### Métricas de sucesso do MVP

- Todo produto ativo tem saldo visível e atualizado.
- Nenhuma saída deixa o saldo negativo.
- Produtos em nível crítico aparecem no dashboard no primeiro carregamento.
- Registro de uma movimentação leva menos de 30 segundos no celular.
- Deploy na Azure mantém os dados após reinício da aplicação.

## 3. Público e cenários de uso

**Público:** uma única família (pais/cuidadores), sem isolamento multi-tenant. Todos os usuários autenticados enxergam o mesmo estoque.

**Cenários principais:**

1. **Compra:** o usuário compra 3 pacotes de fralda M da marca X e registra uma entrada de 3 pacotes.
2. **Uso diário:** o usuário registra a saída de 5 fraldas avulsas do produto M da marca X.
3. **Abertura de pacote:** o saldo exibe "2 pacotes fechados + 12 unidades avulsas", refletindo o pacote em uso.
4. **Reposição:** o dashboard mostra o produto em vermelho porque o saldo chegou ao mínimo; o usuário compra e registra a entrada.
5. **Correção:** o usuário percebe que lançou 20 saídas em vez de 2 e o Admin corrige a movimentação, com validação de saldo.
6. **Troca de tamanho:** o bebê cresce; o usuário desativa produtos do tamanho P e passa a usar o M, mantendo o histórico.

## 4. Escopo

### 4.1 Dentro do MVP

- Login, logout, troca de senha e gestão de usuários pelo Admin.
- Papéis **Admin** e **Usuário**.
- CRUD de marcas, tamanhos e produtos, com desativação.
- Movimentações de entrada e saída, com embalagem em pacote ou unidade e conversão automática.
- Cálculo de saldo derivado das movimentações.
- Bloqueio de qualquer operação que deixe o saldo negativo.
- Edição e exclusão de movimentações (Admin), com revalidação de saldo.
- Dashboard com saldo, pacotes/unidades e destaque de estoque crítico/atenção.
- Configuração de estoque mínimo/ideal por produto e padrões globais.
- Seed de tamanhos padrão (RN, P, M, G, XG).
- Backup do banco com snapshot pré-deploy, rotina diária e download manual pelo Admin.
- Testes de domínio, de integração e Web.
- Deploy na Azure App Service com HTTPS, health check em `/health` e SQLite persistido.

### 4.2 Fora do MVP

- `ConsumoDiario`, média de consumo e previsão de "dias restantes".
- Relatórios, gráficos, exportação e análise de gastos.
- Notificações por e-mail, push ou WhatsApp.
- Múltiplas famílias (multi-tenant), convites e cadastro público.
- Aplicativo mobile nativo, API pública e integrações.
- Leitura de código de barras/QR Code.
- Contagem de inventário com tipo de movimentação "Ajuste".
- Custo médio ponderado e valorização do estoque (o campo `valor` é apenas informativo).
- Auditoria detalhada (histórico campo a campo).
- Localização para outros idiomas (apenas pt-BR).

## 5. Modelo de domínio

### 5.1 Convenções

- Entidades e propriedades em português, **sem acentos** em identificadores de código.
- Tabelas no plural em português (`Marcas`, `Tamanhos`, `Produtos`, `MovimentacoesEstoque`, `ConfiguracoesEstoque`).
- Identificadores `Guid`, datas em UTC, valores em centavos e enums persistidos como texto seguem as decisões técnicas (seções 5.1 e 5.2 de [decisoes-tecnicas.md](decisoes-tecnicas.md)); aqui os tipos aparecem apenas para descrever o domínio.
- Campos de auditoria: `CriadoEm`, `AtualizadoEm` e, quando aplicável, usuário responsável.
- Campos marcados como **(extensão)** não estavam no modelo inicial e foram adicionados para atender às decisões da entrevista.

### 5.2 Entidades

#### Marca

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK |
| Nome | string(80) | Obrigatório, único sem diferenciar maiúsculas, `trim` |
| Ativo | bool | Default `true` (extensão) |
| CriadoEm / AtualizadoEm | datetime | UTC (extensão) |

#### Tamanho

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK |
| Descricao | string(20) | Obrigatório, único sem diferenciar maiúsculas (ex.: RN, P, M, G, XG) |
| Ordem | int | Obrigatório, único, `> 0`; define a ordenação na UI |
| Ativo | bool | Default `true` (extensão) |
| CriadoEm / AtualizadoEm | datetime | UTC (extensão) |

#### Produto

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK |
| MarcaId | Guid | FK → Marca, `Restrict` |
| TamanhoId | Guid | FK → Tamanho, `Restrict` |
| Descricao | string(120) | Obrigatório (ex.: "Pampers Premium Care") |
| UnidadesPorPacote | int | Obrigatório, `1..200` (extensão) |
| Ativo | bool | Default `true` (extensão) |
| CriadoEm / AtualizadoEm | datetime | UTC (extensão) |

- Único por `(MarcaId, TamanhoId, Descricao)`, sem diferenciar maiúsculas.
- Só pode ser criado com marca e tamanho **ativos**.
- Não há exclusão física quando existe movimentação ou configuração: apenas desativação.

#### MovimentacaoEstoque

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK |
| ProdutoId | Guid | FK → Produto, `Restrict` |
| Tipo | enum | `Entrada` ou `Saida` |
| Embalagem | enum | `Unidade` ou `Pacote` (extensão) |
| Quantidade | int | Obrigatório, `> 0`; quantidade como informada pelo usuário |
| QuantidadeUnidades | int | Obrigatório, `> 0`; snapshot convertido no momento do registro (extensão) |
| DataHora | datetime | Obrigatório, UTC, não pode ser futura |
| ValorCentavos | long? | Opcional, `>= 0`; valor **total** da movimentação (extensão do campo `valor`) |
| Motivo | string(200)? | Opcional (ex.: compra, consumo, perda, doação) (extensão) |
| RegistradoPorUsuarioId | Guid | FK → usuário, `Restrict` (extensão) |
| CriadoEm / AtualizadoEm | datetime | UTC (extensão) |

- `QuantidadeUnidades = Quantidade × UnidadesPorPacote` quando `Embalagem = Pacote`; caso contrário, `= Quantidade`.
- Alterar `UnidadesPorPacote` depois **não** recalcula o histórico; o snapshot permanece.
- Índices: `(ProdutoId, DataHora)`, `(Tipo)`, `(DataHora)`.

#### ConfiguracaoEstoque

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK |
| ProdutoId | Guid | FK → Produto, `Restrict`, **único** (1:1 opcional) |
| EstoqueMinimo | int | Obrigatório, `>= 0` |
| EstoqueIdeal | int | Obrigatório, `>= EstoqueMinimo` |
| CriadoEm / AtualizadoEm | datetime | UTC (extensão) |

- Se o produto não tiver configuração, valem os padrões globais.
- Remover a configuração é uma ação explícita do Admin e faz o produto voltar aos padrões globais.

#### ConfiguracaoGlobal (extensão)

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK fixo conhecido (linha única) |
| EstoqueMinimoPadrao | int | Default `20`, `>= 0` |
| EstoqueIdealPadrao | int | Default `50`, `>= EstoqueMinimoPadrao` |
| AtualizadoEm | datetime | UTC |

- Editável pelo Admin na tela de configurações.
- A linha única usa um `Guid` fixo conhecido (constante da aplicação), já que `Guid` não permite o artifício de `Id = 1`.

#### ApplicationUser (Identity)

| Campo | Tipo | Regras |
|---|---|---|
| Id | Guid | PK do Identity, gerada com `Guid.CreateVersion7()` |
| NomeCompleto | string(120) | Obrigatório |
| Ativo | bool | Default `true`; usuário inativo não faz login |
| CriadoEm | datetime | UTC |
| UserName / Email | string | E-mail do usuário, único |
| PasswordHash, etc. | — | Fornecidos pelo Identity |

- Papéis: `Admin` e `Usuario`.
- O papel é definido na criação e não pode ser trocado depois; o Admin pode desativar/reativar contas e redefinir senhas.
- O Admin não pode desativar a própria conta nem o último Admin ativo; desativar ou reativar invalida sessões ativas via `SecurityStamp`.
- O próprio usuário pode alterar a senha informando a senha atual, a nova senha e a confirmação.

#### ConsumoDiario (fora do MVP — especificação futura)

Entidade prevista, **não criada no MVP**: `Id`, `ProdutoId`, `Quantidade`, `Data`, com único por `(ProdutoId, Data)` e `Quantidade >= 0`. Será usada para média de consumo e previsão de dias restantes.

### 5.3 Diagrama de entidades

```mermaid
erDiagram
    MARCA ||--o{ PRODUTO : classifica
    TAMANHO ||--o{ PRODUTO : classifica
    PRODUTO ||--o{ MOVIMENTACAO_ESTOQUE : movimenta
    PRODUTO ||--o| CONFIGURACAO_ESTOQUE : configura

    MARCA {
        guid Id PK
        string Nome
        bool Ativo
    }
    TAMANHO {
        guid Id PK
        string Descricao
        int Ordem
        bool Ativo
    }
    PRODUTO {
        guid Id PK
        guid MarcaId FK
        guid TamanhoId FK
        string Descricao
        int UnidadesPorPacote
        bool Ativo
    }
    MOVIMENTACAO_ESTOQUE {
        guid Id PK
        guid ProdutoId FK
        string Tipo
        string Embalagem
        int Quantidade
        int QuantidadeUnidades
        datetime DataHora
        long ValorCentavos
        string Motivo
        guid RegistradoPorUsuarioId FK
    }
    CONFIGURACAO_ESTOQUE {
        guid Id PK
        guid ProdutoId FK
        int EstoqueMinimo
        int EstoqueIdeal
    }
    CONFIGURACAO_GLOBAL {
        guid Id PK
        int EstoqueMinimoPadrao
        int EstoqueIdealPadrao
    }
```

### 5.4 Regras de negócio

| ID | Regra |
|---|---|
| RN-01 | Saldo em unidades = Σ `QuantidadeUnidades` das entradas − Σ `QuantidadeUnidades` das saídas. |
| RN-02 | Nenhuma operação (criar, editar ou excluir movimentação) pode deixar o saldo negativo. A validação ocorre dentro de uma transação. |
| RN-03 | Saída com quantidade maior que o saldo é rejeitada com mensagem clara: "Estoque insuficiente: disponível X, solicitado Y." |
| RN-04 | Movimentação em pacote converte pela `UnidadesPorPacote` vigente no momento do registro; `QuantidadeUnidades` é um snapshot imutável. |
| RN-05 | Alterar `UnidadesPorPacote` afeta apenas novas movimentações e a exibição de pacotes fechados/avulsos; não recalcula o histórico. |
| RN-06 | `DataHora` não pode ser futura. |
| RN-07 | `Quantidade > 0`, `ValorCentavos >= 0`, `Motivo` com até 200 caracteres. |
| RN-08 | Produto inativo não recebe **novas** movimentações. O Admin ainda pode editar/excluir movimentações existentes para correção. |
| RN-09 | Marca, tamanho ou produto com dependências (produtos, movimentações ou configuração) não podem ser excluídos fisicamente; a UI oferece desativar. Sem dependências, a exclusão é permitida. |
| RN-10 | Nomes/descrições são únicos sem diferenciar maiúsculas; `Tamanho.Ordem` é única. |
| RN-11 | Configuração por produto é opcional; na ausência, aplicam-se os padrões globais. `EstoqueMinimo >= 0` e `EstoqueIdeal >= EstoqueMinimo`. |
| RN-12 | Status do produto: **Crítico** se `saldo <= EstoqueMinimo`; **Atenção** se `saldo < EstoqueIdeal`; **OK** caso contrário. Produtos inativos não entram nos alertas. |
| RN-13 | Todo acesso exige autenticação; autorização segue a matriz de papéis. |
| RN-14 | Toda criação/alteração registra usuário responsável e timestamps em UTC. |
| RN-15 | Movimentação não pode referenciar produto inexistente ou inativo (na criação). |
| RN-16 | Excluir uma **entrada** só é permitido se o saldo resultante continuar `>= 0`; excluir uma **saída** sempre aumenta o saldo e é permitida. |
| RN-17 | Desativar marca/tamanho impede criar novos produtos com eles, mas não afeta produtos já existentes. |
| RN-18 | O Usuário registra movimentações, mas não edita nem exclui movimentações, inclusive as próprias; correções são feitas pelo Admin. |
| RN-19 | O papel do usuário é definido na criação e não é editável; o Admin não desativa a própria conta nem o último Admin ativo. |

### 5.5 Cálculo de saldo

O saldo é sempre **derivado**, sem coluna materializada:

```text
saldo(produto) = SUM(entrada.QuantidadeUnidades) - SUM(saida.QuantidadeUnidades)
```

Consulta única agrupada por produto para o dashboard e a listagem:

```text
GROUP BY ProdutoId
SUM(CASE WHEN Tipo = 'Entrada' THEN QuantidadeUnidades ELSE -QuantidadeUnidades END)
```

**Exibição em pacotes:**

```text
pacotesFechados  = saldo / UnidadesPorPacote   (divisão inteira)
unidadesAvulsas  = saldo % UnidadesPorPacote
```

Exemplo: saldo 72, pacote com 30 unidades → "2 pacotes fechados + 12 unidades avulsas". Se `UnidadesPorPacote = 1`, exibe apenas unidades.

**Concorrência:** a validação de saldo e a gravação ocorrem na mesma transação, com serialização das escritas de movimentação. Os detalhes e as limitações do SQLite estão na decisão **DT-12** de [decisoes-tecnicas.md](decisoes-tecnicas.md).

## 6. Arquitetura e decisões técnicas

As decisões de stack, arquitetura, persistência, segurança, validação, testes, configuração e deploy estão centralizadas em **[decisoes-tecnicas.md](decisoes-tecnicas.md)**.

Resumo:

- **Stack:** .NET 10 LTS, ASP.NET Core MVC com Razor, EF Core 10 e SQLite.
- **Arquitetura:** Clean Architecture em quatro projetos (`Domain`, `Application`, `Infrastructure`, `Web`), com testes de domínio e de integração.
- **Dados:** chaves `Guid` v7 geradas pela aplicação; saldo derivado das movimentações; escritas serializadas e validadas em transação.
- **Segurança:** ASP.NET Core Identity com papéis Admin e Usuário; cadastro público fechado; HTTPS e cookies seguros.
- **Operação:** Azure App Service (Linux), instância única, SQLite em `/home/data`, backup obrigatório.

O modelo de domínio, as regras de negócio e o cálculo de saldo permanecem neste documento (seção 5). A matriz de permissões e os detalhes de implementação estão no documento técnico.

## 7. Experiência do usuário

### 7.1 Navegação

- **Dashboard** (início)
- **Produtos**
- **Movimentações**
- **Marcas** (Admin)
- **Tamanhos** (Admin)
- **Configurações** (Admin)
- **Usuários** (Admin)
- Menu do usuário: alterar senha, sair.

### 7.2 Dashboard

**Cards:**

1. Total de unidades em estoque (soma dos saldos positivos).
2. Produtos ativos.
3. Produtos em nível crítico.
4. Produtos em atenção.

**Listas:**

- **Precisa repor:** produtos críticos e em atenção, ordenados pelo saldo em relação ao mínimo, com badge de status e link direto para "Nova entrada".
- **Últimas movimentações:** 10 registros mais recentes com produto, tipo, quantidade, data e usuário.

**Ações rápidas:** "Nova entrada" e "Nova saída", com produto pré-selecionável.

### 7.3 Produtos

- Lista com filtros por marca, tamanho, status (ativo/inativo) e situação de estoque.
- Colunas: produto, marca, tamanho, saldo em unidades, pacotes fechados/avulsos, mínimo/ideal, status e ações.
- Cadastro/edição com validação e aviso de que alterar `UnidadesPorPacote` não muda o histórico.
- Desativar/reativar com confirmação e explicação do impacto.
- Produto com movimentação ou configuração de estoque não exibe a ação Excluir; a UI orienta a desativação.

### 7.4 Movimentações

- Lista paginada (50 por página) com filtros por produto, tipo, período e usuário.
- Exibição da quantidade informada e do equivalente em unidades: "2 pacotes (60 un.)".
- Nova movimentação: produto, tipo, embalagem, quantidade, data/hora, valor opcional e motivo.
- Edição/exclusão restritas ao Admin, com revalidação de saldo e confirmação explícita.

### 7.5 Configurações

- Padrões globais de estoque mínimo e ideal, editáveis pelo Admin.
- Lista de todos os produtos com os limites efetivos e a origem (padrão global ou configuração própria), com ações para configurar, editar ou remover.
- Configuração por produto opcional: mínimo `>= 0` e ideal `>= mínimo`; remover volta a usar os padrões globais.
- Explicação clara da diferença entre mínimo (crítico) e ideal (atenção).
- Backup do banco de dados: o Admin gera e baixa uma cópia SQLite consistente para guardar fora do servidor.

### 7.6 Usuários e acesso

- O Admin lista usuários com nome, e-mail, papel, status e data de criação.
- O Admin cria usuários com nome, e-mail, senha inicial e papel (`Admin` ou `Usuario`), redefine senhas e desativa/reativa contas; o papel não pode ser alterado depois da criação.
- O Admin não pode desativar a própria conta nem o último Admin ativo; usuário inativo não autentica e tem a sessão invalidada.
- O usuário autenticado altera a própria senha informando senha atual, nova senha e confirmação.
- A página de acesso negado explica a restrição e oferece retorno ao início.

### 7.7 Responsividade e formato

- Layout Bootstrap mobile-first; tabelas com rolagem horizontal em telas pequenas e formulários em coluna única.
- Idioma pt-BR, moeda `R$`, datas `dd/MM/yyyy HH:mm`, fuso `America/Sao_Paulo`.
- Mensagens de erro claras e orientadas à ação.

## 8. Rotas e ações (MVC)

| Método | Rota | Ação | Papel |
|---|---|---|---|
| GET | `/` | Dashboard | Ambos |
| GET | `/produtos` | Lista de produtos | Ambos |
| GET | `/produtos/{id}` | Detalhe + histórico do produto | Ambos |
| GET/POST | `/produtos/novo` | Criar produto | Admin |
| GET/POST | `/produtos/{id}/editar` | Editar produto | Admin |
| POST | `/produtos/{id}/desativar` | Desativar produto | Admin |
| POST | `/produtos/{id}/reativar` | Reativar produto | Admin |
| POST | `/produtos/{id}/excluir` | Excluir produto sem dependências | Admin |
| GET/POST | `/marcas`, `/marcas/novo`, `/marcas/{id}/editar` | CRUD de marcas | Admin |
| POST | `/marcas/{id}/desativar`, `/marcas/{id}/reativar`, `/marcas/{id}/excluir` | Desativar/reativar/excluir marca sem dependências | Admin |
| GET/POST | `/tamanhos`, `/tamanhos/novo`, `/tamanhos/{id}/editar` | CRUD de tamanhos | Admin |
| POST | `/tamanhos/{id}/desativar`, `/tamanhos/{id}/reativar`, `/tamanhos/{id}/excluir` | Desativar/reativar/excluir tamanho sem dependências | Admin |
| GET | `/movimentacoes` | Lista com filtros | Ambos |
| GET/POST | `/movimentacoes/nova` | Criar movimentação | Ambos |
| GET/POST | `/movimentacoes/{id}/editar` | Editar movimentação | Admin |
| POST | `/movimentacoes/{id}/excluir` | Excluir movimentação | Admin |
| GET/POST | `/configuracoes` | Padrões globais de estoque | Admin |
| GET/POST | `/configuracoes/produtos/{id}` | Configuração de estoque do produto | Admin |
| POST | `/configuracoes/produtos/{id}/remover` | Remover configuração do produto | Admin |
| POST | `/configuracoes/backup` | Baixar backup do banco (arquivo SQLite) | Admin |
| GET | `/usuarios` | Listar usuários | Admin |
| GET/POST | `/usuarios/novo` | Criar usuário | Admin |
| GET/POST | `/usuarios/{id}/redefinir-senha` | Redefinir senha | Admin |
| POST | `/usuarios/{id}/desativar` | Desativar usuário | Admin |
| POST | `/usuarios/{id}/reativar` | Reativar usuário | Admin |
| GET/POST | `/conta/login` | Login | Público |
| POST | `/conta/logout` | Logout | Autenticado |
| GET/POST | `/conta/alterar-senha` | Troca da própria senha | Autenticado |
| GET | `/conta/acesso-negado` | Acesso negado | Autenticado |
| GET | `/health` | Health check | Público |

- Identificadores nas rotas usam a restrição `{id:guid}` (ex.: `/produtos/{id:guid}`), alinhada ao tipo `Guid` das chaves.
- Todas as ações de escrita usam POST + antiforgery token.
- Nomes de rotas em pt-BR para consistência com a UI.

## 9. Roadmap por fases

| Fase | Entrega |
|---|---|
| 0 — Fundação | Solução, projetos, EF Core, Identity, layout base, pipeline de CI |
| 1 — Cadastros | Marcas, tamanhos, produtos, seed, desativação, testes de domínio |
| 2 — Estoque | Movimentações, conversão de pacote, saldo derivado, dashboard, testes de integração |
| 3 — Configuração e acesso | Configurações de estoque, gestão de usuários, papéis, troca de senha |
| 4 — Produção | Deploy Azure, HTTPS, health check, backup/restauração, hardening, pipeline de deploy, critérios de aceite |
| Pós-MVP | Consumo diário, previsão de dias restantes, relatórios/gráficos, exportação, notificações, multi-família |

O detalhamento técnico de cada fase, com entregas, decisões envolvidas e critérios de saída, está na seção 12 de [decisoes-tecnicas.md](decisoes-tecnicas.md).

**Estado em 19/12/2026:** Fases 0 a 4 concluídas. A Fase 4 foi publicada na Azure (Canada East, plano F1 Linux) e validada em produção em 18 e 19/12/2026, com deploy, smoke tests, persistência, backup, restauração e revisão de logs registrados na seção 9 do [runbook operacional](runbook-operacao.md).

## 10. Critérios de aceite do MVP

- [x] Login obrigatório; Admin inicial criado por seed; cadastro público bloqueado.
- [x] Admin cria, edita e desativa usuários; usuário inativo não entra.
- [x] Usuário não acessa rotas de cadastro, configuração ou gestão de usuários.
- [x] CRUD de marcas e tamanhos com unicidade e ordenação.
- [x] CRUD de produtos com marca, tamanho, descrição e unidades por pacote.
- [x] Exclusão de cadastro com histórico é bloqueada e oferece desativação.
- [x] Entrada em pacote converte corretamente para unidades e exibe o snapshot.
- [x] Saída maior que o saldo é rejeitada com mensagem clara.
- [x] Edição/exclusão de movimentação revalida o saldo e impede negativo.
- [x] Dashboard mostra saldo, pacotes fechados/avulsos e status por produto.
- [x] Produto no mínimo aparece como crítico; abaixo do ideal, como atenção.
- [x] Configuração por produto funciona e, sem ela, valem os padrões globais.
- [x] Seed de tamanhos é idempotente.
- [x] Testes de domínio e integração verdes no CI.
- [x] Deploy na Azure com HTTPS; dados persistem após reinício e novo deploy.
- [x] Rotina de backup do banco definida e testada (exportação manual ou cópia externa).

Os critérios de 1 a 16 estão implementados, cobertos por testes automatizados verdes em `Release` e validados em produção. Os critérios 14 a 16 foram confirmados na execução do pipeline na `main`, no deploy na Azure e nos testes de backup, restauração e persistência registrados na seção 9 do [runbook operacional](runbook-operacao.md).

## 11. Registro da entrevista

| Tema | Decisão tomada |
|---|---|
| Público | Uso familiar, uma única casa; dados compartilhados; sem multi-tenant |
| Interface | ASP.NET Core MVC com Razor |
| Stack | .NET 10 LTS + EF Core + Clean Architecture |
| Banco | SQLite |
| Escopo do MVP | Núcleo de estoque (cadastros, movimentações, saldo, alertas) |
| Saldo | Derivado das movimentações |
| Regras de movimentação | Bloquear saldo negativo; permitir editar/excluir |
| Unidade de controle | Pacote fechado + unidade avulsa |
| Modelagem de pacote | Fator de conversão no produto + saldo em unidades |
| Tipos de movimentação | Entrada e Saída + motivo livre |
| Valor monetário | Opcional e informativo |
| Autenticação | ASP.NET Core Identity com papéis Admin/Usuário |
| Fluxo de senha | Somente login por senha; sem confirmação/recuperação por e-mail |
| Criação de contas | Admin cria contas; cadastro público fechado |
| Exclusão de cadastros | Desativar quando houver histórico |
| Configuração de estoque | Opcional por produto + padrão global editável |
| Consumo diário | Fora do MVP |
| Alertas | Destaque no dashboard |
| Testes | Domínio + integração |
| Seed | Tamanhos RN, P, M, G, XG |
| Deploy | Azure App Service |
| Banco em produção | SQLite persistido em `/home/data` |
| Hospedagem | Azure App Service Linux (.NET 10, plano F1 gratuito em Canada East), 1 instância, sem Always On no F1, HTTPS Only, TLS 1.2+ e FTPS desabilitado; `/health` validado por smoke tests (health check da plataforma indisponível no F1) |
| Deploy contínuo | GitHub Actions com publish em artefato e deploy em push na `main` via publish profile |
| Backup | `VACUUM INTO` diário e pré-deploy; no F1 o backup diário só roda enquanto a aplicação está ativa; download manual pelo Admin; retenção padrão de 7 dias (logs: 30 dias) |

## 12. Pontos em aberto

Pontos de produto confirmados durante a implementação:

1. **Valores em R$:** exibidos na lista de movimentações e no detalhe do produto, sem relatórios financeiros no MVP.
2. **"Estoque ideal" como gatilho de atenção:** a faixa entre o mínimo e o ideal é apenas aviso visual e não bloqueia operações.

A permissão do Usuário para editar/excluir as próprias movimentações foi decidida na Fase 3: somente o Admin edita ou exclui movimentações (RN-18 e DT-42). Na Fase 4 foram definidos o backup manual pelo Admin, o uso de `*.azurewebsites.net` no MVP e a retenção de backups (7 dias) e logs (30 dias). O plano gratuito F1 em Canada East foi mantido definitivamente, sem Always On; por isso o backup diário depende de a aplicação estar ativa, enquanto o backup manual e o snapshot pré-deploy cobrem deploys e cópias periódicas.

A Fase 4 foi validada em produção em 18 e 19/12/2026; o registro está na seção 9 do [runbook operacional](runbook-operacao.md) e as evoluções/hardening pós-MVP estão na seção 15 de [decisoes-tecnicas.md](decisoes-tecnicas.md).
