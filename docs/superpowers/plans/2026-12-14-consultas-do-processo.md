# Consultas e atualizações do processo: Plano de Implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A equipe registra, na ficha do processo, as consultas processuais semanais (data e hora, movimentação, andamento), corrige-as guardando as versões anteriores à vista, e a lista de processos mostra a última consulta e filtra os ativos sem consulta nos últimos 7 dias.

**Architecture:** Agregado novo `ProcessoConsulta`, fora de `Processo`, com as versões anteriores em `ProcessoConsultaVersao` (somente inserção). Quatro casos de uso novos em `Application/Cadastros`, e `ListarProcessos` ganha a coluna e o filtro. A porta `ICalendarioDoEscritorio` ganha `ParaLocal` e `InicioDoDiaEmUtc`, os mesmos nomes da issue #8. Na Web, um componente com estado, `ConsultasDoProcesso.razor`, entra uma vez só na ficha reestruturada.

**Tech Stack:** .NET 10, Blazor Interactive Server, EF Core 10 + Npgsql, PostgreSQL 17, xUnit 2.9, FluentAssertions 7.2, bUnit, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-14-consultas-do-processo-design.md`. Ler inteira antes de começar: mensagens, rótulos e regras de tela estão lá e não se repetem aqui.

## Decisões deste plano

- **Função comum de fuso:** `Application/Comum/ConversaoDeFuso.cs` (estática), com `ParaLocal(TimeZoneInfo, DateTime utc)` e `InicioDoDiaEmUtc(TimeZoneInfo, DateOnly)`. O corpo de `InicioDoDiaEmUtc` sai de `FusoDoEscritorio` sem mudança. `CalendarioDoEscritorio` (Infrastructure) e `FusoDoEscritorio` (Web) delegam a ela. Se a #8 já tiver entrado no main com outro lugar para essa função, use o dela e mantenha os nomes da porta.
- **O repositório de processos não conhece fuso:** o manipulador de `ListarProcessos` calcula o instante de corte e o passa em `FiltroDeProcessos.SemConsultaDesdeUtc`. Nulo quer dizer filtro desligado.
- **`ProcessoResumo.UltimaConsultaEm`** entra como último parâmetro, com padrão `null`, para não quebrar quem constrói o record.
- **`PodeCorrigir`** é preenchido pelo manipulador (o repositório devolve `false`), porque depende do ator.
- **Mensagens da Application** ficam em constantes de `ConsultasDoProcessoOpcoes`. As do domínio ficam em literais no próprio `ProcessoConsulta`, como nas outras entidades.

## Estado de partida

- Branch `worktree-agent-a29c3dab19e572b31`, a partir de `50d75b5` (main), com a spec commitada.
- Git só pelo PowerShell: no Bash, `git` não está no PATH. Todo commit termina com
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Build e testes: `dotnet build -m:1`, depois `dotnet test --no-build`, um comando por vez (a máquina reinicia sob
  carga). A suíte de integração inteira leva de 15 a 35 minutos: durante as tarefas, filtre; rode a suíte inteira só
  na Tarefa 9, em segundo plano, com `--logger "trx;LogFileName=consultas.trx"`.
- **Moldes:**
  - `AtividadeComentario` / `ComentarAtividade` / `ListarComentariosDaAtividade` / `ComentarioRepositorio` /
    `AtividadeComentarioConfiguracao`;
  - `AtividadeHistoricoStatus`;
  - `SalvarEvento` (linhas 40-51, versão no manipulador);
  - `AcessoAAtividade.RegistrarNegadoAsync`;
  - `ComentariosDaAtividade.razor` e `ComentariosDaAtividadeInterativosTests`;
  - `AtividadeFicha.razor` (linhas 75-112);
  - `EventoFormulario.razor` (data e hora separadas, `Fuso.ParaUtc`).
- **Testes unitários:** `Falsos.cs` e `Cenario` (`CalendarioFixo`, `RelogioFixo`, `AuditoriaFalsa`, `Como(usuario)`).
- **Testes de integração:** `TesteComBanco` / `ExecutarAsync`, `TelaInterativa` / `Despachante.Responde<…>` /
  `Desenhar<…>`, e `PropriedadesAuditadasTests`.

## Global Constraints

- Textos exatos da spec: seção 3 (domínio), seção 4.3 (Application), seções 5.1 e 5.2 (tela). Nada de redação nova.
- Não há exclusão de consulta em nenhuma camada.
- Nenhuma requisição nova é marcada como aberta ao cliente.
- Registrar ou corrigir nunca carrega nem grava `Processo`.
- `ConsultadaEm` é truncado ao minuto no domínio. O texto vai até 4.000 caracteres (`ProcessoConsulta.TamanhoMaximoTexto = 4000`). O ano mínimo é 2000.
- O filtro "Sem consulta nos últimos 7 dias" usa o corte `InicioDoDiaEmUtc(Hoje.AddDays(-6))` e traz só `StatusProcesso.Ativo`. A ordem é: nunca consultados, depois `UltimaConsultaEm` crescente, depois título e Id.
- Na lista da ficha: `ConsultasDoProcessoOpcoes.Primeiras = 10`. A ordem é `ConsultadaEm` desc, `RegistradaEm` desc, `Id` desc.
- Tabelas `processos_consultas` e `processos_consultas_versoes`; FKs sem cascata (spec, seção 6).
- Classes `aj-*` do design system; nada de estilo inline (`TelasNoDesignSystemTests` e `ComponentesCssTests` vigiam).

## Review Focus

1. **Consulta registrada perto da meia-noite** (ex.: 23h50 locais do sétimo dia anterior, já 02h50 UTC do dia seguinte): a janela é do fuso do escritório, então esse processo **entra** no filtro. Teste de integração na Tarefa 5, e de aplicação na Tarefa 4 para o dia da consulta.
2. **Correção que só muda espaços** no início ou no fim do texto, ou os segundos da hora: não é mudança. Devolve `false` e não cria versão. Teste de domínio na Tarefa 2.
3. **Duas pessoas corrigem a mesma consulta a partir da mesma tela:** a segunda recebe `Conflito`, e o texto dela continua no formulário. "Salvar por cima" grava com a versão nova, e as duas versões ficam no histórico. Teste de aplicação na Tarefa 4 e de tela na Tarefa 6.
4. **Autor da consulta excluído logicamente ou inativado:** o nome continua aparecendo (lido com `IgnoreQueryFilters`), e a Diretoria ainda corrige. Teste de integração na Tarefa 3.
5. **Filtro ligado com a situação "Suspenso" vinda da tela ou de uma requisição forjada:** a situação pedida é ignorada e só vêm ativos. Teste unitário na Tarefa 5.

---

### Task 1: Fuso do escritório na Application

**Files:**
- Create: `src/AtividadesJuridicas.Application/Comum/ConversaoDeFuso.cs`
- Modify: `src/AtividadesJuridicas.Application/Comum/Portas.cs:21-25` (`ICalendarioDoEscritorio`)
- Modify: `src/AtividadesJuridicas.Infrastructure/Comum/CalendarioDoEscritorio.cs`
- Modify: `src/AtividadesJuridicas.Web/Infra/FusoDoEscritorio.cs:11-31` (delegar)
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`CalendarioFixo`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/CalendarioDoEscritorioTests.cs` (novo)

**Interfaces:**
- Produces:
  - `ICalendarioDoEscritorio.ParaLocal(DateTime utc) : DateTime`, que devolve um `DateTime` com `Kind` `Unspecified`;
  - `ICalendarioDoEscritorio.InicioDoDiaEmUtc(DateOnly dia) : DateTime`, que devolve um `DateTime` com `Kind` `Utc`;
  - `CalendarioFixo` ganha `TimeZoneInfo Fuso { get; set; }`, com `America/Sao_Paulo` como padrão, e implementa os dois membros por `ConversaoDeFuso`.

- [ ] **Step 1: Testes que falham.** Em `CalendarioDoEscritorioTests`, com
  `new CalendarioDoEscritorio(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"), relogio)`:
  - `ParaLocal_converte_utc_para_o_horario_do_escritorio`: 2026-10-06 15:00 UTC dá 12:00.
  - `InicioDoDiaEmUtc_e_a_meia_noite_local_em_utc`: 2026-10-06 dá 2026-10-06 03:00 UTC.
  - `InicioDoDiaEmUtc_coincide_com_o_FusoDoEscritorio`: para os dias já usados em `FusoDoEscritorioTests` (inclusive
    os de horário de verão, se houver), o calendário e `new FusoDoEscritorio("America/Sao_Paulo")` devolvem o mesmo
    instante.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` falha: os membros não existem.
- [ ] **Step 3: Implementar.**
  - `ConversaoDeFuso`, com o corpo de `InicioDoDiaEmUtc` movido de `FusoDoEscritorio`.
  - Os dois membros da porta, em `CalendarioDoEscritorio` e em `CalendarioFixo`.
  - `FusoDoEscritorio.ParaLocal` e `FusoDoEscritorio.InicioDoDiaEmUtc` passam a chamar `ConversaoDeFuso`.
- [ ] **Step 4: Rodar e ver passar.**
  1. `dotnet build -m:1`.
  2. `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~CalendarioDoEscritorioTests|FullyQualifiedName~FusoDoEscritorioTests"`.
  3. `dotnet test tests/AtividadesJuridicas.UnitTests --no-build`.
- [ ] **Step 5: Commit.** `feat(app): o fuso do escritório chega à Application pela porta do calendário`

### Task 2: Domínio `ProcessoConsulta`

**Files:**
- Create: `src/AtividadesJuridicas.Domain/Cadastros/ProcessoConsulta.cs`
- Create: `src/AtividadesJuridicas.Domain/Cadastros/ProcessoConsultaVersao.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/ProcessoConsultaTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public sealed class ProcessoConsulta : Entidade
  {
      public const int TamanhoMaximoTexto = 4000;
      public const int AnoMinimo = 2000;
      public Guid ProcessoId { get; }  public Guid AutorId { get; }  public DateTime RegistradaEm { get; }
      public DateTime ConsultadaEm { get; }  public DateOnly? UltimaMovimentacaoEm { get; }  public string Texto { get; }
      public int NumeroDaVersao { get; }  public Guid VersaoEscritaPor { get; }  public DateTime VersaoEscritaEm { get; }
      [NaoAuditar] public uint Versao { get; }
      public IReadOnlyCollection<ProcessoConsultaVersao> VersoesAnteriores { get; } // campo _versoesAnteriores
      public static ProcessoConsulta Registrar(Guid processoId, Guid autorId, DateTime consultadaEmUtc,
          DateOnly? ultimaMovimentacaoEm, DateOnly diaDaConsulta, string texto, DateTime agoraUtc);
      public bool Corrigir(Guid escritorId, DateTime consultadaEmUtc, DateOnly? ultimaMovimentacaoEm,
          DateOnly diaDaConsulta, string texto, DateTime agoraUtc);
  }
  public sealed class ProcessoConsultaVersao : Entidade
  {
      // construtor internal; propriedades com private set
      public Guid ConsultaId; public int Numero; public DateTime ConsultadaEm; public DateOnly? UltimaMovimentacaoEm;
      public string Texto; public Guid EscritaPor; public DateTime EscritaEm;
  }
  ```
  Os setters são privados.

- [ ] **Step 1: Testes que falham** (`ProcessoConsultaTests`), com `agora = 2026-12-14 15:00 UTC` e
  `dia = 2026-12-14`:
  - `Registrar_guarda_os_dados_e_comeca_na_versao_1`: `NumeroDaVersao` 1, `VersaoEscritaPor == AutorId`,
    `VersaoEscritaEm == RegistradaEm == agora`, texto aparado, sem versões anteriores.
  - `Registrar_trunca_a_consulta_ao_minuto`: 14:37:42.123 vira 14:37:00.
  - `Registrar_recusa_texto_vazio` (`""` e `"   "`): "Escreva o andamento encontrado.".
  - `Registrar_aceita_4000_e_recusa_4001_caracteres`: "O andamento deve ter até 4.000 caracteres.".
  - `Registrar_recusa_consulta_futura`: `agora + 1 min` dá "A data da consulta não pode estar no futuro."; `agora`
    passa.
  - `Registrar_recusa_consulta_anterior_a_2000`: 1999-12-31 23:59 UTC dá "A data da consulta deve ser a partir do ano
    2000.".
  - `Registrar_recusa_movimentacao_posterior_ao_dia_da_consulta`: `dia + 1` dá "A última movimentação não pode ser
    posterior à data da consulta."; `dia` passa.
  - `Registrar_recusa_movimentacao_anterior_a_2000`: "A data da última movimentação deve ser a partir do ano 2000.".
  - `Registrar_exige_utc`: `Kind` `Local` em qualquer das datas dá `ArgumentException`.
  - `Corrigir_sem_mudanca_devolve_false_e_nao_cria_versao`: mesmo texto com espaços a mais e mesma hora com segundos
    diferentes. `NumeroDaVersao` continua 1.
  - `Corrigir_guarda_a_versao_anterior_e_carimba_quem_corrigiu`: a versão 1 copiada tem os valores, o
    `EscritaPor` (o autor) e o `EscritaEm` originais; a consulta fica com `NumeroDaVersao` 2, `VersaoEscritaPor` do
    corretor e `VersaoEscritaEm` igual a `agora`. `AutorId` e `RegistradaEm` não mudam.
  - `Duas_correcoes_guardam_as_versoes_1_e_2`.
  - `Corrigir_invalido_nao_altera_nada`: texto vazio na correção lança a exceção, e os campos e as versões ficam
    como estavam.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` falha: os tipos não existem.
- [ ] **Step 3: Implementar.** A validação é comum a `Registrar` e `Corrigir`. Em `Corrigir`, valide tudo antes de
  mudar qualquer campo. A comparação de "nada mudou" usa o texto já aparado e a hora já truncada.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter FullyQualifiedName~ProcessoConsultaTests`.
- [ ] **Step 5: Commit.** `feat(domain): consulta do processo, com correção que guarda a versão anterior`

### Task 3: Persistência das consultas

**Files:**
- Create: `src/AtividadesJuridicas.Application/Cadastros/PortasDeConsultasDoProcesso.cs` (porta e DTOs)
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Configuracoes/ProcessoConsultaConfiguracao.cs` (as duas entidades)
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/ProcessoConsultaRepositorio.cs`
- Create: migration `ConsultasDoProcesso`, com `dotnet ef migrations add ConsultasDoProcesso --project src/AtividadesJuridicas.Infrastructure --startup-project src/AtividadesJuridicas.Infrastructure --output-dir Persistencia/Migrations`
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Interceptores/AuditoriaInterceptor.cs:65-73` (`GarantirSomenteInsercao`)
- Modify: `src/AtividadesJuridicas.Infrastructure/DependencyInjection.cs` (registro do repositório)
- Modify: `tests/AtividadesJuridicas.IntegrationTests/PropriedadesAuditadasTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ConsultasDoProcessoPersistenciaTests.cs`

**Interfaces:**
- Consumes: Task 2.
- Produces (em `PortasDeConsultasDoProcesso.cs`):
  ```csharp
  public static class ConsultasDoProcessoOpcoes
  {
      public const int Primeiras = 10;
      public const string NaoEncontrada = "Consulta não encontrada.";
      public const string Alterada = "Esta consulta foi corrigida por outra pessoa. Confira a versão atual.";
      public const string SoAutorOuDiretoria = "Só quem registrou a consulta e a Diretoria podem corrigi-la.";
      public const string ForaDeUtc = "A data da consulta deve estar em UTC.";
  }
  public sealed record ConsultaDoProcessoDetalhe(Guid Id, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm,
      string Texto, Guid AutorId, string? AutorNome, DateTime RegistradaEm, int NumeroDaVersao,
      string? VersaoEscritaPorNome, DateTime VersaoEscritaEm, bool PodeCorrigir);
  public sealed record ListaDeConsultasDoProcesso(IReadOnlyList<ConsultaDoProcessoDetalhe> Itens, int Total);
  public sealed record VersaoDaConsultaDetalhe(int Numero, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm,
      string Texto, string? EscritaPorNome, DateTime EscritaEm);
  public interface IProcessoConsultaRepositorio
  {
      void Adicionar(ProcessoConsulta consulta);
      Task<ProcessoConsulta?> ObterPorIdAsync(Guid id, CancellationToken ct);          // sem as versões
      Task<ListaDeConsultasDoProcesso> ListarDoProcessoAsync(Guid processoId, int? limite, CancellationToken ct); // PodeCorrigir = false
      Task<IReadOnlyList<VersaoDaConsultaDetalhe>> ListarVersoesAsync(Guid consultaId, CancellationToken ct); // Numero desc
  }
  ```

- [ ] **Step 1: Testes que falham.**
  - `PropriedadesAuditadasTests`: as duas entradas com as listas da spec, seção 7.
  - Em `ConsultasDoProcessoPersistenciaTests` (`TesteComBanco`, gravando por `AppDbContext` e pelo repositório):
    - `Lista_em_ordem_com_desempate_e_limite`: 12 consultas, duas com o mesmo `ConsultadaEm` e `RegistradaEm`
      diferentes. A ordem é a da spec; `limite: 10` traz 10 e `Total` 12; `null` traz as 12.
    - `Lista_traz_os_nomes_mesmo_de_usuario_excluido`: autor excluído logicamente continua com o nome; o
      `VersaoEscritaPorNome` vem do corretor.
    - `Versoes_vem_da_mais_nova_para_a_mais_antiga`: duas correções. Versões 2 e 1, com os nomes de quem escreveu.
    - `Versao_anterior_nao_pode_ser_alterada_nem_excluida`: alterar ou remover uma `ProcessoConsultaVersao` pelo
      contexto e salvar lança `InvalidOperationException`.
    - `Correcao_concorrente_e_recusada_pelo_xmin`: dois contextos leem a mesma consulta; os dois corrigem; a segunda
      gravação lança a exceção de concorrência do projeto (`ExcecaoDeConcorrencia`, via `IUnidadeDeTrabalho`).
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` falha: falta a porta.
- [ ] **Step 3: Implementar.**
  - Configuração no molde de `AtividadeComentarioConfiguracao`: sem navegação a partir de `Processo`. A navegação
    `VersoesAnteriores` usa o campo `_versoesAnteriores`. `Versao` como `xmin`, igual a `ProcessoConfiguracao`.
    Índices, FKs e nomes como na spec, seção 6.
  - `GarantirSomenteInsercao` passa a incluir `ProcessoConsultaVersao`.
  - Repositório no molde de `ComentarioRepositorio`, com os nomes lidos por `IgnoreQueryFilters`.
  - Gerar a migração e conferir que ela só cria as duas tabelas, as FKs e os índices.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~PropriedadesAuditadasTests|FullyQualifiedName~ConsultasDoProcessoPersistenciaTests|FullyQualifiedName~PersistenciaTests"`.
- [ ] **Step 5: Commit.** `feat(infra): persistência das consultas do processo e das versões anteriores`

### Task 4: Casos de uso das consultas

**Files:**
- Create: `src/AtividadesJuridicas.Application/Cadastros/RegistrarConsultaDoProcesso.cs`
- Create: `src/AtividadesJuridicas.Application/Cadastros/CorrigirConsultaDoProcesso.cs`
- Create: `src/AtividadesJuridicas.Application/Cadastros/ListarConsultasDoProcesso.cs`
- Create: `src/AtividadesJuridicas.Application/Cadastros/ListarVersoesDaConsulta.cs`
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`ProcessoConsultaRepositorioFalso`, `Cenario.Consultas`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/ConsultasDoProcessoTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ConsultasDoProcessoTests.cs`

**Interfaces:**
- Consumes: Tasks 1 a 3.
- Produces:
  ```csharp
  public sealed record RegistrarConsultaDoProcesso(Guid ProcessoId, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm, string Texto)
      : IRequisicao<Resultado<Guid>>;
  public sealed record CorrigirConsultaDoProcesso(Guid ConsultaId, int NumeroDaVersaoVista, DateTime ConsultadaEm,
      DateOnly? UltimaMovimentacaoEm, string Texto) : IRequisicao<Resultado<bool>>;   // true = houve mudança
  public sealed record ListarConsultasDoProcesso(Guid ProcessoId, bool Todas = false)
      : IRequisicao<Resultado<ListaDeConsultasDoProcesso>>, IConsultaAuditavel;  // "ProcessoConsulta", Listou, Detalhe { ProcessoId, Todas }
  public sealed record ListarVersoesDaConsulta(Guid ConsultaId)
      : IRequisicao<Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>>, IConsultaAuditavel; // "ProcessoConsultaVersao", Listou, Detalhe { ConsultaId }
  ```
  `RecursoId` fica nulo nas duas leituras.

- [ ] **Step 1: Testes unitários que falham** (`ConsultasDoProcessoTests`, com `Cenario`, `CalendarioFixo` e
  `RelogioFixo` em 2026-12-14 15:00 UTC):
  - `Diretoria_e_Producao_registram`: o Id volta, e a consulta tem o autor e `RegistradaEm` iguais a
    `Relogio.AgoraUtc`.
  - `Dia_da_consulta_vem_do_fuso_do_escritorio`: consulta às 2026-12-15 01:30 UTC (22:30 do dia 14 em São Paulo) com
    movimentação no dia 14 passa; com movimentação no dia 15, é recusada com a mensagem do domínio.
  - `Usuario_de_cliente_e_sem_ator_sao_recusados`: `AcessoNegado` nas quatro requisições.
  - `Processo_inexistente`: "Processo não encontrado.". `Consulta_inexistente`: `ConsultasDoProcessoOpcoes.NaoEncontrada`.
  - `Consulta_fora_de_utc`: `Validacao`, `ForaDeUtc`.
  - `Autor_da_Producao_corrige_a_sua` e `Diretoria_corrige_a_de_outro`.
  - `Producao_nao_corrige_a_de_outro`: `Validacao`, `SoAutorOuDiretoria`, nada gravado, e
    `Auditoria.Eventos` com `acesso_negado` no recurso `ProcessoConsulta`, com o Id da consulta e
    `resposta = "validacao"`.
  - `Versao_vista_diferente_e_conflito`: `Conflito`, `Alterada`, nada gravado.
  - `Correcao_sem_mudanca_devolve_false`.
  - `Lista_marca_PodeCorrigir_por_ator`: a Produção vê `true` só nas suas; a Diretoria, em todas.
  - `Lista_corta_em_10_sem_Todas`.
  - `Leituras_registram_o_acesso`: os `Acessos` com `TipoRecurso`, `Acao`, `RecursoId` nulo e o `Detalhe` da spec.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` falha: as requisições não existem.
- [ ] **Step 3: Implementar** os quatro manipuladores e o repositório falso.
  - **Ordem das conferências de `Corrigir`:** a da spec, seção 4.3.
  - **Evento negado:** como em `AcessoAAtividade.RegistrarNegadoAsync`, com
    `new { requisicao = nameof(CorrigirConsultaDoProcesso), resposta = "validacao" }`.
  - **Gravação concorrente:** `ExcecaoDeConcorrencia` responde `Conflito`, `Alterada`.
- [ ] **Step 4: Testes de integração que falham** (`ConsultasDoProcessoTests`, `TesteComBanco`, por `ExecutarAsync`):
  - `Registrar_e_corrigir_nao_tocam_no_processo`: depois de registrar e de corrigir, a situação, `AtualizadoEm`,
    `AtualizadoPor` e `Versao` (`xmin`) do processo são os de antes.
  - `Trilha_de_registrar_e_de_corrigir`: `RegistroAuditoria` com a criação da `ProcessoConsulta`; depois da correção,
    a alteração dela (com `Texto` de/para) e a criação da `ProcessoConsultaVersao`.
  - `Producao_corrigindo_consulta_alheia_registra_acesso_negado`: o evento está gravado e a consulta não mudou.
  - `Salvar_por_cima_depois_do_conflito_guarda_as_duas_versoes`: A e B leem a versão 1. A corrige e passa. B recebe
    `Conflito`, reenvia com `NumeroDaVersaoVista = 2` e passa. Ficam as versões 1 e 2 e a vigente 3.
- [ ] **Step 5: Rodar e ver passar.**
  1. `dotnet build -m:1`.
  2. `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~ConsultasDoProcessoTests|FullyQualifiedName~RegistroDeManipuladoresTests|FullyQualifiedName~PortaoDoClienteTests"`.
  3. `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter FullyQualifiedName~ConsultasDoProcessoTests`.
- [ ] **Step 6: Commit.** `feat(app): registrar, corrigir e listar as consultas do processo, com as versões anteriores`

### Task 5: Última consulta e filtro na lista de processos (Application e Infrastructure)

**Files:**
- Modify: `src/AtividadesJuridicas.Application/Cadastros/PortasDeProcessos.cs` (`FiltroDeProcessos`, `ProcessoResumo`)
- Modify: `src/AtividadesJuridicas.Application/Cadastros/ListarProcessos.cs`
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/ProcessoRepositorio.cs:16-62`
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`ProcessoRepositorioFalso`, que lê `Cenario.Consultas`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/ProcessosTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ProcessosTests.cs`

**Interfaces:**
- Consumes: Tasks 1 e 3.
- Produces:
  ```csharp
  public sealed record FiltroDeProcessos(string? Busca = null, Guid? ClienteId = null, StatusProcesso? Status = null,
      DateTime? SemConsultaDesdeUtc = null);
  public sealed record ProcessoResumo(Guid Id, string? NumeroCnj, string Titulo, string AreaNome, StatusProcesso Status,
      IReadOnlyList<string> Clientes, string? ParteContraria, DateTime? UltimaConsultaEm = null);
  public sealed record ListarProcessos(string? Busca = null, Guid? ClienteId = null, StatusProcesso? Status = null,
      int Pagina = 1, bool SemConsultaRecente = false) : …;  // Detalhe inclui SemConsultaRecente
  ```

- [ ] **Step 1: Testes unitários que falham** (em `ProcessosTests`, `CalendarioFixo.Hoje = 2026-12-14`):
  - `Sem_consulta_recente_passa_o_corte_do_dia_hoje_menos_6`: o filtro que chega ao repositório falso tem
    `SemConsultaDesdeUtc == InicioDoDiaEmUtc(2026-12-08)`.
  - `Sem_consulta_recente_ignora_a_situacao_pedida`: pedido com `Status = Suspenso` traz só ativos.
  - `Detalhe_inclui_o_filtro`.
- [ ] **Step 2: Testes de integração que falham** (em `ProcessosTests`). `TesteComBanco` não fixa o relógio: as datas
  são relativas ao `ICalendarioDoEscritorio` real, tirado do provedor de serviços, com `hoje = calendario.Hoje` e
  `corte = calendario.InicioDoDiaEmUtc(hoje.AddDays(-6))`. As consultas ficam sempre no passado.
  - `Resumo_traz_a_ultima_consulta`.
  - `Filtro_traz_nunca_consultado_e_consultado_ha_7_dias_e_tira_os_de_hoje_e_de_6_dias`.
  - `Limite_do_dia_e_o_do_fuso_do_escritorio`: consulta em `corte − 10 min` (23:50 locais de `hoje − 7`) entra; em
    `corte + 10 min` não entra.
  - `Filtro_so_traz_ativos`.
  - `Ordem_do_filtro_nunca_consultados_e_mais_antigos_primeiro`: com 25 processos, a página 2 continua a ordem.
  - `TodasAsSituacoes_respeita_o_filtro`.
- [ ] **Step 3: Rodar e ver falhar.** `dotnet build -m:1` falha nos testes novos.
- [ ] **Step 4: Implementar.**
  - **Manipulador:** com `SemConsultaRecente`, usa `Status = StatusProcesso.Ativo` e o corte
    `calendario.InicioDoDiaEmUtc(calendario.Hoje.AddDays(-6))`. `ICalendarioDoEscritorio` é injetado.
  - **`ConsultaDe`:** com `SemConsultaDesdeUtc`, aplica `!consultas.Any(c => c.ProcessoId == p.Id && c.ConsultadaEm >= corte)`.
  - **Ordem com o filtro:** `OrderBy(ultima != null)`, depois `ThenBy(ultima)`, depois título e Id, sendo `ultima` o
    `Max` anulável de `ConsultadaEm`. No PostgreSQL, nulo vem por último em ordem crescente; por isso o primeiro
    `OrderBy`.
  - **`UltimaConsultaEm`:** uma leitura agrupada só para os Ids da página, ao lado de `NomesDasAreasAsync`.
- [ ] **Step 5: Rodar e ver passar.**
  1. `dotnet build -m:1`.
  2. `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter FullyQualifiedName~ProcessosTests`.
  3. `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~ProcessosTests|FullyQualifiedName~ProcessosEAtividadesTests"`.
- [ ] **Step 6: Commit.** `feat(app): última consulta e filtro de processos ativos sem consulta nos últimos 7 dias`

### Task 6: Painel "Consultas e atualizações"

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Processos/ConsultasDoProcesso.razor`
- Modify: `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css`, só se precisar de classes novas `aj-*` (por
  exemplo, o recuo das versões): reaproveite `aj-comentarios` e `aj-comentario` onde couber.
- Test: `tests/AtividadesJuridicas.IntegrationTests/ConsultasDoProcessoInterativasTests.cs`

**Interfaces:**
- Consumes: Task 4 (requisições e DTOs).
- Produces:
  - `ConsultasDoProcesso` com os parâmetros `[EditorRequired] Guid ProcessoId`, `EventCallback<int> AoContar` (o
    `Total`), `EventCallback OnAcessoEncerrado` e `EventCallback OnProcessoNaoEncontrado`;
  - a raiz `<section class="aj-painel …">` com `<h2>Consultas e atualizações</h2>`.

- [ ] **Step 1: Testes de tela que falham**, no molde de `ComentariosDaAtividadeInterativosTests`, com um
  `_noServidor` que as respostas falsas leem e mudam:
  - `Lista_mostra_data_autor_movimentacao_e_texto_com_quebras`.
  - `Registrada_em_so_quando_difere_da_consulta`.
  - `Corrigida_mostra_quem_e_quando_e_o_botao_de_versoes`: "Ver versões anteriores (2)" para `NumeroDaVersao` 3;
    nada disso na não corrigida.
  - `Versoes_abrem_e_fecham`: "Versão 2 · escrita por …", depois "Ocultar versões anteriores".
  - `Corrigir_so_com_PodeCorrigir`.
  - `Formulario_abre_com_a_data_e_a_hora_do_escritorio`: a data é `DateOnly.FromDateTime(Fuso.ParaLocal(DateTime.UtcNow))`,
    e a hora fica a até 1 minuto do relógio local do escritório.
  - `Sem_data_ou_hora_nao_envia`: "Informe a data e a hora da consulta.", e nenhuma `RegistrarConsultaDoProcesso`
    enviada.
  - `Registrar_envia_em_utc_avisa_e_recarrega`: a requisição leva `Fuso.ParaUtc(data + hora)`; aparece "Consulta
    registrada."; o formulário fecha; a lista tem a nova.
  - `Registrada_mas_recarga_falhou`: "Consulta registrada, mas não foi possível atualizar a lista.".
  - `Correcao_sem_mudanca_avisa_nada_foi_alterado`.
  - `Conflito_mantem_o_texto_mostra_a_atual_e_salva_por_cima`: na primeira correção o servidor responde `Conflito`.
    O texto digitado continua; a versão vigente aparece acima do formulário; "Salvar por cima" envia
    `NumeroDaVersaoVista` igual ao número novo; "Consulta corrigida.".
  - `Descartar_minha_correcao_fecha_o_formulario`.
  - `Um_formulario_por_vez`: com o registro aberto, "Corrigir" fica desabilitado, e vice-versa.
  - `Mostrar_todas_e_o_modo_continua_depois_de_registrar`: "Mostrar todas (12)" envia `Todas = true`, e a recarga
    depois de registrar também.
  - `Versoes_abertas_sao_relidas_depois_da_correcao`.
  - `Vazio_e_erro`: "Nenhuma consulta registrada."; erro com "Não foi possível carregar as consultas do processo." e
    "Tentar de novo"; falha nas versões com "Não foi possível carregar as versões anteriores.".
  - `Conta_para_a_aba`: `AoContar` recebe o `Total`.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` falha: o componente não existe.
- [ ] **Step 3: Implementar** o componente.
  - Datas formatadas por `FusoDoEscritorio`. Data e hora separadas, como no `EventoFormulario`.
  - O "registrada em" aparece quando `Fuso.Formatar(RegistradaEm) != Fuso.Formatar(ConsultadaEm)`.
  - Textos exatos da spec, seção 5.1.
- [ ] **Step 4: Rodar e ver passar.**
  1. `dotnet build -m:1`.
  2. `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter FullyQualifiedName~ConsultasDoProcessoInterativasTests`.
  3. `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~TelasNoDesignSystemTests|FullyQualifiedName~ComponentesCssTests|FullyQualifiedName~WebSoPeloDespachanteTests"`.
- [ ] **Step 5: Commit.** `feat(web): painel de consultas e atualizações do processo, com correção e versões anteriores`

### Task 7: Ficha do processo com o painel uma vez só

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/ProcessoFicha.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ProcessoFichaInterativaTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ProcessoFichaWebTests.cs`

**Interfaces:**
- Consumes: Task 6 (`ConsultasDoProcesso`).

- [ ] **Step 1: Testes que falham.**
  - Em `ProcessoFichaInterativaTests`, o `Ficha()` passa a responder `ListarConsultasDoProcesso`, com duas consultas
    e `Total` 2.
    - `Painel_de_consultas_aparece_uma_vez_so`: `FindAll("section h2")` com o texto "Consultas e atualizações" tem um
      elemento, dentro de `#consultas-do-processo`.
    - `Aba_Consultas_do_celular_mostra_a_contagem`: as abas são "Dados", "Clientes", "Consultas" com o contador 2
      (`.aj-abas__contador`) e "Situação", nessa ordem, para a Diretoria; a Produção não tem "Situação".
    - `Ordem_dos_paineis_no_tablet`: dentro de `.aj-tablet-mobile` e do invólucro do painel, a ordem dos `h2` é
      Dados, Clientes do processo, Observações, Consultas e atualizações, Situação.
    - Os testes existentes continuam passando, só com a resposta nova.
  - Em `ProcessoFichaWebTests`: `Producao_ve_o_painel_de_consultas` (o `h2` presente na página renderizada).
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~ProcessoFichaInterativaTests|FullyQualifiedName~ProcessoFichaWebTests"`.
- [ ] **Step 3: Implementar.**
  - Reorganizar a marcação no molde de `AtividadeFicha.razor:75-112`: os painéis sem estado continuam nos
    invólucros de visão; `ConsultasDoProcesso` fica uma vez só, num `div` com `ClasseDaAba("consultas")`,
    `id="consultas-do-processo"` e `@key="p.Id"`.
  - Na posição da spec, seção 5.1: no desktop, coluna da esquerda abaixo de Observações; no tablet, entre
    Observações e Situação.
  - `AbasDaFicha` ganha `new("consultas", "Consultas", _contagemDeConsultas, "consultas-do-processo")` entre
    Clientes e Situação.
  - `OnAcessoEncerrado` chama `EncerrarAcesso`; `OnProcessoNaoEncontrado` chama `CarregarAsync`.
- [ ] **Step 4: Rodar e ver passar.** O mesmo filtro do Step 2, mais
  `FullyQualifiedName~AbasInterativasTests|FullyQualifiedName~BlocoDeVisaoTests`.
- [ ] **Step 5: Commit.** `feat(web): a ficha do processo mostra as consultas e atualizações, com aba no celular`

### Task 8: Lista de processos com a coluna e o filtro

**Files:**
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Processos.razor`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ProcessosInterativosTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/ProcessosWebTests.cs`

**Interfaces:**
- Consumes: Task 5 (`ListarProcessos.SemConsultaRecente`, `ProcessoResumo.UltimaConsultaEm`).

- [ ] **Step 1: Testes que falham** (`ProcessosInterativosTests`, que capturam a `ListarProcessos` enviada):
  - `Coluna_Ultima_consulta_com_data_e_com_Nunca`: entre "Parte contrária" e "Situação".
  - `Cartao_com_Ultima_consulta_e_Nunca_consultado`.
  - `Caixa_do_desktop_envia_o_filtro_pelo_Buscar`: marcar e buscar envia `SemConsultaRecente = true`; o seletor de
    situação fica desabilitado mostrando "Ativo".
  - `Chip_do_celular_envia_o_filtro_ao_toque`: "Sem consulta há 7 dias" com `aria-pressed="true"` e os chips de
    situação desabilitados com "Ativos" marcado; outro toque desliga e reenvia `false`.
  - `Subtitulo_respeita_o_filtro`: com `TodasAsSituacoes` 3, "3 processos".
  - Em `ProcessosWebTests`: `Lista_mostra_a_coluna_Ultima_consulta` (cabeçalho presente).
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~ProcessosInterativosTests|FullyQualifiedName~ProcessosWebTests"`.
- [ ] **Step 3: Implementar.**
  - Campo `_semConsultaRecente`; a requisição passa a ser `new ListarProcessos(_texto, null, _situacao, pagina, _semConsultaRecente)`.
  - Datas por `Fuso.FormatarData` (injetar `FusoDoEscritorio`).
  - Rótulos exatos da spec, seção 5.2.
- [ ] **Step 4: Rodar e ver passar.** O mesmo filtro do Step 2, mais
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter FullyQualifiedName~TelasNoDesignSystemTests`.
- [ ] **Step 5: Commit.** `feat(web): lista de processos com a última consulta e o filtro dos sem consulta há 7 dias`

### Task 9: Emendas da modelagem e verificação final

**Files:**
- Modify: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md` (seções 3, 5, 6, 10 e 13, com o texto da
  seção 10 da spec)
- Modify: `docs/superpowers/specs/2026-12-14-consultas-do-processo-design.md` (`Estado:` passa a "implementado";
  registrar qualquer desvio decidido durante a implementação)

- [ ] **Step 1: Aplicar as emendas,** copiando o texto da spec, seção 10.
- [ ] **Step 2: Build limpo.** `dotnet build -m:1`, sem avisos novos (o projeto trata avisos como erro, se
  `Directory.Build.props` assim mandar).
- [ ] **Step 3: Suíte unitária.** `dotnet test tests/AtividadesJuridicas.UnitTests --no-build`: tudo verde.
- [ ] **Step 4: Suíte de integração inteira, em segundo plano.**
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --logger "trx;LogFileName=consultas.trx"`: tudo
  verde. Se a máquina reiniciar, conferir `git status` no worktree e retomar deste passo.
- [ ] **Step 5: Commit.** `docs: emendas da modelagem para as consultas do processo`
