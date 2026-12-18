# Quadros-resumo de atividades na tela inicial — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or
> superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Mostrar na tela inicial da equipe os quadros com a quantidade de atividades de cada grupo (e das solicitações
a distribuir), cada um levando à lista já filtrada, e criar a marca Urgente da atividade.

**Architecture:** O número do quadro e o total da lista saem da mesma requisição: cada quadro é uma `ListarAtividades`
montada por um mapa único da Application. O contador e a lista passam pela mesma montagem de filtro e pela mesma função
de filtro do repositório, com um "hoje" só. Na Web, um mapeamento único converte essa requisição em URL e de volta. Os
quadros são um bloco próprio da tela inicial (`Components/Inicio`), no contrato comum com a #11 e a #13.

**Tech Stack:** .NET 10, ASP.NET Core Blazor (Server, pré-renderização), EF Core com PostgreSQL (Npgsql), xUnit,
FluentAssertions, bUnit, AngleSharp.

**Spec:** `docs/superpowers/specs/2026-12-14-quadros-do-inicio-design.md` (ler inteira antes da primeira tarefa).

## Global Constraints

- Só começa com a #7 e a #6 na `main`. A Tarefa 1 confere os nomes que elas deixaram; onde este plano diz um nome
  da #7 ou da #6 (conjuntos, mapeamento de `?situacao=`, serviço guardado), vale o nome real encontrado.
- Comandos, um por vez (a máquina reinicia com carga): `dotnet build -m:1` e depois `dotnet test --no-build`, com
  `--filter` sempre que possível. Git só pelo PowerShell.
- Commits em português, no estilo do `git log` (`feat(domain): …`, `feat(app): …`, `feat(infra): …`, `feat(web): …`,
  `docs: …`), terminando com a linha `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push, sem merge.
- `tokens.css` e `componentes.css` não se editam à mão; nada provisório no `app.css` (`AppCssTests`).
- Textos de tela exatamente como na spec. Os principais:
  - título do bloco: "Resumo das atividades"; troca: "Minhas" | "Escritório", grupo `aria-label="Quais atividades contar"`;
  - quadros: "Solicitações pendentes de distribuição", "Atividades em aberto", "Atividades em aberto — urgentes",
    "Atividades com prazo hoje", "Atividades atrasadas", "Atividades pendentes de conclusão";
  - nomes curtos (mobile): "Solicitações a distribuir", "Em aberto", "Urgentes", "Prazo hoje", "Atrasadas",
    "Pendentes de conclusão";
  - ajuda: "Inclui as suspensas."; anúncios: "Mostrando as suas atividades." e "Mostrando as atividades do escritório.";
  - lista: opção "Pendentes de conclusão (inclui as suspensas)"; seletor "Prazo" com "Todos", "Vence hoje",
    "Atrasadas"; caixas "Só urgentes" e "Só as minhas" (ajuda "Em que você é responsável ou revisora, e as sem
    responsável."); etiqueta "Urgente"; caixa do formulário "Urgente".
- URL da lista: `situacao` (os valores da #7 e `pendentes-de-conclusao`), `prazo` (`hoje`, `atrasadas`),
  `urgentes=sim`, `minhas=sim`.
- `ObterQuadrosDoInicio` **não** implementa `IConsultaAuditavel`.
- A marca Urgente nunca chega ao portal do cliente nem ao relatório do cliente.

## Review Focus

- **Virada do dia entre a tela inicial e a lista:** o link não leva data; a lista recalcula com o hoje novo. Coberto
  na Tarefa 4 (teste "virada do dia").
- **Diretora que é só revisora, e atividade sem responsável:** as duas entram no "Minhas" (de todos os diretores, no
  caso da sem responsável). Coberto na Tarefa 3 e na igualdade da Tarefa 4.
- **Produção mandando `minhas=sim` ou `SomenteMinhas`:** ignorado, escopo intacto. Testes nas Tarefas 3 e 6.
- **Valor de enum fora do definido vindo de fora** (`(PrazoDoFiltro)99`): `Validacao` ("Filtro inválido."). Teste na
  Tarefa 3.
- **Releitura da solicitação durante a criação com a urgência mudada:** a caixa segue a relida só se o diretor não
  mexeu. Teste na Tarefa 8.

## Ajustes pela `main` de 2026-12-15 (`4bb0099`)

Valem por cima das tarefas abaixo (spec, seção 14):

- **Tarefa 1, Step 1:** feito (merge de `origin/main` em `b760fd8`). Nomes reais: `SituacoesDaAtividade.EmAberto`,
  `NaoEncerradas`, `Do(grupo)`, `EstaEmAberto()`, `EstaEncerrada()`; `GrupoDeSituacao` no **domínio**
  (`AtividadesJuridicas.Domain.Atividades`); `ListarAtividades` e `FiltroDeAtividades` já com `Grupo` (último
  parâmetro); `FiltroDeSituacao` na Web; `CalendarioDeAtividadesGuardado` em `Web/Infra`; `AtividadeDetalhe` com
  `SituacaoDeVolta`.
- **Tarefa 3:** `GrupoDeSituacao` não se cria nem se troca. Os campos novos são só `Prazo` (`PrazoDoFiltro?`, no
  lugar de `SomenteAtrasadas`), `SomenteUrgentes` e `SomenteMinhas`, depois de `Grupo`:
  `ListarAtividades(StatusAtividade? Status = null, Guid? ResponsavelId = null, Guid? RevisorId = null, Guid? ClienteId = null, Guid? ProcessoId = null, PrazoDoFiltro? Prazo = null, string? Busca = null, int Pagina = 1, GrupoDeSituacao? Grupo = null, bool SomenteUrgentes = false, bool SomenteMinhas = false)`
  e `FiltroDeAtividades(..., PrazoDoFiltro? Prazo, string? Busca, DateOnly Hoje, GrupoDeSituacao? Grupo, bool SomenteUrgentes = false, Guid? MinhasDe = null)`.
- **Tarefa 6:** o mapeamento de `?situacao=` é o `FiltroDeSituacao`; entra `(null, NaoEncerradas)` com
  `pendentes-de-conclusao` depois de "Em aberto", e o rótulo do grupo passa a "Pendentes de conclusão (inclui as
  suspensas)". `FiltroDaUrl` cuida só de `prazo`, `urgentes` e `minhas` e reaproveita `FiltroDeSituacao` para
  `situacao`.
- **Tarefa 7:** o serviço não é renomeado; ganha `ListaGuardada? Lista` e `Guardar(ListaGuardada)`, e `Limpar()` a
  apaga.
- **Tarefa 8:** retomar e reativar são o diálogo `MudancaDeSituacao` sobre a ficha: a etiqueta vai ao lado do "Volta
  para". Reabrir (`AtividadeReabrir` → `MotivoComResponsaveis` → `CabecalhoDaAtividade`) mostra a etiqueta pela marca
  guardada, por um parâmetro do cabeçalho.
- **Tarefa 9:** a `Home` já tem o `ErrorBoundary` da #13 e o `@using`; o bloco entra antes de `AudienciasDaSemana`, o
  cartão "Minhas atividades" sai, e `Components/Inicio/QuadrosDeAtividades.razor` entra em `Migradas` de
  `TelasNoDesignSystemTests`.
- **Tarefa 5:** o artifact (`project/components/bundle.css`, título "Araújo Advocacia") está acessível por
  `read_shared_artifact`/`edit_version`. A seção nova vai no fim do bundle, com o cabeçalho de duas linhas das outras
  seções, e só ela é copiada para `componentes.css`.

---

### Task 1: Base atualizada e marca Urgente no domínio e nas requisições (commit isolado de assinatura)

**Files:**
- Modify: `src/AtividadesJuridicas.Domain/Atividades/Atividade.cs`
- Modify: `src/AtividadesJuridicas.Application/Atividades/SalvarAtividade.cs`
- Modify: `src/AtividadesJuridicas.Application/Solicitacoes/CriarAtividadeDaSolicitacao.cs`
- Modify: todas as construções dessas duas requisições em `src/` e `tests/` (inclusive `AtividadeFormulario.razor`, que
  por ora passa `false`; a caixa vem na Tarefa 8)
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/AtividadeTests.cs`,
  `tests/AtividadesJuridicas.UnitTests/Application/AtividadesTests.cs`,
  `tests/AtividadesJuridicas.UnitTests/Application/AtividadeDaSolicitacaoTests.cs`

**Interfaces:**
- Produces:
  - `Atividade.Urgente` (`bool`, setter privado);
  - `Atividade.Criar(DadosDaAtividade, VinculoDaAtividade, TipoAutor, Guid?, DateTime, Guid? solicitacaoId = null, bool urgente = false)`;
  - `void Atividade.DefinirUrgencia(bool urgente)`;
  - `bool Atividade.MostraUrgente` = `Urgente` e não encerrada (pela regra "encerrada" da #7);
  - `bool Atividade.VenceHoje(DateOnly hoje)` = em aberto e `DataEntrega == hoje` (se a #11 já criou a regra, usar a dela);
  - `SalvarAtividade(..., int Complexidade, bool Urgente, uint? VersaoEsperada = null)` — `Urgente` obrigatório;
  - `CriarAtividadeDaSolicitacao(..., int Complexidade, bool Urgente, bool AnexarDescricaoComoComentario, ...)` — obrigatório.

- [ ] **Step 1: Trazer a `main` e conferir a base**

Run (PowerShell, no worktree): `git fetch; git merge origin/main`
Conferir e anotar no topo do commit desta tarefa os nomes reais de: os conjuntos "em aberto"/"não encerrada" da #7,
o campo `SomenteEmAberto`, o mapeamento de `?situacao=` da Web, a carga em `OnParametersSetAsync` de
`Atividades.razor`, `SituacaoDeVolta` em `AtividadeDetalhe` e o serviço `CalendarioDeAtividadesGuardado` da #6.

- [ ] **Step 2: Escrever os testes de domínio que falham**

Em `AtividadeTests`:
- `Criar_sem_urgente_nasce_sem_a_marca` e `Criar_com_urgente_nasce_com_a_marca`;
- `DefinirUrgencia_liga_e_desliga_em_qualquer_situacao` (`[Theory]` sobre as nove situações, chegando a cada uma pelos métodos do domínio);
- `Acoes_do_fluxo_nao_mudam_a_marca` (suspender, retomar, cancelar, reativar, concluir, reabrir: `Urgente` continua `true`);
- `MostraUrgente_so_em_nao_encerrada`: verdadeiro em Criada, EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta e
  Suspensa; falso em Concluida e Cancelada; verdadeiro de novo depois de reabrir e de reativar;
- `VenceHoje_so_em_aberto_com_entrega_hoje`: verdadeiro em aberto com entrega = hoje; falso sem data, com ontem e
  amanhã, na suspensa que vence hoje, na cancelada e na concluída.

- [ ] **Step 3: Rodar e ver falhar**

Run: `dotnet build -m:1` — Expected: erros de compilação nos membros novos.

- [ ] **Step 4: Implementar os membros do domínio**

- [ ] **Step 5: Escrever os testes de aplicação que falham**

- `AtividadesTests.Salvar_grava_a_marca_na_criacao_e_na_edicao` (cria com `Urgente: true`, edita com `false`, confere `NoRepositorio(id).Urgente`);
- `AtividadeDaSolicitacaoTests.Criar_da_solicitacao_grava_a_marca_informada` (`true` e `false`).

- [ ] **Step 6: Implementar nas duas requisições e ajustar todas as construções**

`SalvarAtividadeManipulador`: na criação passa `urgente: requisicao.Urgente` a `Criar`; na edição chama
`existente.DefinirUrgencia(requisicao.Urgente)` junto com `Alterar`. `CriarAtividadeDaSolicitacaoManipulador` passa a
`Criar`. Nas construções existentes (testes e formulário), `Urgente: false`.

- [ ] **Step 7: Build e testes**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.UnitTests`
Expected: tudo passa.

- [ ] **Step 8: Commit (isolado, para as outras frentes rebasearem cedo)**

```
feat(domain): marca Urgente da atividade e o campo obrigatório nas requisições de gravação (#12)
```

---

### Task 2: Persistência da marca e carga das atividades de solicitação Alta

**Files:**
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Configuracoes/AtividadeConfiguracao.cs` (o arquivo de configuração de `Atividade`)
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Migrations/<timestamp>_UrgenciaDaAtividade.cs` (gerada por `dotnet ef migrations add UrgenciaDaAtividade`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/PropriedadesAuditadasTests.cs`,
  `tests/AtividadesJuridicas.IntegrationTests/AtividadesTests.cs`

**Interfaces:**
- Consumes: `Atividade.Urgente` (Tarefa 1).
- Produces: coluna `atividades.urgente boolean NOT NULL DEFAULT false`.

- [ ] **Step 1: Testes que falham**

- `PropriedadesAuditadasTests`: acrescentar `"Urgente"` à lista de `Atividade` (ordem alfabética, depois de `"Titulo"`).
- `AtividadesTests.Marca_urgente_vai_e_volta_do_banco_e_a_troca_entra_na_auditoria`: salva com `Urgente: true`,
  relê num escopo novo, edita para `false`, confere `Urgente` relido e o registro de alteração com
  `"Urgente": { "de": true, "para": false }`.
- `AtividadesTests.Migration_marca_as_nao_encerradas_de_solicitacao_alta`: num banco com atividades criadas antes da
  coluna não dá para reproduzir pelo EF; testar o SQL da carga isolado. Inserir, com `Urgente = false`: uma atividade
  em aberto de solicitação Alta, uma suspensa de Alta, uma concluída de Alta, uma cancelada de Alta, uma em aberto de
  Média e uma sem solicitação; executar `UrgenciaDaAtividade.SqlDaCarga` (constante pública da migration) com
  `ExecuteSqlRawAsync`; esperar `true` só nas duas primeiras.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~PropriedadesAuditadas|FullyQualifiedName~Marca_urgente|FullyQualifiedName~Migration_marca"`
Expected: FAIL.

- [ ] **Step 3: Mapear a coluna e gerar a migration**

`b.Property(a => a.Urgente).HasDefaultValue(false)` (coluna `urgente`, pelo padrão de nomes do contexto). No `Up`,
depois de `AddColumn`, `migrationBuilder.Sql(SqlDaCarga)`, com:

```sql
UPDATE atividades a SET urgente = true
FROM solicitacoes_do_cliente s
WHERE a.solicitacao_id = s.id AND s.urgencia = 3
  AND a.status NOT IN (6, 9) AND a.excluido_em IS NULL
```

(conferir o nome real da coluna de exclusão lógica no snapshot). O `Down` só remove a coluna. Gerar a migration
sobre a `main` do momento; se a #9 ou a #11 entrarem depois, refazer o `AppDbContextModelSnapshot` no merge.

- [ ] **Step 4: Build e testes**

Mesmos comandos do Step 2. Expected: PASS.

- [ ] **Step 5: Commit**

```
feat(infra): coluna da marca Urgente, com a carga das atividades não encerradas de solicitação Alta (#12)
```

---

### Task 3: Filtros novos da lista: grupo, prazo, urgentes e "Minhas"

**Files:**
- Modify: `src/AtividadesJuridicas.Application/Atividades/PortasDeAtividades.cs`
- Modify: `src/AtividadesJuridicas.Application/Atividades/ListarAtividades.cs`
- Modify: `src/AtividadesJuridicas.Application/Atividades/AcessoAAtividade.cs`
- Modify: `src/AtividadesJuridicas.Application/Atividades/ObterAtividade.cs`
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/AtividadeRepositorio.cs`
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`AtividadeRepositorioFalso`)
- Modify: chamadas de `ListarAtividades`/`FiltroDeAtividades`/`AtividadeResumo`/`AtividadeDetalhe` em `src/` e `tests/`
  (`Atividades.razor` por ora só traduz o filtro antigo; os controles novos vêm na Tarefa 6)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/AtividadesTests.cs`,
  `tests/AtividadesJuridicas.IntegrationTests/AtividadesTests.cs`

**Interfaces:**
- Produces (Application, namespace `AtividadesJuridicas.Application.Atividades`):
  - `enum GrupoDeSituacao { EmAberto = 1, NaoEncerradas = 2 }`; `enum PrazoDoFiltro { Hoje = 1, Atrasadas = 2 }`;
  - `ListarAtividades(StatusAtividade? Status = null, Guid? ResponsavelId = null, Guid? RevisorId = null, Guid? ClienteId = null, Guid? ProcessoId = null, PrazoDoFiltro? Prazo = null, string? Busca = null, int Pagina = 1, GrupoDeSituacao? Grupo = null, bool SomenteUrgentes = false, bool SomenteMinhas = false)`
    — `Prazo` no lugar de `SomenteAtrasadas` (`Atrasadas` = o antigo `true`); `Grupo` no lugar do `SomenteEmAberto` da #7;
  - `FiltroDeAtividades(StatusAtividade? Status, Guid? ResponsavelId, Guid? RevisorId, Guid? ClienteId, Guid? ProcessoId, PrazoDoFiltro? Prazo, string? Busca, DateOnly Hoje, GrupoDeSituacao? Grupo = null, bool SomenteUrgentes = false, Guid? MinhasDe = null)`;
  - `internal static FiltroDeAtividades AcessoAAtividade.Filtro(UsuarioAutenticado ator, ListarAtividades consulta, DateOnly hoje)`
    — a montagem única: Produção força `ResponsavelId = ator.Id` e ignora `SomenteMinhas`; Diretoria com
    `SomenteMinhas` põe `MinhasDe = ator.Id`;
  - `IAtividadeRepositorio.ContarAsync(Guid? responsavelId, Guid? minhasDe, DateOnly hoje, CancellationToken ct)`;
  - `AtividadeResumo` ganha `bool MostraUrgente` (último); `AtividadeDetalhe` ganha `bool Urgente` e `bool MostraUrgente` (últimos, depois de `SituacaoDeVolta`).
- Produces (Infra, privados de `AtividadeRepositorio`): `IQueryable<Atividade> Filtrar(IQueryable<Atividade>, FiltroDeAtividades)`
  — escopo ("Minhas": responsável, revisor ou sem nenhum responsável) e todos os filtros; `ListarAsync` e a contagem
  da Tarefa 4 a usam.

- [ ] **Step 1: Testes de aplicação que falham** (`AtividadesTests`, com o repositório falso)

- `Listar_repassa_grupo_prazo_urgentes_e_minhas`: monta atividades e confere os ids para cada campo isolado;
- `Listar_com_enum_fora_do_definido_responde_validacao`: `Prazo: (PrazoDoFiltro)99` e `Grupo: (GrupoDeSituacao)99`
  → `TipoErro.Validacao`, mensagem "Filtro inválido.";
- `Producao_ignora_SomenteMinhas_e_continua_no_seu_escopo`;
- `Minhas_da_diretoria_inclui_revisora_e_sem_responsavel`: Diana responsável em A, revisora em B, nada em C (de
  Davi), e D Criada sem responsável → `SomenteMinhas` dá A, B, D; para Davi, C e D;
- `Contadores_contam_o_escopo_de_Minhas_quando_aplicado`: `NoEscopo` e `Atrasadas` mudam com `SomenteMinhas`, e não
  mudam com `Prazo`, `Grupo` ou `SomenteUrgentes`;
- `Resumo_e_detalhe_levam_MostraUrgente` (e `Urgente` no detalhe, inclusive na concluída: `Urgente` true,
  `MostraUrgente` false).

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1` — Expected: erros de compilação nos campos novos.

- [ ] **Step 3: Implementar Application e repositório falso**

`ListarAtividadesManipulador` valida os enums com `Enum.IsDefined`, monta o filtro por `AcessoAAtividade.Filtro` e
chama `ContarAsync(ator.EhDiretoria ? null : ator.Id, filtro.MinhasDe, hoje, ct)`. O `Detalhe` da auditoria inclui
`Grupo`, `Prazo`, `SomenteUrgentes`, `SomenteMinhas` (enums como texto).

- [ ] **Step 4: Testes de integração que falham** (`AtividadesTests`, Postgres)

- `Filtros_novos_no_banco`: `Grupo` `EmAberto` e `NaoEncerradas` (suspensa só no segundo), `Prazo` `Hoje` e
  `Atrasadas` (suspensa e cancelada nunca), `SomenteUrgentes` com "Todas" traz a concluída urgente;
- `Minhas_no_banco_inclui_revisora_e_sem_responsavel_e_ignora_entrada_excluida`;
- `Contadores_no_banco_com_SomenteMinhas`.

- [ ] **Step 5: Implementar `Filtrar` no repositório real**

Grupo pelos conjuntos da #7 (`IN`); `Prazo.Hoje` pela expressão de `VenceHoje`; `Prazo.Atrasadas` pela de atrasada;
"Minhas" = `a.Responsaveis.Any(r => r.UsuarioId == id) || a.RevisorId == id || !a.Responsaveis.Any()`. `ListarAsync`
e `ContarAsync` partem de `Filtrar`.

- [ ] **Step 6: Build e testes**

Run: `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~AtividadesTests"`
Expected: PASS (unitários e integração).

- [ ] **Step 7: Commit**

```
feat(app): filtros de grupo, prazo, urgentes e "Minhas" na lista de atividades (#12)
```

---

### Task 4: Consulta dos quadros e o mapa único quadro → filtro

**Files:**
- Create: `src/AtividadesJuridicas.Application/Atividades/ObterQuadrosDoInicio.cs` (requisição, manipulador, `QuadrosDoInicio`, `QuadroDeAtividades`, `MapaDosQuadros`)
- Modify: `src/AtividadesJuridicas.Application/Atividades/PortasDeAtividades.cs` (método novo do repositório)
- Modify: `src/AtividadesJuridicas.Application/Solicitacoes/PortasDeSolicitacoes.cs`
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/AtividadeRepositorio.cs`, `SolicitacaoRepositorio.cs`
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs`
- Create: `tests/AtividadesJuridicas.UnitTests/Application/QuadrosDoInicioTests.cs`
- Create: `tests/AtividadesJuridicas.IntegrationTests/QuadrosDoInicioTests.cs`

**Interfaces:**
- Consumes: `ListarAtividades`, `AcessoAAtividade.Filtro`, `Filtrar` (Tarefa 3).
- Produces:
  - `enum QuadroDeAtividades { EmAberto = 1, EmAbertoUrgentes = 2, PrazoHoje = 3, Atrasadas = 4, PendentesDeConclusao = 5 }`;
  - `static class MapaDosQuadros { static ListarAtividades Consulta(QuadroDeAtividades quadro, bool somenteMinhas); static IReadOnlyList<QuadroDeAtividades> Todos }`
    com a tabela da spec, seção 5.2 (`Prazo`, `Grupo`, `SomenteUrgentes`, e `SomenteMinhas = somenteMinhas`);
  - `record ObterQuadrosDoInicio(bool SomenteMinhas = false) : IRequisicao<Resultado<QuadrosDoInicio>>` (sem `IConsultaAuditavel`);
  - `record QuadrosDoInicio(int? SolicitacoesPendentes, int EmAberto, int EmAbertoUrgentes, int PrazoHoje, int Atrasadas, int PendentesDeConclusao)`;
  - `Task<IReadOnlyList<int>> IAtividadeRepositorio.ContarPorFiltrosAsync(IReadOnlyList<FiltroDeAtividades> filtros, CancellationToken ct)`
    (um número por filtro, na ordem, cada um por `Filtrar` + `CountAsync`);
  - `Task<int> ISolicitacaoRepositorio.ContarAguardandoAsync(CancellationToken ct)` (a condição do filtro "Aguardando" de `ListarAsync`).

- [ ] **Step 1: Testes unitários que falham** (`QuadrosDoInicioTests`)

- `Cliente_e_sem_acesso_recebem_acesso_negado`;
- `Producao_nao_recebe_solicitacoes_e_SomenteMinhas_nao_muda_nada`;
- `Nao_e_consulta_auditavel`: `typeof(ObterQuadrosDoInicio).Should().NotImplement<IConsultaAuditavel>()`;
- `Le_o_hoje_uma_vez_so`: um `ICalendarioDoEscritorio` falso que conta as leituras de `Hoje` → 1;
- `Mapa_tem_a_tabela_da_spec`: para cada quadro, `Consulta(q, false)` com o `Grupo`/`Prazo`/`SomenteUrgentes` da
  tabela e o resto padrão; `Consulta(q, true).SomenteMinhas` verdadeiro.

- [ ] **Step 2: Rodar e ver falhar** — `dotnet build -m:1` (Expected: tipos inexistentes).

- [ ] **Step 3: Implementar**

O manipulador lê `calendario.Hoje` uma vez, monta `AcessoAAtividade.Filtro(ator, MapaDosQuadros.Consulta(q, req.SomenteMinhas), hoje)`
para cada quadro de `Todos`, chama `ContarPorFiltrosAsync` uma vez e, só para a Diretoria, `ContarAguardandoAsync`.
Registrar o manipulador como os demais (o `RegistroDeManipuladoresTests` cobre). Não acrescentar ao portão do cliente.

- [ ] **Step 4: Testes de integração que falham** (`QuadrosDoInicioTests`, `TesteComBanco`)

Os manipuladores de `ObterQuadrosDoInicio` e de `ListarAtividades` são construídos dentro de `EmEscopoAsync`, com os
repositórios do escopo e um calendário de teste com dia fixo (o `hoje` do cenário).
- `Cada_quadro_e_igual_ao_total_da_lista_do_seu_link`: `[Theory]` sobre os três escopos (Diana "Minhas", Diana
  "Escritório", Pedro da Produção); para cada `q` em `MapaDosQuadros.Todos`, o número do quadro `==`
  `Listar(MapaDosQuadros.Consulta(q, minhas)).Total`. Massa da spec, seção 11 (nove situações com e sem marca; entrega
  ontem, hoje, amanhã e sem data; suspensa vencendo hoje; concluída e cancelada urgentes; Diana só responsável, só
  revisora em cada situação, as duas, nenhuma; Criada sem responsável). Esperados explícitos para "Minhas" de Diana:
  escrever os números à mão a partir da massa, além da igualdade;
- `Criada_sem_responsavel_conta_no_Minhas_de_dois_diretores` (Diana e Davi);
- `Virada_do_dia_muda_prazo_hoje_e_atrasadas_igual_nos_dois`: dia D e D+1 com a mesma massa;
- `So_aguardando_conta_nas_solicitacoes` (aguardando, cancelada pelo cliente, distribuída);
- `Excluida_e_entrada_de_responsavel_excluida_nao_contam`.

- [ ] **Step 5: Implementar os dois métodos de repositório reais e rodar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~QuadrosDoInicio|FullyQualifiedName~RegistroDeManipuladores|FullyQualifiedName~PortaoDoCliente"`
Expected: PASS.

- [ ] **Step 6: Commit**

```
feat(app): quadros do início contados pela mesma regra da lista, sem registro de acesso (#12)
```

---

### Task 5: Classes do design system (pré-requisito das telas)

**Files:**
- Modify (cópia gerada do artifact): `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css`, `tokens.css` se houver token novo
- Test: `tests/AtividadesJuridicas.UnitTests/ComponentesCssTests.cs`

**Interfaces:**
- Produces as classes: `aj-quadros`, `aj-quadro`, `aj-quadro__nome`, `aj-quadro__ajuda`, `aj-quadro__numero`,
  `aj-quadro__numero--alerta`, `aj-etiqueta--urgente`. Os nomes dos elementos internos podem mudar no artifact;
  o que vale é o que for copiado.

- [ ] **Step 1: Desenhar no artifact do design system** (https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS)

Requisitos da spec, seção 6.3: três colunas no desktop, duas no tablet e no mobile; último item ímpar ocupando a
linha; alturas alinhadas com o número embaixo; foco visível; número de alerta com a cor da etiqueta "Atrasada";
`aj-etiqueta--urgente` diferente de "Para correção" também pela forma (ícone ou contorno). Se o artifact estiver
inacessível, **parar aqui** e avisar: as Tarefas 6, 8 e 9 esperam.

- [ ] **Step 2: Copiar `components/bundle.css` e `tokens.json` como nas cópias anteriores** (ver o commit `8eefe94`).

- [ ] **Step 3: Teste** — acrescentar as classes novas à lista esperada de `ComponentesCssTests` (se ela listar
  classes) e rodar `dotnet build -m:1` e `dotnet test --no-build --filter "FullyQualifiedName~ComponentesCss|FullyQualifiedName~AppCss"`. Expected: PASS.

- [ ] **Step 4: Commit**

```
feat(web): classes dos quadros do início e da etiqueta Urgente, copiadas do design system (#12)
```

---

### Task 6: Lista de atividades: URL, controles, chips e linha de filtros

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Atividades/FiltroDaLista.cs` (o filtro aplicado, público, saído do record privado `FiltroAplicado` de `Atividades.razor`)
- Modify: o mapeamento de URL da #7 (em `RotulosDeAtividade` ou no irmão que ela criou) ou Create
  `src/AtividadesJuridicas.Web/Components/Atividades/FiltroDaUrl.cs`
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Atividades.razor`
- Modify: `src/AtividadesJuridicas.Web/Infra/RotulosDeAtividade.cs`, `TextosDeAtividade.cs` (rótulos e o texto da linha de filtros)
- Test: `tests/AtividadesJuridicas.IntegrationTests/AtividadesInterativosTests.cs`,
  `tests/AtividadesJuridicas.IntegrationTests/AtividadesWebTests.cs`,
  Create `tests/AtividadesJuridicas.IntegrationTests/FiltroDaUrlTests.cs`

**Interfaces:**
- Consumes: `ListarAtividades`, `MapaDosQuadros` (Tarefas 3 e 4).
- Produces:
  - `record FiltroDaLista(string? Busca, StatusAtividade? Status, GrupoDeSituacao? Grupo, PrazoDoFiltro? Prazo, bool SomenteUrgentes, bool SomenteMinhas, Guid? ResponsavelId, Guid? RevisorId)`
    com `static FiltroDaLista Nenhum`, `ListarAtividades Consulta(int pagina)` e `bool TemFiltroDoPainel`;
  - `static class FiltroDaUrl`:
    - `string Endereco(ListarAtividades consulta)` → `/atividades` mais `?situacao=…&prazo=…&urgentes=sim&minhas=sim`, só com o que houver, nessa ordem;
    - `FiltroDaLista Ler(string? situacao, string? prazo, string? urgentes, string? minhas)` (desconhecido = ausente);
    - `string Chave(string? situacao, string? prazo, string? urgentes, string? minhas)` (a forma normalizada, para comparar navegações e para a Tarefa 7);
  - `static string TextosDeAtividade.FiltrosAplicados(int total, FiltroDaLista filtro, Func<Guid, string?> nomeDoUsuario)`.

- [ ] **Step 1: Testes de mapeamento que falham** (`FiltroDaUrlTests`)

- `Ida_e_volta_de_cada_quadro`: para cada `q` e `minhas` em {false, true},
  `FiltroDaUrl.Ler(<parâmetros de FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(q, minhas))>).Consulta(1)` é igual a
  `MapaDosQuadros.Consulta(q, minhas)`;
- `Enderecos_exatos`: `EmAbertoUrgentes` sem minhas → `/atividades?situacao=em-aberto&urgentes=sim`; `Atrasadas` com
  minhas → `/atividades?prazo=atrasadas&minhas=sim`; `PendentesDeConclusao` → `/atividades?situacao=pendentes-de-conclusao`;
- `Valor_desconhecido_e_ausente` (`prazo=ontem`, `urgentes=talvez`, `situacao=xyz`);
- `Situacao_e_grupo_nos_dois_sentidos` para os 11 valores.

- [ ] **Step 2: Testes de tela que falham** (`AtividadesInterativosTests`, bUnit)

- `Seletor_de_situacao_tem_as_12_opcoes_na_ordem` (ajusta o teste da #7 que fixa a ordem);
- `Seletor_de_prazo_tem_Todos_Vence_hoje_Atrasadas`;
- `So_as_minhas_so_para_a_diretoria` e `So_urgentes_para_todos`;
- `Parametros_da_url_aplicam_e_marcam_os_controles` (`[Theory]` com cada parâmetro e com `situacao=em-aberto&urgentes=sim`;
  confere a `ListarAtividades` recebida pelo despachante falso);
- `Minhas_na_url_e_ignorado_para_a_producao`;
- `Troca_de_parametro_com_a_pagina_aberta_reabre_a_tela` e `Mesmo_endereco_nao_recarrega`;
- `Acoes_e_campos` (`[Theory]` com as linhas da tabela da spec, seção 7.3: aplicar um filtro completo, executar a ação,
  conferir a `ListarAtividades` enviada);
- `Chip_Todas_so_pressionado_sem_filtro_do_painel` (com urgentes, minhas, responsável: `aria-pressed="false"`; com
  só busca: `"true"`), `Chip_Atrasadas_marca_o_prazo`;
- `Linha_de_filtros_nas_tres_visoes_com_o_total` ("12 atividades · Em aberto · Só urgentes · Só as minhas") e
  `Sem_filtro_nao_ha_linha`;
- `Etiqueta_Urgente_na_tabela_e_no_cartao_so_com_MostraUrgente`;
- `Botao_do_painel_da_diretoria_no_tablet_diz_Mais_filtros`.

- [ ] **Step 3: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~FiltroDaUrl|FullyQualifiedName~AtividadesInterativos|FullyQualifiedName~AtividadesWeb"`
Expected: FAIL.

- [ ] **Step 4: Implementar**

- `[SupplyParameterFromQuery]` para `prazo`, `urgentes`, `minhas`, ao lado do `situacao` da #7; a reabertura passa a
  comparar `FiltroDaUrl.Chave(...)`;
- campos: o filtro de edição ganha `Grupo`/`Prazo`/`SomenteUrgentes`/`SomenteMinhas`; "Só atrasadas" sai;
- chips pela tabela da spec; "Todas" pressionado só com `!TemFiltroDoPainel`;
- a linha `aj-ajuda` acima da lista, nas três visões, quando há filtro do painel ou busca;
- subtítulo e chips continuam lendo `NoEscopo`/`Atrasadas` (que já contam "Minhas" pela Tarefa 3).

- [ ] **Step 5: Rodar** — mesmos comandos do Step 3. Expected: PASS. Rodar também os testes que usavam "Só
  atrasadas" e ajustá-los para o seletor "Prazo".

- [ ] **Step 6: Commit**

```
feat(web): lista de atividades com grupo, prazo, urgentes e "Minhas", pela URL e pelos controles (#12)
```

---

### Task 7: Volta da ficha para a lista filtrada

**Files:**
- Modify: o serviço guardado da #6 (`src/AtividadesJuridicas.Web/Infra/CalendarioDeAtividadesGuardado.cs`, ou o nome
  real) — ganha o espaço da lista
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Atividades.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/AtividadesInterativosTests.cs` e o teste do serviço da #6

**Interfaces:**
- Consumes: `FiltroDaLista`, `FiltroDaUrl.Chave` (Tarefa 6).
- Produces: `record ListaGuardada(FiltroDaLista Filtro, int Pagina, string ChaveDaUrl)` e a propriedade
  `ListaGuardada? Lista { get; set; }` no serviço, apagada pelo mesmo `Limpar()` e pela mesma saída da seção.

- [ ] **Step 1: Testes que falham**

- `Volta_sem_parametros_restaura_o_guardado` (filtro e página);
- `Volta_com_os_mesmos_parametros_restaura_o_guardado` (o usuário mudou o filtro depois do atalho);
- `Parametros_diferentes_aplicam_a_url`;
- no teste do serviço: `Limpar_apaga_tambem_a_lista` e `Sair_da_secao_apaga_a_lista`.

- [ ] **Step 2: Rodar e ver falhar** (`dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~AtividadesInterativos|FullyQualifiedName~Guardado"`).

- [ ] **Step 3: Implementar** — a lista grava a cada consulta; na primeira carga de uma instância nova segue os três
  casos da spec, seção 7.5. Se a coordenação aprovar, renomear o serviço para `AtividadesGuardadas` neste commit.

- [ ] **Step 4: Rodar** — mesmos comandos. Expected: PASS.

- [ ] **Step 5: Commit**

```
feat(web): "← Atividades" da ficha volta à lista com o filtro de onde se veio (#12)
```

---

### Task 8: Caixa e etiqueta Urgente no formulário, na ficha e nas telas de reabrir, retomar e reativar

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFormulario.razor`
- Modify: o cabeçalho da ficha (`src/AtividadesJuridicas.Web/Components/Atividades/CabecalhoDaAtividade.razor` ou equivalente)
- Modify: `MotivoComResponsaveis` (reabrir) e as telas de retomar e reativar da #7
- Test: `tests/AtividadesJuridicas.IntegrationTests/AtividadeFormularioInterativoTests.cs`,
  `AtividadeDaSolicitacaoInterativaTests.cs`, `AtividadeFichaInterativaTests.cs`, `AtividadeFichaWebTests.cs`

**Interfaces:**
- Consumes: `AtividadeDetalhe.Urgente`/`MostraUrgente` (Tarefa 3), `SalvarAtividade.Urgente`,
  `CriarAtividadeDaSolicitacao.Urgente` (Tarefa 1), `aj-etiqueta--urgente` (Tarefa 5).

- [ ] **Step 1: Testes que falham**

- `Caixa_urgente_depois_da_complexidade_e_enviada_ao_salvar`;
- `Edicao_mostra_a_marca_guardada_mesmo_em_concluida`;
- `Da_solicitacao_alta_vem_marcada_e_baixa_e_media_desmarcadas` (`[Theory]`);
- `Releitura_com_urgencia_mudada_segue_a_relida_se_o_diretor_nao_mexeu` e
  `Releitura_nao_muda_a_caixa_depois_que_o_diretor_mexeu` (a releitura que já existe: conflito de versão e
  confirmação de solicitação cancelada);
- `Ficha_mostra_Urgente_so_com_MostraUrgente` (Diretoria e Produção);
- `Reabrir_retomar_e_reativar_mostram_Urgente_pela_marca_guardada`.

- [ ] **Step 2: Rodar e ver falhar** (`dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~AtividadeFormulario|FullyQualifiedName~AtividadeDaSolicitacaoInterativa|FullyQualifiedName~AtividadeFicha"`).

- [ ] **Step 3: Implementar** — o formulário guarda `_urgenteTocada` (vira verdadeiro no `@onchange` da caixa); ao
  carregar e ao reler a solicitação, se `!_urgenteTocada`, `Urgente = solicitacao.Urgencia == UrgenciaDaSolicitacao.Alta`.

- [ ] **Step 4: Rodar** — mesmos comandos. Expected: PASS.

- [ ] **Step 5: Commit**

```
feat(web): caixa Urgente no formulário e etiqueta na ficha e nas telas de volta da atividade (#12)
```

---

### Task 9: Bloco dos quadros na tela inicial

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Inicio/QuadrosDeAtividades.razor`
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Home.razor` (tira "Minhas atividades", inclui o bloco num `ErrorBoundary`, encerra a tela no `AoPerderAcesso`)
- Modify: `src/AtividadesJuridicas.Web/Components/_Imports.razor` (`@using AtividadesJuridicas.Web.Components.Inicio`; conflito esperado com a #11 e a #13)
- Test: Create `tests/AtividadesJuridicas.IntegrationTests/QuadrosDeAtividadesInterativosTests.cs`; Modify `InicioWebTests.cs`

**Interfaces:**
- Consumes: `ObterQuadrosDoInicio`, `QuadrosDoInicio`, `MapaDosQuadros` (Tarefa 4), `FiltroDaUrl.Endereco` (Tarefa 6),
  classes da Tarefa 5.
- Produces: `QuadrosDeAtividades` com `[Parameter, EditorRequired] UsuarioAutenticado Ator` e
  `[Parameter] EventCallback AoPerderAcesso` (o contrato comum da spec, seção 6.1).

- [ ] **Step 1: Testes que falham** (bUnit, `TelaInterativa`, respondendo `ObterQuadrosDoInicio`)

- `Diretoria_ve_seis_quadros_na_ordem_com_links_de_Minhas` (hrefs exatos, com `minhas=sim` nas atividades e
  `/solicitacoes` no primeiro);
- `Troca_para_Escritorio_consulta_com_SomenteMinhas_falso_e_tira_minhas_dos_links`;
- `Troca_tem_grupo_rotulado_e_aria_pressed`; `Durante_a_consulta_aria_disabled_aria_busy_e_numeros_antigos`;
  `Ao_terminar_anuncia_no_status` (os dois textos);
- `Producao_ve_cinco_quadros_sem_solicitacoes_e_sem_troca`;
- `Zero_aparece` e `Atrasadas_com_alerta_so_acima_de_zero`;
- `Pendentes_tem_a_ajuda`; `Nome_curto_no_mobile` (os seis nomes da Global Constraints);
- `Falha_mostra_o_erro_sem_numeros_e_mantem_titulo_e_troca`; `Acesso_negado_chama_AoPerderAcesso`;
- `Section_rotulada_pelo_h2_e_quadros_em_ul`.

Em `InicioWebTests`: o início da equipe não tem mais "Minhas atividades"; tem o `h2` "Resumo das atividades"; os
`href` do corpo passam a ser os dos quadros, mais `/agenda` enquanto a #13 não entra; o início do cliente não muda;
`Excecao_no_bloco_e_contida_com_Tentar_de_novo` (despachante que lança).

- [ ] **Step 2: Rodar e ver falhar** (`dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~QuadrosDeAtividades|FullyQualifiedName~InicioWeb"`).

- [ ] **Step 3: Implementar o componente e a `Home`**

- [ ] **Step 4: Rodar** — mesmos comandos. Expected: PASS.

- [ ] **Step 5: Commit**

```
feat(web): quadros-resumo de atividades na tela inicial, com a troca Minhas | Escritório (#12)
```

---

### Task 10: Emendas às specs e verificação final

**Files:**
- Modify: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`,
  `2026-11-13-solicitacoes-do-cliente-design.md`, `2026-10-08-portal-do-cliente-design.md`,
  `2026-10-10-migracao-para-o-design-system-design.md` (texto da spec da #12, seção 9)
- Modify: `src/AtividadesJuridicas.Domain/Solicitacoes/TiposDaSolicitacao.cs` (comentário de `UrgenciaDaSolicitacao`:
  "É informação para a equipe. A Alta só sugere a marca Urgente na atividade criada a partir da solicitação.")
- Modify: `docs/superpowers/specs/2026-12-14-quadros-do-inicio-design.md` (estado: implementada; o que mudou na
  implementação, se algo mudou)

- [ ] **Step 1: Aplicar as emendas e o comentário.**

- [ ] **Step 2: Verificação completa**

Run: `dotnet build -m:1` — Expected: 0 erros, 0 avisos novos.
Run: `dotnet test --no-build` — Expected: todos passam.

- [ ] **Step 3: Conferir no navegador** (ambiente descartável, como na memória do projeto): início da Diretoria nos dois
  modos e da Produção, nas três larguras; clicar em cada quadro e conferir o total; voltar da ficha.

- [ ] **Step 4: Commit**

```
docs: emendas das specs pelos quadros do início e pela marca Urgente (#12)
```
