# Audiências e reuniões da semana na tela inicial: plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Um bloco na tela inicial da equipe que conta as audiências e reuniões que ainda vão começar na semana, com
atalhos para a Agenda filtrada pelo tipo, e mostra a próxima audiência. A Agenda passa a ter o tipo no endereço.

**Architecture:** Uma consulta nova na Application (`ObterResumoDaSemana`, sem auditoria) com dois métodos novos no
repositório de eventos. Um componente `Components/Inicio/AudienciasDaSemana.razor` que a `Home` inclui num
`ErrorBoundary`. O tipo entra em `PeriodoDaAgenda`, que já gera todos os endereços da Agenda, e a ficha e o formulário
do evento o repassam.

**Tech Stack:** .NET 10, Blazor (SSR com pré-renderização e circuito interativo), EF Core com PostgreSQL, xUnit,
FluentAssertions, bUnit.

**Spec:** `docs/superpowers/specs/2026-12-14-quadro-da-semana-design.md` (lida junto com este plano; as seções citadas
abaixo são dela).

## Global Constraints

- Build e testes um comando por vez, nunca em paralelo: `dotnet build -m:1` e depois `dotnet test --no-build` (com
  `--filter` quando indicado). A máquina reinicia sob carga.
- `tokens.css`, `componentes.css` e `app.css` não mudam. Só classes que já existem (spec, seção 6, "Design system").
- Textos exatos da spec: "Audiências e reuniões da semana", "Abrir agenda", "De agora até domingo, {dd/MM/yyyy}",
  "Hoje, até o fim do dia", "Todo o escritório · ", ", ainda nesta semana, abrir na agenda", "Próxima audiência",
  "Nenhuma audiência marcada", "Não foi possível carregar as audiências e reuniões da semana.", "Tentar de novo",
  "só audiências", "só reuniões", "só prazos", "só outros eventos", formato "quarta-feira, 16/12/2026 às 10:30".
- Valores de `tipo` no endereço: `audiencia`, `reuniao`, `prazo`, `outro`, os de `CartaoDeEvento.Sufixo`. Comparação
  exata, como a de `visao`.
- `ObterResumoDaSemana` não implementa `IConsultaAuditavel`.
- O processo da próxima audiência é lido pelos filtros globais (sem `IgnoreQueryFilters`); os nomes dos participantes,
  com `IgnoreQueryFilters`, como em `ListarAsync`.
- Relógio lido uma vez por consulta; o dia vem de `ICalendarioDoEscritorio.ParaLocal(agora)`.
- Comentários e mensagens de commit em português, no estilo do `git log`, terminando com
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push, sem merge.

## Review Focus

1. **A tela inicial aberta de domingo para segunda:** os atalhos levam `data={Segunda}` do servidor e continuam abrindo
   a semana que foi contada, não a nova. Teste na Tarefa 6
   (`Atalhos_levam_a_segunda_contada_e_nao_a_de_hoje`).
2. **`?tipo=Audiencia` (maiúscula), digitado ou colado por alguém:** a pessoa espera a Agenda funcionando, sem erro.
   Vale "Todos", como a `visao` com maiúscula, e não volta nos links. Teste na Tarefa 3
   (`Tipo_com_maiuscula_vale_todos`).
3. **Exceção na consulta do bloco:** o resto da tela inicial continua, e "Tentar de novo" remonta só o bloco. Teste na
   Tarefa 7 (`Excecao_no_bloco_mostra_o_aviso_e_mantem_a_tela`).
4. **Voltar do navegador depois de "Filtrar" por tipo:** o campo Tipo acompanha o endereço e a consulta acontece uma vez
   só. Teste na Tarefa 4 (`Voltar_do_navegador_regrava_o_campo_tipo_e_consulta_uma_vez`).
5. **Título, processo, local e participantes longos a 390px:** quebram linha dentro do painel, sem rolagem horizontal.
   Conferência no navegador na Tarefa 8 (passo 3), com um evento de título de 200 caracteres e seis participantes.

---

## Arquivos

| Arquivo | O que muda |
|---|---|
| `src/AtividadesJuridicas.Application/Agenda/PortasDeAgenda.cs` | `AgendaOpcoes.SegundaDe`; `ResumoDaSemana`, `ProximaAudiencia`; dois métodos em `IEventoRepositorio` |
| `src/AtividadesJuridicas.Application/Agenda/ObterResumoDaSemana.cs` | Novo: requisição e manipulador |
| `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/EventoRepositorio.cs` | Os dois métodos; filtro de visibilidade numa expressão só |
| `src/AtividadesJuridicas.Web/Components/Agenda/PeriodoDaAgenda.cs` | `Tipo` no período e no endereço |
| `src/AtividadesJuridicas.Web/Components/Agenda/RotulosDeAgenda.cs` | `SegundaDe` delega; `SoDoTipo`, `DataEHora`, `ApoioDaSemana` |
| `src/AtividadesJuridicas.Web/Components/Pages/Agenda.razor` | Tipo lido do endereço; "Filtrar" navega; subtítulo e linha do mês |
| `src/AtividadesJuridicas.Web/Components/Pages/EventoFicha.razor`, `EventoFormulario.razor` | `tipo` na origem; tipo pré-escolhido no evento novo |
| `src/AtividadesJuridicas.Web/Components/Inicio/AudienciasDaSemana.razor` | Novo: o bloco |
| `src/AtividadesJuridicas.Web/Components/Pages/Home.razor`, `Components/_Imports.razor` | Blocos empilhados com `ErrorBoundary`; sai "Agenda da semana" |
| `tests/AtividadesJuridicas.UnitTests/Application/ResumoDaSemanaTests.cs` | Novo |
| `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` | Métodos novos no `EventoRepositorioFalso` |
| `tests/AtividadesJuridicas.IntegrationTests/ResumoDaSemanaTests.cs`, `RelogioDeTeste.cs`, `TesteComBanco.cs` | Novo; relógio compartilhado; gancho de serviços |
| `tests/AtividadesJuridicas.IntegrationTests/AgendaPuraTests.cs`, `AgendaInterativaTests.cs`, `AgendaWebTests.cs`, `EventoFicha*Tests.cs`, `EventoFormulario*Tests.cs`, `InicioWebTests.cs`, `AudienciasDaSemanaTests.cs` (novo), `InicioInterativoTests.cs` (novo) | Testes das tarefas |
| `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`, `2026-10-10-migracao-para-o-design-system-design.md`, `docs/superpowers/plans/2026-10-15-fase-9f-agenda.md` | Emendas (spec, seção 9) |

---

### Task 0: Base com a #9

**Files:** nenhum.

- [ ] **Step 1: Conferir que o commit da #9 está na base**

Run (PowerShell): `git fetch origin; git merge-base --is-ancestor d8179d8 origin/main; $LASTEXITCODE`
Expected: `0`. Se for `1`, **pare** e avise o coordenador: a spec exige a #9 na `main` antes.

- [ ] **Step 2: Rebasear o branch sobre a `main` atualizada**

Run: `git rebase origin/main` (o branch só tem commits de documentação; não deve haver conflito).
Depois: `git grep -n "DateTime InicioDoDiaEmUtc" -- src/AtividadesJuridicas.Application/Comum/Portas.cs` deve achar a
linha.

---

### Task 1: Consulta `ObterResumoDaSemana` na Application

**Files:**
- Modify: `src/AtividadesJuridicas.Application/Agenda/PortasDeAgenda.cs`
- Create: `src/AtividadesJuridicas.Application/Agenda/ObterResumoDaSemana.cs`
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`EventoRepositorioFalso`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/ResumoDaSemanaTests.cs`

**Interfaces:**
- Consumes: `ICalendarioDoEscritorio.ParaLocal(DateTime)`, `InicioDoDiaEmUtc(DateOnly)` (da #9); `IRelogio.AgoraUtc`.
- Produces:
  - `AgendaOpcoes.SegundaDe(DateOnly dia): DateOnly`;
  - `record ResumoDaSemana(DateOnly Segunda, DateOnly Hoje, int Audiencias, int Reunioes, ProximaAudiencia? ProximaAudiencia)`;
  - `record ProximaAudiencia(Guid Id, string Titulo, DateTime InicioEm, string? Local, string? ProcessoTitulo, IReadOnlyList<string> Participantes)`;
  - `IEventoRepositorio.ContarPorTipoAsync(DateTime deUtc, DateTime ateUtc, Guid? visivelPara, CancellationToken ct): Task<IReadOnlyDictionary<TipoEvento, int>>`;
  - `IEventoRepositorio.ProximoAsync(TipoEvento tipo, DateTime aPartirDeUtc, Guid? visivelPara, CancellationToken ct): Task<ProximaAudiencia?>`;
  - `record ObterResumoDaSemana() : IRequisicao<Resultado<ResumoDaSemana>>` e `ObterResumoDaSemanaManipulador(IContextoDeAcesso, IEventoRepositorio, ICalendarioDoEscritorio, IRelogio)`.

- [ ] **Step 1: Escrever os testes que falham**

Em `ResumoDaSemanaTests`, com o `Cenario` (`_c.Relogio`, `_c.Calendario`, `_c.Eventos`, `_c.Como(ator)`), eventos
criados com `Evento.Criar` e postos em `_c.Eventos.Itens`. Relógio padrão do teste: `2026-12-16 13:00 UTC` (quarta
10:00 em São Paulo; semana de 14 a 20/12; fim = `2026-12-21 03:00 UTC`).

```csharp
[Fact] Sem_ator_e_acesso_negado()          // Erro == TipoErro.AcessoNegado
[Fact] Conta_audiencias_e_reunioes_que_comecam_de_agora_ate_o_fim_do_domingo()
    // audiência 16/12 14:00 UTC, reunião 20/12 23:00 UTC (domingo 20:00 SP), prazo e outro na semana:
    // Audiencias == 1, Reunioes == 1, Segunda == 2026-12-14, Hoje == 2026-12-16
[Fact] Inicio_igual_a_agora_conta_e_inicio_no_fim_da_semana_nao()
    // audiência às 13:00 UTC de 16/12 conta; reunião às 2026-12-21 03:00 UTC não; audiência às 12:59 não
[Fact] No_domingo_a_semana_e_a_que_comecou_seis_dias_antes()
    // relógio 2026-12-21 02:00 UTC (domingo 23:00 SP): Segunda == 2026-12-14, Hoje == 2026-12-20;
    // reunião 2026-12-21 02:30 UTC conta
[Fact] Le_o_relogio_uma_vez()
    // RelogioFixo com contador de leituras (acrescente `public int Leituras` incrementado no get): Leituras == 1
[Fact] Producao_consulta_so_o_que_ve_e_diretoria_tudo()
    // evento só da Paula: Pedro não conta, conta o dele (positiva no mesmo teste); Diretor conta os dois
[Fact] Proxima_audiencia_e_a_primeira_a_partir_de_agora_mesmo_em_outra_semana()
    // audiência só em 2027-01-05: ProximaAudiencia.Id é ela; reunião anterior não vira próxima
[Fact] Sem_audiencia_a_frente_a_proxima_e_nula()
[Fact] Nao_e_consulta_auditavel()
    // typeof(ObterResumoDaSemana).Should().NotImplement<IConsultaAuditavel>()
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1` → falha de compilação (tipos inexistentes). Esperado.

- [ ] **Step 3: Implementar**

- `AgendaOpcoes.SegundaDe(DateOnly dia)` em `PortasDeAgenda.cs`: `dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7))`.
- Os dois records e os dois métodos da interface, com o `<summary>` da spec (seção 5).
- `EventoRepositorioFalso`: `ContarPorTipoAsync` (início em `[de, ate)`, mesma visibilidade de `ListarAsync`, agrupado
  por tipo) e `ProximoAsync` (primeiro por `InicioEm`, `Id`, com início `>= aPartirDe` e `< AgendaOpcoes.PeriodoMaximoUtc`;
  processo pelo `processos.Itens`, participantes como em `ListarAsync`).
- Manipulador: sem ator → `AcessoNegado` ("Acesso negado."). `agora = relogio.AgoraUtc` uma vez;
  `hoje = DateOnly.FromDateTime(calendario.ParaLocal(agora))`; `segunda = AgendaOpcoes.SegundaDe(hoje)`;
  `fim = calendario.InicioDoDiaEmUtc(segunda.AddDays(7))`; `visivel = ator.EhDiretoria ? null : ator.Id`. Se
  `agora < fim`, chama `ContarPorTipoAsync(agora, fim, visivel)`; senão, dicionário vazio. Depois
  `ProximoAsync(TipoEvento.Audiencia, agora, visivel)`. Tipo ausente no dicionário vale 0.

- [ ] **Step 4: Rodar e ver passar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.UnitTests --filter "FullyQualifiedName~ResumoDaSemanaTests|FullyQualifiedName~RegistroDeManipuladoresTests|FullyQualifiedName~PortaoDoClienteTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

`feat(app): resumo das audiências e reuniões da semana, sem auditoria`

---

### Task 2: Os métodos no `EventoRepositorio`

**Files:**
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/EventoRepositorio.cs`
- Create: `tests/AtividadesJuridicas.IntegrationTests/RelogioDeTeste.cs`
- Modify: `tests/AtividadesJuridicas.IntegrationTests/TesteComBanco.cs`, `AtividadesTests.cs` (tira o `RelogioDeTeste` privado)
- Test: `tests/AtividadesJuridicas.IntegrationTests/ResumoDaSemanaTests.cs`

**Interfaces:**
- Consumes: Task 1 (interface e records).
- Produces:
  - `public sealed class RelogioDeTeste(DateTime agora) : IRelogio { public DateTime AgoraUtc { get; set; } = agora; }`;
  - `protected virtual void ConfigurarServicos(IServiceCollection servicos) { }` em `TesteComBanco`, chamado depois de
    `AddInfrastructure` e antes de `BuildServiceProvider`.

- [ ] **Step 1: Escrever os testes que falham**

`ResumoDaSemanaTests : TesteComBanco` sobrescreve `ConfigurarServicos` e troca o `IRelogio` por um `RelogioDeTeste`
(`servicos.RemoveAll<IRelogio>(); servicos.AddSingleton<IRelogio>(_relogio)`). O `CalendarioDoEscritorio` real lê
esse relógio. Datas no fim de 2090, sempre semanas de segunda a domingo calculadas a partir do relógio. Eventos
criados com `SalvarEvento`, como em `AgendaTests` (integração); a exclusão com `ExcluirEvento`; a retirada de
participante com `SalvarEvento` na edição.

```csharp
[Fact] Conta_so_o_que_comeca_de_agora_ate_o_fim_do_domingo()
    // conta: a que começa exatamente agora; reunião domingo 23:30 SP; evento de 3 dias começando nesta semana (1 vez)
    // não conta: um minuto antes (em andamento), exatamente no fim da semana, segunda seguinte, começou na semana
    // anterior e ainda dura, Prazo, Outro, excluído
[Fact] Limite_do_fuso_segunda_02h30_utc_e_domingo_23h30_em_Sao_Paulo()
    // relógio na segunda 02:00 UTC: Hoje é o domingo; evento na segunda 02:30 UTC conta; segunda 03:30 UTC não
[Fact] Producao_conta_o_que_criou_e_onde_participa_e_diretoria_tudo()
[Fact] Producao_nao_recebe_a_proxima_audiencia_de_outra_pessoa_e_recebe_a_sua()
[Fact] Participacao_retirada_tira_a_proxima_audiencia_de_quem_nao_criou()
[Fact] Diretoria_recebe_a_proxima_audiencia_de_qualquer_pessoa()
[Fact] Proxima_audiencia_traz_local_titulo_participantes_em_ordem_e_processo_vivo()
[Fact] Processo_excluido_vem_nulo_na_proxima_audiencia()
[Fact] Empate_de_inicio_fica_com_o_menor_id()
[Fact] Consulta_nao_gera_registro_de_acesso()
    // contagem de RegistrosAcesso antes e depois é igual
[Fact] Cliente_e_recusado()
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~ResumoDaSemanaTests"`
Expected: FAIL (`NotImplementedException` ou método ausente).

- [ ] **Step 3: Implementar**

- Extraia o filtro de visibilidade de `ListarAsync` num método privado
  `static IQueryable<Evento> VisiveisPara(IQueryable<Evento> consulta, Guid? visivelPara)` e use nos três.
- `ContarPorTipoAsync`: `Where(e => e.InicioEm >= de && e.InicioEm < ate)`, visibilidade,
  `GroupBy(e => e.Tipo).Select(g => new { g.Key, Total = g.Count() })`, para dicionário.
- `ProximoAsync`: `Where(e => e.Tipo == tipo && e.InicioEm >= aPartirDe && e.InicioEm < AgendaOpcoes.PeriodoMaximoUtc)`,
  visibilidade, `OrderBy(InicioEm).ThenBy(Id)`, `Include(Participantes)`, `FirstOrDefaultAsync`. Título do processo
  por `db.Processos` **sem** `IgnoreQueryFilters`; nomes dos usuários com `IgnoreQueryFilters`, ordenados com
  `StringComparer.CurrentCultureIgnoreCase`, nome ausente vira `string.Empty`.

- [ ] **Step 4: Rodar e ver passar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~ResumoDaSemanaTests|FullyQualifiedName~AgendaTests|FullyQualifiedName~AtividadesTests"`
Expected: PASS.

- [ ] **Step 5: Commit**

`feat(infra): contagem por tipo e próxima audiência no repositório de eventos`

---

### Task 3: Tipo no período da Agenda e rótulos

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Agenda/PeriodoDaAgenda.cs`, `RotulosDeAgenda.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/AgendaPuraTests.cs`

**Interfaces:**
- Consumes: `AgendaOpcoes.SegundaDe` (Task 1); `CartaoDeEvento.Sufixo(TipoEvento)`.
- Produces:
  - `PeriodoDaAgenda(VisaoDaAgenda? Visao, DateOnly Data, bool DataNoEndereco, TipoEvento? Tipo = null)`;
  - `static PeriodoDaAgenda Ler(string? visao, string? data, DateOnly hoje, string? tipo = null)`;
  - `static TipoEvento? LerTipo(string? tipo)`;
  - `PeriodoDaAgenda ComTipo(TipoEvento? tipo)`;
  - `static string ConsultaDeOrigem(string? visao, string? data, string? tipo = null)`. `Consulta` escreve
    `visao`, `data`, `tipo`, nessa ordem;
  - `RotulosDeAgenda.SoDoTipo(TipoEvento): string`;
  - `RotulosDeAgenda.DataEHora(FusoDoEscritorio fuso, DateTime utc): string` ("quarta-feira, 16/12/2026 às 10:30");
  - `RotulosDeAgenda.ApoioDaSemana(DateOnly segunda, DateOnly hoje, bool todoOEscritorio): string`.

- [ ] **Step 1: Escrever os testes que falham**

```csharp
[Theory] [InlineData("audiencia", TipoEvento.Audiencia)] [InlineData("reuniao", TipoEvento.Reuniao)]
         [InlineData("prazo", TipoEvento.Prazo)] [InlineData("outro", TipoEvento.Outro)]
Tipo_e_lido_e_escrito_no_endereco(string valor, TipoEvento tipo)
    // Ler(null, null, hoje, valor).Tipo == tipo; .Consulta == $"?tipo={valor}"
[Theory] [InlineData(null)] [InlineData("")] [InlineData("audiência")] [InlineData("1")]
Tipo_desconhecido_vale_todos_e_nao_vai_ao_endereco(string? valor)   // Tipo null; Consulta == ""
[Fact] Tipo_com_maiuscula_vale_todos()                                // "Audiencia" → null
[Fact] Navegacoes_mantem_o_tipo()
    // ComVisao, ComData, Anterior, Proximo, ParaHoje: Endereco termina em "tipo=reuniao";
    // Ler("semana", "2026-12-14", hoje, "reuniao").Consulta == "?visao=semana&data=2026-12-14&tipo=reuniao"
[Fact] Consulta_de_origem_aceita_o_tipo()
    // ConsultaDeOrigem("dia", "2026-12-16", "audiencia") == "?visao=dia&data=2026-12-16&tipo=audiencia";
    // ConsultaDeOrigem(null, null, "xyz") == ""
[Fact] Segunda_da_web_e_da_application_coincidem()
    // 14 dias a partir de 2026-12-14: RotulosDeAgenda.SegundaDe(d) == AgendaOpcoes.SegundaDe(d)
[Fact] So_do_tipo_no_plural()
    // "só audiências", "só reuniões", "só prazos", "só outros eventos"
[Fact] Data_e_hora_da_proxima_audiencia()
    // DataEHora(fuso SP, 2026-12-16 13:30 UTC) == "quarta-feira, 16/12/2026 às 10:30"
[Fact] Apoio_da_semana()
    // (14/12, 16/12, false) == "De agora até domingo, 20/12/2026"
    // (14/12, 16/12, true)  == "Todo o escritório · de agora até domingo, 20/12/2026"
    // (14/12, 20/12, false) == "Hoje, até o fim do dia"
    // (14/12, 20/12, true)  == "Todo o escritório · hoje, até o fim do dia"
```

- [ ] **Step 2: Rodar e ver falhar** (`dotnet build -m:1`: compilação falha). Esperado.

- [ ] **Step 3: Implementar.**
  - `LerTipo`: procura em `Enum.GetValues<TipoEvento>()` o valor cujo `CartaoDeEvento.Sufixo` é igual ao texto, com
    comparação ordinal.
  - `RotulosDeAgenda.SegundaDe` passa a chamar `AgendaOpcoes.SegundaDe`.

- [ ] **Step 4: Rodar e ver passar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~AgendaPuraTests"`
Expected: PASS.

- [ ] **Step 5: Commit** — `feat(web): o tipo do evento no endereço da agenda e os rótulos do resumo da semana`

---

### Task 4: Agenda lê e grava o tipo pelo endereço

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Agenda.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/AgendaInterativaTests.cs`, `AgendaWebTests.cs`

**Interfaces:**
- Consumes: Task 3 (`Ler(..., tipo)`, `ComTipo`, `SoDoTipo`).
- Produces: a Agenda aceita `?tipo=`; o "Novo evento" e os cartões o levam (por `Periodo.Consulta`).

- [ ] **Step 1: Escrever os testes que falham** (em `AgendaInterativaTests`, com `Agenda(endereco, ...)` e
  `Consultas`):

```csharp
[Fact] Tipo_no_endereco_consulta_com_ele_e_marca_o_campo_nas_duas_barras()
    // "/agenda?visao=semana&data=2026-12-14&tipo=audiencia": Consultas.Single().Tipo == Audiencia;
    // os dois <select> de Tipo com value "Audiencia"
[Fact] Tipo_desconhecido_vale_todos_e_nao_aparece_nos_links()
    // "?tipo=xyz": Tipo null; nenhum href da tela contém "tipo="
[Fact] Setas_hoje_e_visoes_mantem_o_tipo()            // Endereco depois de cada clique contém "tipo=reuniao"
[Fact] Cartao_e_novo_evento_levam_o_tipo()            // href do cartão e do "Novo evento" contêm "tipo=reuniao"
[Fact] Filtrar_com_outro_tipo_navega_e_consulta_uma_vez_com_o_participante_junto()
    // muda Tipo e Participante, clica Filtrar: Endereco contém "tipo=prazo"; Consultas.Count aumentou 1;
    // a última tem Tipo == Prazo e ParticipanteId == Pedro
[Fact] Filtrar_so_com_outro_participante_nao_navega()  // Endereco igual; uma consulta nova
[Fact] Troca_de_periodo_nao_regrava_o_campo_tipo_editado()
    // escolhe Prazo sem filtrar, clica a seta: o select continua Prazo; a consulta foi com o tipo do endereço
[Fact] Voltar_do_navegador_regrava_o_campo_tipo_e_consulta_uma_vez()
    // Filtrar para prazo, depois NavigateTo do endereço anterior (com tipo=audiencia): select Audiencia; uma consulta
[Fact] Menu_agenda_volta_o_campo_a_todos()            // NavigateTo("/agenda"): select ""; consulta sem tipo
[Fact] Subtitulo_regioes_e_linha_do_mes_dizem_o_tipo()
    // Subtitulo == "Semana de 14/12 a 20/12/2026 · só audiências"; as duas regiões role=status com o mesmo final;
    // ".aj-barra-superior__periodo strong" == "Dezembro 2026 · só audiências"
[Fact] Trocar_o_tipo_tira_o_recado()
```

Em `AgendaWebTests`, um teste de servidor: `/agenda?tipo=audiencia` pré-renderiza o `select` de Tipo com a opção
Audiência `selected`, e o `Detalhe` do registro de consulta de `ListarEventos` traz o tipo Audiência (no formato que
`DetalheDeConsulta.Serializar` já usa; confira num registro existente antes de escrever a asserção).

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~AgendaInterativaTests|FullyQualifiedName~AgendaWebTests"`
Expected: FAIL nos testes novos.

- [ ] **Step 3: Implementar** (spec, seção 7, "Campo Tipo e endereço")

- `[SupplyParameterFromQuery(Name = "tipo")] public string? TipoDoEndereco`, passado a `PeriodoDaAgenda.Ler`.
- Campo `TipoEvento? _tipoLido` e `bool _tipoJaLido`. Em `OnParametersSetAsync`: se `!_tipoJaLido` ou
  `periodo.Tipo != _tipoLido`, então `_filtro.Tipo = periodo.Tipo`, e o tipo lido é gravado.
- O `Pedido` usa `Periodo.Tipo`. `FiltroAplicado` fica só com o participante.
- `FiltrarAsync`: grava o participante aplicado, `_recado = null`, `_focarTituloDoDia = false`. Se
  `_filtro.Tipo != Periodo.Tipo`, chama `IrPara(Periodo.ComTipo(_filtro.Tipo))` e não consulta; senão,
  `ConsultarAsync()`.
- `Voltar`/`AlternarFiltros`/`FecharFiltros`: o tipo volta a `Periodo.Tipo`.
- O subtítulo e o `SubtituloDoMobile` acrescentam `" · " + RotulosDeAgenda.SoDoTipo(t)` quando há tipo. A linha do
  mês do mobile faz o mesmo.

- [ ] **Step 4: Rodar e ver passar** (o mesmo comando). Expected: PASS, inclusive os testes antigos da Agenda.

- [ ] **Step 5: Commit** — `feat(web): a agenda lê o tipo do endereço e diz quando está filtrada`

---

### Task 5: Ficha e formulário do evento levam o tipo

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/EventoFicha.razor`, `EventoFormulario.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/EventoFichaWebTests.cs`, `EventoFichaInterativaTests.cs`,
  `EventoFormularioWebTests.cs`, `EventoFormularioInterativoTests.cs`

**Interfaces:**
- Consumes: Task 3 (`ConsultaDeOrigem(visao, data, tipo)`, `LerTipo`).

- [ ] **Step 1: Escrever os testes que falham**

```csharp
// EventoFichaInterativaTests
[Fact] Voltar_e_editar_levam_o_tipo()        // "/agenda/{id}?visao=semana&data=2026-12-14&tipo=audiencia"
[Fact] Excluir_volta_a_agenda_com_o_tipo()   // depois de confirmar: Endereco termina em "...&tipo=audiencia"
// EventoFormularioInterativoTests
[Fact] Evento_novo_com_tipo_no_endereco_abre_com_o_tipo_escolhido()
    // "/agenda/novo?tipo=audiencia": select do desktop = Audiencia; radio "Audiência" checked nos ladrilhos
[Fact] Evento_novo_sem_tipo_continua_reuniao()
[Fact] Edicao_com_tipo_no_endereco_mostra_o_tipo_do_evento()   // evento Reunião aberto com ?tipo=audiencia
[Fact] Cancelar_leva_o_tipo()
[Fact] Depois_de_salvar_o_evento_novo_a_agenda_abre_sem_o_tipo()   // Endereco não contém "tipo="
```

Nos `*WebTests`, um caso de servidor para a ficha (`href` do "Voltar" com `tipo=`) e outro para o formulário novo
(`<option value="Audiencia" selected>`).

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~EventoFicha|FullyQualifiedName~EventoFormulario"`
Expected: FAIL nos novos.

- [ ] **Step 3: Implementar**

- As duas páginas: `[SupplyParameterFromQuery(Name = "tipo")]`, repassado a `ConsultaDeOrigem`.
- Formulário novo (o `new Formulario { Data = Hoje(), Hora = … }`): acrescentar
  `Tipo = PeriodoDaAgenda.LerTipo(TipoDeOrigem) ?? TipoEvento.Reuniao`.
- A volta depois de salvar o novo continua com `PeriodoDaAgenda.Ler(VisaoDeOrigem, DataDeOrigem, Hoje())`, sem tipo.

- [ ] **Step 4: Rodar e ver passar** (o mesmo comando). Expected: PASS.

- [ ] **Step 5: Commit** — `feat(web): a ficha e o formulário do evento levam o tipo da agenda, e o novo já vem com ele`

---

### Task 6: O bloco `AudienciasDaSemana`

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Inicio/AudienciasDaSemana.razor`
- Modify: `src/AtividadesJuridicas.Web/Components/_Imports.razor` (`@using AtividadesJuridicas.Web.Components.Inicio`,
  se ainda não houver)
- Test: `tests/AtividadesJuridicas.IntegrationTests/AudienciasDaSemanaTests.cs` (bUnit, `: TelaInterativa`)

**Interfaces:**
- Consumes: `ObterResumoDaSemana` (Task 1); `RotulosDeAgenda.ApoioDaSemana`, `DataEHora`, `Participantes`-equivalente
  (Task 3); `FusoDoEscritorio`; `EstadoDaLista`.
- Produces: `<AudienciasDaSemana Ator="UsuarioAutenticado" AoPerderAcesso="EventCallback" />`.

- [ ] **Step 1: Escrever os testes que falham**

Com `Despachante.Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(…)` e um `ResumoDaSemana` montado
(segunda 14/12/2026, hoje 16/12/2026):

```csharp
[Fact] Mostra_titulo_apoio_e_os_dois_numeros_com_atalhos()
    // h2 "Audiências e reuniões da semana"; "Abrir agenda" href "/agenda?visao=semana&data=2026-12-14";
    // linha Audiências: href "/agenda?visao=semana&data=2026-12-14&tipo=audiencia", strong "3",
    //   .aj-so-leitor ", ainda nesta semana, abrir na agenda"; linha Reuniões com tipo=reuniao
[Fact] Atalhos_levam_a_segunda_contada_e_nao_a_de_hoje()
    // ResumoDaSemana com Segunda 2026-12-07 (bloco aberto antes da virada): hrefs com data=2026-12-07
[Fact] Zero_continua_link()
[Fact] Apoio_do_domingo_e_da_diretoria()
    // Hoje = 20/12 → "Hoje, até o fim do dia"; Ator Diretoria → começa com "Todo o escritório · "; Produção sem
[Fact] Proxima_audiencia_com_todas_as_linhas()
    // "quarta-feira, 16/12/2026 às 10:30"; título como <a href="/agenda/{id}?visao=semana&data=2026-12-14">;
    // processo; local; "Ana Souza, Bruno Lima"
[Fact] Proxima_audiencia_sem_processo_local_nem_participantes_nao_mostra_essas_linhas()
[Fact] Sem_proxima_mostra_nenhuma_audiencia_marcada()
[Fact] Falha_esperada_mostra_tentar_de_novo_e_consulta_de_novo()
    // Resultado.Falha(TipoErro.Validacao, "x"): aviso com "x"; clicar "Tentar de novo" → 2 consultas
[Fact] Acesso_negado_chama_ao_perder_acesso()
[Fact] Carregando_nao_e_anunciado()
    // RespondeDepois com Task pendente: "Carregando…" presente e sem role="status"
```

- [ ] **Step 2: Rodar e ver falhar** (`dotnet build -m:1`: componente inexistente). Esperado.

- [ ] **Step 3: Implementar** com as classes da spec, seção 6, "O bloco". O componente consulta em
  `OnInitializedAsync`.
  - Para os participantes, use a regra de `RotulosDeAgenda.Participantes`: extraia uma sobrecarga que recebe
    `IReadOnlyList<string>` e faça a atual chamá-la.
  - A data do link da ficha é `RotulosDeAgenda.SegundaDe` da data local da audiência, em `yyyy-MM-dd`.

- [ ] **Step 4: Rodar e ver passar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~AudienciasDaSemanaTests"`
Expected: PASS.

- [ ] **Step 5: Commit** — `feat(web): bloco de audiências e reuniões da semana`

---

### Task 7: A tela inicial com os blocos

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Home.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/InicioWebTests.cs`, `InicioInterativoTests.cs` (novo, bUnit)

**Interfaces:**
- Consumes: Task 6.
- Produces: a `Home` em blocos empilhados (spec, seção 6, "Contrato comum dos blocos"). Se a #11 ou a #12 já
  tiverem entrado, encaixe o bloco na ordem combinada em vez de remontar.

- [ ] **Step 1: Escrever os testes que falham**

```csharp
// InicioWebTests (servidor real; nada que dependa do dia)
Inicio_da_equipe_tem_o_cabecalho_os_atalhos_e_a_barra_superior_da_tela   // ajustar: sem "Agenda da semana";
    // com h2 "Audiências e reuniões da semana", "Abrir agenda", hrefs com "tipo=audiencia" e "tipo=reuniao"
[Fact] Inicio_do_cliente_nao_tem_o_bloco_da_semana()
// InicioInterativoTests
[Fact] Excecao_no_bloco_mostra_o_aviso_e_mantem_a_tela()
    // Responde<ObterResumoDaSemana,...>(_ => throw new InvalidOperationException()):
    // "Não foi possível carregar as audiências e reuniões da semana." + "Tentar de novo"; o h1 "Início" continua
[Fact] Tentar_de_novo_remonta_o_bloco()   // segunda resposta OK: os números aparecem
[Fact] Perder_o_acesso_no_bloco_encerra_a_tela()   // AcessoNegado → "Seu acesso foi encerrado. Entre novamente."
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet build -m:1`, depois `dotnet test --no-build tests/AtividadesJuridicas.IntegrationTests --filter "FullyQualifiedName~Inicio"`
Expected: FAIL nos novos e no ajustado.

- [ ] **Step 3: Implementar.** Para a equipe:
  - o cartão "Minhas atividades" fica (até a #12) e "Agenda da semana" sai;
  - o bloco entra num `<ErrorBoundary @ref="_erroDaSemana">`, com `ErrorContent` de `Aviso` de erro e o botão
    "Tentar de novo", que chama `_erroDaSemana.Recover()`;
  - `AoPerderAcesso` põe `_ator = null`.

- [ ] **Step 4: Rodar e ver passar** (o mesmo comando). Expected: PASS.

- [ ] **Step 5: Commit** — `feat(web): a tela inicial da equipe troca o cartão da agenda pelo bloco da semana`

---

### Task 8: Emendas, suíte inteira e conferência no navegador

**Files:**
- Modify: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`,
  `docs/superpowers/specs/2026-10-10-migracao-para-o-design-system-design.md`,
  `docs/superpowers/plans/2026-10-15-fase-9f-agenda.md`

- [ ] **Step 1: Aplicar as três emendas** com o texto da spec, seção 9.

- [ ] **Step 2: Rodar tudo**

Run: `dotnet build -m:1`, depois `dotnet test --no-build`
Expected: todos passam.

- [ ] **Step 3: Conferência no navegador** (ambiente descartável, como na memória do projeto; clique por coordenada)
  - O bloco a 1440, 834 e 390px, com dados de verdade.
  - Um evento de título com 200 caracteres e seis participantes: quebra de linha dentro do painel, sem rolagem
    horizontal.
  - A Agenda aberta pelos atalhos nas três larguras.
  - A linha do mês a 390px com "Fevereiro 2026 · só audiências" ao lado das setas. Se quebrar a linha das setas,
    anotar na spec como pré-requisito do design system (seção 7) e seguir.
  - O nome acessível da linha "Audiências" no leitor de tela do Chrome.

- [ ] **Step 4: Commit** — `docs: emendas da #13 (auditoria dos blocos do início, cartão da agenda, tipo no endereço)`
