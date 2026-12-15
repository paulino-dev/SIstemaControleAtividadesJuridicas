# Calendário de atividades: plano de implementação

> **Para agentes:** sub-skill obrigatória: use superpowers:subagent-driven-development (recomendada) ou
> superpowers:executing-plans para executar este plano tarefa por tarefa. Os passos usam caixas (`- [ ]`) para
> acompanhar o andamento.

**Objetivo:** na tela Atividades, uma visão "Calendário" (Mês e Semana) que põe cada atividade no dia da entrega. Os
filtros são área (com "Sem área"), pessoas em multisseleção (com "Minhas", "Todas" e "Sem responsável") e uma caixa
que inclui encerradas e suspensas. O filtro aplicado fica guardado enquanto o usuário não sai da seção.

**Arquitetura:**

- **Servidor:** uma consulta nova, `ListarAtividadesDoCalendario`, com escopo e validação no manipulador, e um método
  novo no repositório. A ordem dentro do dia é decidida no manipulador.
- **Web:** componentes irmãos dos da Agenda, em `Components/Atividades`, e uma página nova,
  `/atividades/calendario`. Um serviço `Scoped` guarda o filtro e o período na conexão.
- **Origem:** a origem `calendario` passa pela ficha, pelo formulário, pelos responsáveis e pelas telas de devolver
  e reabrir.
- **Design system:** as classes novas entram primeiro no artifact e depois são copiadas para o `componentes.css`
  (tarefa 4A).

**Tecnologia:** .NET 10, ASP.NET Core Blazor Server (componentes Razor), EF Core com PostgreSQL (Npgsql), xUnit,
FluentAssertions, bUnit e Testcontainers (testes de integração).

**Spec:** `docs/superpowers/specs/2026-12-14-calendario-de-atividades-design.md`. Leia junto com este plano. As
seções citadas como "spec §N" são dela.

## Antes de começar

1. **Base:** o worktree `.claude/worktrees/issue-6-calendario`, no branch `issue-6-calendario`, criado a partir de
   `origin/main` em `4e77f93`. A `main` já tem a #7, a #9, a #13 e o redesenho dos Produtores. Conferido nela:
   - a regra central de "em aberto" é `SituacoesDaAtividade.EmAberto` (lista traduzível pelo EF) e
     `status.EstaEmAberto()`, em `Domain/Atividades/SituacoesDaAtividade.cs`;
   - `Atividade.EstaAtrasada` já usa essa regra;
   - `RotulosDeAtividade.ClasseDaEtiqueta` dá `andamento`, `suspensa` e `cancelada`;
   - `ICalendarioDoEscritorio` tem `Hoje`, `ParaLocal` e `InicioDoDiaEmUtc`. O calendário só usa `Hoje`, porque a
     entrega é uma data.

   Não crie uma segunda regra de "em aberto".
2. **Ações da #7.** Suspender, retomar, cancelar e reativar são um **diálogo sobre a ficha**
   (`Components/Atividades/MudancaDeSituacao.razor`), e não telas com endereço. Elas não precisam repassar a origem.
   Pelo princípio de `docs/principios-da-aplicacao.md` (ação simples em modal), o calendário não cria tela de ação.
   **`OrigemDaAtividade` mudou com os Produtores:** agora recebe `(de, produtor, mes)` e tem
   `Voltar(de, produtor, mes)`, que devolve `(Endereco, Origem)`. A tarefa 8 parte dessa forma.
3. **Build e testes, um comando por vez** (a máquina reinicia sob carga):
   - build: `dotnet build AtividadesJuridicas.slnx -m:1`;
   - testes: `dotnet test AtividadesJuridicas.slnx --no-build --filter "<filtro>"`.

   Os testes de integração precisam do Docker Desktop aberto. Não rode a suíte inteira de uma vez. Use o filtro da
   tarefa.
4. **Commits** no branch do worktree, em português, no estilo do `git log`, terminando com a linha
   `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Git só pelo PowerShell (não está no PATH do Bash).

## Restrições globais

- **Limite de dias:** 92, pela constante que existe, `ProdutividadeOpcoes.PeriodoMaximoEmDias`. Não crie outra.
- **Mensagens do servidor (exatas):**
  - "Acesso negado."
  - "Período inválido."
  - "O período deve ter no máximo 92 dias."
  - "Área de atuação inválida."
  - "Escolha uma área ou 'Sem área', não as duas."
  - "Marque ao menos uma pessoa."
  - "Marque no máximo 500 pessoas."
- **Textos da tela (exatos):**

  | Onde | Texto |
  |---|---|
  | Controle | "Lista", "Calendário", com `aria-label` "Como ver as atividades" |
  | Visões | "Mês", "Semana" |
  | Botões | "Pessoas", "Filtros", "Filtrar", "Limpar" |
  | Atalhos do grupo de pessoas | "Minhas", "Todas" |
  | Opções e caixas | "Sem responsável", "Todas as áreas", "Sem área", "Mostrar encerradas e suspensas" (`title` "Concluídas, canceladas e suspensas") |
  | Dia vazio | "Sem atividades" (Semana); "Nenhuma atividade com entrega neste dia" (lista do dia no mobile) |
  | Selo | "Revisão" |
  | Voltar da ficha | "Calendário" |
  | Recado da exclusão | "Atividade excluída." |
  | Inativos | sufixos " (inativo)" e " (inativa)" |

- **Endereços:**
  - `/atividades/calendario?visao=mes|semana&data=yyyy-MM-dd`;
  - a origem é `?de=calendario&visao=…&data=…`.
- **Design system:** não editar `wwwroot/css/tokens.css` nem `wwwroot/css/componentes.css`.
  - As classes novas da spec §8 (P1 e P3) entram **primeiro no artifact do design system** (tarefa 4A) e depois
    são copiadas para o `componentes.css`, só o bloco novo. O artifact ficou acessível, e o coordenador liberou o
    processo. Isso cumpre a decisão do usuário de esperar o design system, em vez de usar o `app.css`.
  - **Nada no `app.css`.**
- **"Nova atividade" aberta do calendário** (confirmado pelo usuário em 2026-12-14): o Cancelar volta ao calendário;
  salvar abre a ficha nova com a origem calendário, e o "Voltar" dela leva ao calendário.
  - Todo `.razor` novo entra na lista `Migradas` de `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs`:
    só classes `aj-`, sem `style`.
- **A Agenda não muda.** Os testes que existem da Agenda passam sem alteração.

## Foco da revisão

1. **Filtro com uma pessoa inativa marcada e depois "Todas".** Desmarcar a inativa precisa sair de "Todas"
   normalmente; o rótulo " (inativo)" só aparece no painel. O teste está na tarefa 3.
2. **Resposta antiga chegando depois de uma consulta nova** (troca rápida de mês). Deve ser descartada, como na
   Agenda. O teste está na tarefa 6.
3. **Origem `calendario` com `visao=dia` ou `data=lixo`.** Só a parte inválida cai, e o voltar continua indo ao
   calendário. O teste está na tarefa 8.
4. **Escritório com um usuário só.** "Minhas" e "Todas" continuam diferentes: "Todas" envia `PessoaIds` nulo. O teste
   está na tarefa 3.
5. **Ponto da Concluída na grade compacta.** Leva a classe `aj-ponto-evento--situacao-concluida`, cuja cor é o fundo
   verde, e não o texto branco. O teste está na tarefa 5.

---

### Tarefa 1: a consulta do calendário (Application) e o repositório falso

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Application/Atividades/PortasDeAtividades.cs` (records e porta)
- Criar: `src/AtividadesJuridicas.Application/Atividades/ListarAtividadesDoCalendario.cs`
- Modificar: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`AtividadeRepositorioFalso`)
- Criar: `tests/AtividadesJuridicas.UnitTests/Application/CalendarioDeAtividadesTests.cs`

**Interfaces que esta tarefa cria:**

```csharp
// PortasDeAtividades.cs
public sealed record AtividadeNoCalendario(
    Guid Id, string Titulo, StatusAtividade Status, DateOnly DataEntrega, bool Atrasada, bool SomenteRevisao,
    string? ClienteNome, string? AreaNome, IReadOnlyList<string> Responsaveis, string? RevisorNome);

public sealed record FiltroDoCalendario(
    DateOnly De, DateOnly Ate, Guid? AreaAtuacaoId, bool SemArea, IReadOnlyCollection<Guid>? PessoaIds,
    bool SemResponsavel, Guid? SomenteResponsavel, bool IncluirEncerradasESuspensas, DateOnly Hoje);

// em IAtividadeRepositorio: sem ordem garantida; o manipulador ordena.
Task<IReadOnlyList<AtividadeNoCalendario>> ListarDoCalendarioAsync(FiltroDoCalendario filtro, CancellationToken ct);

// ListarAtividadesDoCalendario.cs
public sealed record ListarAtividadesDoCalendario(
    DateOnly De, DateOnly Ate, Guid? AreaAtuacaoId = null, bool SemArea = false,
    IReadOnlyList<Guid>? PessoaIds = null, bool SemResponsavel = false, bool IncluirEncerradasESuspensas = false)
    : IRequisicao<Resultado<IReadOnlyList<AtividadeNoCalendario>>>, IConsultaAuditavel;   // TipoRecurso "Atividade", Acao Listou

public sealed class ListarAtividadesDoCalendarioManipulador(
    IContextoDeAcesso contexto, IAtividadeRepositorio atividades, ICalendarioDoEscritorio calendario);

public static class CalendarioDeAtividadesOpcoes
{
    public const int MaximoDePessoas = 500;
    public const int PessoasNoDetalhe = 40;   // acima disso, o Detalhe leva PessoasQuantidade
}
```

- [ ] **Passo 1: escrever os testes que falham.** Ficam em `CalendarioDeAtividadesTests`, com o `Cenario` de
  `Falsos.cs` e o `CalendarioFixo` (`Hoje = 2026-10-09`).

  | Teste | O que confere |
  |---|---|
  | `Cliente_e_usuario_ausente_recebem_acesso_negado` | `Erro == TipoErro.AcessoNegado`, mensagem "Acesso negado." |
  | `Periodo_invalido` (Theory) | `(De, Ate)` = (10/10, 10/10), (11/10, 10/10) e (01/10, 01/10 + 93 dias) → `Validacao` com "Período inválido." nos dois primeiros e "O período deve ter no máximo 92 dias." no terceiro. Com 92 dias exatos, sucesso |
  | `Area_invalida` | `AreaAtuacaoId = Guid.Empty` → "Área de atuação inválida."; `AreaAtuacaoId` mais `SemArea` → "Escolha uma área ou 'Sem área', não as duas." |
  | `Pessoas_invalidas_da_diretoria` (Theory) | `[Guid.Empty]`, `[]` sem `SemResponsavel`, e `null` com `SemResponsavel` → "Marque ao menos uma pessoa."; 501 ids → "Marque no máximo 500 pessoas." |
  | `Producao_tem_pessoas_ignoradas_e_ve_so_as_suas` | Pedro (Produção) com `PessoaIds = []`, com `[_ester.Id]` e com `SemResponsavel = true`: sucesso, e só as atividades em que Pedro é responsável |
  | `Diretoria_filtra_por_responsavel_ou_revisor_com_inclusao` | atividade A (resp. Pedro, rev. Diana), B (resp. Ester, rev. Davi), C (resp. Pedro e Ester, rev. Davi). `PessoaIds = [Pedro]` → A e C; `[Davi]` → B e C; `[Pedro, Paula]` → A e C |
  | `Sem_responsavel_sozinho_e_combinado` | D (com data, sem responsáveis). `PessoaIds = [], SemResponsavel = true` → só D; `[Pedro], SemResponsavel = true` → A, C e D |
  | `So_em_aberto_por_padrao` | concluída, suspensa e cancelada ficam de fora; com `IncluirEncerradasESuspensas`, entram |
  | `Area_e_sem_area` | `AreaAtuacaoId = _trabalhista.Id` → só as dessa área; `SemArea` → só as sem área; sem filtro → todas |
  | `Fora_do_periodo_e_sem_data_ficam_de_fora` | entrega igual a `Ate` fica fora; igual a `De` entra; sem data nunca entra |
  | `Somente_revisao` | `[Diana]`: A com `SomenteRevisao` verdadeiro; com Diana também responsável, falso; `PessoaIds` nulo → sempre falso; `[Diana, Pedro]` em A → falso |
  | `Ordem_dentro_do_dia` | no mesmo dia: "beta" (em aberto), "Álvaro" (em aberto), "alfa" (concluída), "Zeta" (suspensa), "omega" (cancelada) → Álvaro, beta, alfa, Zeta, omega (o título é comparado em pt-BR, sem maiúsculas nem acentos). Em dias diferentes, ordem por data |
  | `Atrasada_pela_regra_da_7` | entrega 08/10, em aberto → `Atrasada` verdadeiro; suspensa com entrega 08/10 → falso |
  | `Detalhe_da_auditoria` | `PessoaIds` é a última chave do JSON; com 41 ids, vai `"PessoasQuantidade":41` e não há `PessoaIds`; com 500 ids, `Detalhe.Length < 2000` |

- [ ] **Passo 2: rodar e ver falhar.**
  - build: `dotnet build AtividadesJuridicas.slnx -m:1`;
  - testes: `dotnet test AtividadesJuridicas.slnx --no-build --filter "FullyQualifiedName~CalendarioDeAtividadesTests"`.

  Esperado: falha de compilação (os tipos não existem).

- [ ] **Passo 3: implementar** os records, a porta, a requisição e o manipulador.
  - **Ordem dos passos no manipulador:**
    1. acesso: `ator is null || ator.EhCliente` → `AcessoNegado`;
    2. período;
    3. área;
    4. pessoas (só Diretoria; ignore os repetidos com `Distinct`);
    5. monta o `FiltroDoCalendario`: `SomenteResponsavel = ator.EhDiretoria ? null : ator.Id`, e `PessoaIds` e
       `SemResponsavel` só para a Diretoria;
    6. chama o repositório;
    7. ordena.
  - **Ordem:** por `DataEntrega`; depois pelo grupo (0 = em aberto, 1 = `Concluida`, 2 = `Suspensa`,
    3 = `Cancelada`); depois por título, com `string.Compare(x, y, CultureInfo.GetCultureInfo("pt-BR"),
    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace)`; e, no empate, por `Id`.
  - **`Detalhe`:**

    ```csharp
    DetalheDeConsulta.Serializar(PessoaIds is { Count: > 40 }
        ? new { De, Ate, AreaAtuacaoId, SemArea, IncluirEncerradasESuspensas, SemResponsavel, PessoasQuantidade = PessoaIds.Count }
        : new { De, Ate, AreaAtuacaoId, SemArea, IncluirEncerradasESuspensas, SemResponsavel, PessoaIds })
    ```

  - **`AtividadeRepositorioFalso.ListarDoCalendarioAsync`** segue a regra da spec §3:
    - período `[De, Ate)` sobre `DataEntrega`;
    - `status.EstaEmAberto()`, a menos que a caixa esteja ligada;
    - área / sem área;
    - `SomenteResponsavel` com `a.EhResponsavel`;
    - pessoas: responsável, revisor ou (`SemResponsavel` e `a.Responsaveis.Count == 0`);
    - `SomenteRevisao`: `PessoaIds` contém `RevisorId` e nenhum `a.Responsaveis` está em `PessoaIds`;
    - `Atrasada = a.EstaAtrasada(filtro.Hoje)`;
    - nomes como em `ListarAsync`.

- [ ] **Passo 4: rodar e ver passar.** O mesmo build e o mesmo filtro. Esperado: todos verdes. Rode também
  `--filter "FullyQualifiedName~PortaoDoClienteTests|FullyQualifiedName~RegistroDeManipuladoresTests"` e confira que
  continuam verdes (a requisição nova não abre ao cliente e o manipulador é registrado).

- [ ] **Passo 5: commit.** `feat(app): consulta do calendário de atividades, com área, pessoas e encerradas`.

---

### Tarefa 2: a consulta real no PostgreSQL

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/AtividadeRepositorio.cs`
- Criar: `tests/AtividadesJuridicas.IntegrationTests/CalendarioDeAtividadesTests.cs`

**Interfaces:**
- Usa: `FiltroDoCalendario`, `AtividadeNoCalendario` e `IAtividadeRepositorio.ListarDoCalendarioAsync`, da tarefa 1.
- Cria: só a implementação.

- [ ] **Passo 1: escrever os testes que falham.** A classe é `[Collection(ColecaoBanco.Nome)] CalendarioDeAtividadesTests
  : TesteComBanco`, com dados montados como em `AtividadesTests` (Diana, Davi, Pedro, Paula, Ester; a área
  Trabalhista; o cliente Maria). Chame o repositório direto, com `Hoje` fixo:
  `EmEscopoAsync(null, sp => sp.GetRequiredService<IAtividadeRepositorio>().ListarDoCalendarioAsync(filtro, default))`.
  Para a regra de escopo, use também `ExecutarAsync(ator, new ListarAtividadesDoCalendario(...))`.

  | Teste | O que confere |
  |---|---|
  | `Periodo_semiaberto` | entregas em `De`, `Ate - 1` e `Ate` → as duas primeiras |
  | `Mes_em_semanas_inteiras_e_semana_que_cruza_meses` | `De` = 28/09/2026 (segunda), `Ate` = 02/11/2026 → entra a entrega de 30/09 (fora do mês, dentro da grade); a semana de 28/12/2026 a 04/01/2027 traz as entregas de 31/12 e 02/01 |
  | `Sem_data_fica_de_fora` | a criada sem data nunca aparece |
  | `Em_aberto_por_padrao_e_encerradas_com_a_caixa` | concluída, suspensa e cancelada (pelos casos de uso da #7) só com a caixa |
  | `Area_sem_area_e_todas` | os três filtros |
  | `Pessoas_por_inclusao_e_sem_responsavel` | os casos A, B, C e D da tarefa 1, agora no banco |
  | `Responsavel_removido_nao_conta` | Ester removida dos responsáveis de C (`DefinirResponsaveisDaAtividade` sem ela) → `[Ester]` não traz C |
  | `Pessoa_inativa_continua_filtravel` | Paula inativada depois de direcionada → `[Paula]` traz a atividade dela |
  | `Excluida_fica_de_fora` | `ExcluirAtividade` → some |
  | `Producao_ve_so_as_suas` | Pedro pela requisição com `PessoaIds = [Ester]` → só as de Pedro |
  | `Atrasada_com_hoje_fixo` | `Hoje` = 10/10/2090 e entrega em 09/10/2090: em aberto → verdadeiro; suspensa → falso |
  | `Somente_revisao` | `[Diana]` na atividade em que Diana é só revisora → verdadeiro; `null` → falso |
  | `Nomes_de_excluidos_continuam` | cliente excluído logicamente → `ClienteNome` continua "Maria Silva" |

- [ ] **Passo 2: rodar e ver falhar.** O build da tarefa 1 e depois
  `dotnet test AtividadesJuridicas.slnx --no-build --filter "FullyQualifiedName~IntegrationTests.CalendarioDeAtividadesTests"`.
  Esperado: `NotImplementedException`, ou falha de compilação se o método ainda não existe na classe.

- [ ] **Passo 3: implementar** `ListarDoCalendarioAsync`.
  - `AsNoTracking`.
  - `Where(a => a.DataEntrega >= filtro.De && a.DataEntrega < filtro.Ate)`.
  - Situação: `SituacoesDaAtividade.EmAberto.Contains(a.Status)`, se a caixa estiver desligada.
  - Área: `AreaAtuacaoId == null` ou igual ao filtro.
  - `SomenteResponsavel`: pelo `DoResponsavel`, que já existe.
  - Pessoas, com `ids` como `List<Guid>`:

    ```csharp
    a.Responsaveis.Any(r => ids.Contains(r.UsuarioId))
        || (a.RevisorId != null && ids.Contains(a.RevisorId.Value))
        || (semResponsavel && !a.Responsaveis.Any())
    ```

  - `Include(a => a.Responsaveis)`.
  - Nomes por dicionários com `IgnoreQueryFilters`, como em `ListarAsync`. `SomenteRevisao` e `Atrasada` em memória
    (`a.EstaAtrasada(filtro.Hoje)`).
  - Não ordene aqui.
  - Sem migration e sem índice novo (spec §5).

- [ ] **Passo 4: rodar e ver passar.** O mesmo filtro. Esperado: todos verdes.

- [ ] **Passo 5: commit.** `feat(infra): atividades do calendário no banco, por período, área e pessoas`.

---

### Tarefa 3: o período, o filtro de pessoas e os textos (Web, lógica pura)

**Arquivos:**
- Criar: `src/AtividadesJuridicas.Web/Components/Atividades/PeriodoDoCalendario.cs`
- Criar: `src/AtividadesJuridicas.Web/Components/Atividades/PessoasDoCalendario.cs`
- Criar: `src/AtividadesJuridicas.Web/Components/Atividades/RotulosDoCalendario.cs`
- Criar: `tests/AtividadesJuridicas.IntegrationTests/CalendarioPuroTests.cs`

**Interfaces que esta tarefa cria:**

```csharp
public enum VisaoDoCalendario { Semana, Mes }

public sealed record PeriodoDoCalendario(VisaoDoCalendario? Visao, DateOnly Data, bool DataNoEndereco)
{
    public const string Rota = "/atividades/calendario";
    public static PeriodoDoCalendario Ler(string? visao, string? data, DateOnly hoje); // "dia" e desconhecida → null; data fora de Evento.AnoMinimoDeInicio..AnoMaximoDeInicio → hoje
    public VisaoDoCalendario Efetiva { get; }               // Visao ?? Mes
    public DateOnly InicioDaConsulta { get; }               // Mes: segunda da semana do dia 1; Semana: segunda da Data
    public DateOnly FimDaConsulta { get; }                  // exclusivo
    public IReadOnlyList<DateOnly> Semana { get; }
    public IReadOnlyList<DateOnly> SemanasDoMes { get; }
    public bool NoMes(DateOnly dia);
    public string Consulta { get; }                         // "", "?visao=semana", "?data=…", "?visao=mes&data=…"
    public string Endereco { get; }                         // Rota + Consulta
    public PeriodoDoCalendario ComVisao(VisaoDoCalendario visao);
    public PeriodoDoCalendario ComData(DateOnly data);
    public PeriodoDoCalendario Anterior();                  // um mês ou uma semana, pela Efetiva
    public PeriodoDoCalendario Proximo();
    public PeriodoDoCalendario ParaHoje(DateOnly hoje);
    public static string ConsultaDeOrigem(string? visao, string? data); // só as partes válidas: "visao=mes&data=2026-12-10", "data=2026-12-10" ou ""
}

/// O filtro de pessoas em edição ou aplicado (imutável).
public sealed record PessoasDoCalendario(bool Todas, IReadOnlySet<Guid> Marcadas, bool SemResponsavel)
{
    public static PessoasDoCalendario Minhas(Guid eu);       // Todas=false, {eu}, SemResponsavel=false
    public static PessoasDoCalendario TodasAsPessoas { get; } // Todas=true, {}, SemResponsavel=false
    public bool EstaMarcada(Guid id);                        // Todas → true
    public bool SemResponsavelMarcado { get; }               // Todas → true
    public PessoasDoCalendario Marcar(Guid id, bool marcada, IReadOnlyCollection<Guid> todas);   // sair de Todas: Marcadas = todas − id, SemResponsavel = true
    public PessoasDoCalendario MarcarSemResponsavel(bool marcada, IReadOnlyCollection<Guid> todas);
    public bool Vazia { get; }                               // !Todas && Marcadas.Count == 0 && !SemResponsavel
    public IReadOnlyList<Guid>? ParaConsulta { get; }        // Todas → null; senão a lista (pode ser vazia)
    public string Resumo(Guid eu, IReadOnlyDictionary<Guid, string> nomes);   // tabela da spec §7
}

public static class RotulosDoCalendario
{
    public static string TotalDeAtividades(int quantidade);                      // "1 atividade", "3 atividades"
    public static string RotuloDoMais(DateOnly dia, int outras);                 // "Mais 2 atividades em quinta-feira, 10/12/2026"
    public static string ParaLeitor(AtividadeNoCalendario atividade);            // "Em andamento, atrasada, revisão, " (só o que se aplica)
    public static string ResumoDoFiltro(string? pessoas, string? area, bool incluirEncerradas); // "Pessoas: Minhas · Todas as áreas · Só em aberto"
    public static string Area(string? nome, bool semArea);                       // null → "Todas as áreas"; semArea → "Sem área"; senão "Área: <nome>"
    public static string SufixoDaSituacao(AtividadeNoCalendario atividade);      // "atrasada" se Atrasada; senão RotulosDeAtividade.ClasseDaEtiqueta(Status)
}
```

- [ ] **Passo 1: escrever os testes que falham.** Ficam em `CalendarioPuroTests`, no estilo de `AgendaPuraTests`.

  **Período.**

  | Teste | O que confere |
  |---|---|
  | `Ler_sem_visao_e_mes` | `Ler(null, null, 10/12/2026)` → `Efetiva == Mes`, consulta de 30/11/2026 a 04/01/2027 |
  | `Ler_dia_ou_desconhecida_vira_sem_visao` | `"dia"` e `"xyz"` → `Visao == null` |
  | `Data_invalida_vira_hoje` | `"2026-13-40"` e `"1999-01-01"` → `Data == hoje`, `DataNoEndereco == false` |
  | `Semana_cruza_meses` | `Data` = 31/12/2026, `Semana` → de 28/12/2026 a 03/01/2027 |
  | `Andar` | Mês: `Proximo()` de 31/01 → 28/02; Semana: +7 dias |
  | `ConsultaDeOrigem_descarta_so_o_invalido` | `("dia", "2026-12-10")` → `"?data=2026-12-10"`; `("mes", "lixo")` → `"?visao=mes"`; `(null, null)` → `""` |
  | `Endereco` | `"/atividades/calendario?visao=semana&data=2026-12-10"` |

  **Pessoas e resumo.**

  | Teste | O que confere |
  |---|---|
  | `Minhas_e_Todas_sao_diferentes_com_um_usuario_so` | lista `[eu]`: `Minhas(eu).ParaConsulta` = `[eu]`; `TodasAsPessoas.ParaConsulta` = `null` |
  | `Desmarcar_em_Todas_sai_de_Todas` | todas = `[eu, jonas, inativa]`; `TodasAsPessoas.Marcar(jonas, false, todas)` → `Todas == false`, `Marcadas = {eu, inativa}`, `SemResponsavel == true` |
  | `Marcar_todas_a_mao_nao_volta_a_Todas` | `Minhas(eu)` + marcar jonas e inativa + "Sem responsável" → `Todas == false`, `ParaConsulta` com três ids |
  | `Vazia` | desmarcar tudo → `Vazia == true` |
  | `Resumo` (Theory, os seis casos da spec §7) | "Todas"; "Minhas"; "Jonas Silva"; "Sem responsável"; "Todas menos Jonas Silva"; "2 pessoas e sem responsável" / "1 pessoa" |
  | `ResumoDoFiltro` | `("Minhas", null, false)` → "Pessoas: Minhas · Todas as áreas · Só em aberto"; `(null, "Área: Trabalhista", true)` → "Área: Trabalhista · Com encerradas e suspensas" |
  | `ParaLeitor` | "Em andamento, atrasada, revisão, " com as três condições; "Concluída, " numa concluída |
  | `RotuloDoMais` | "Mais 1 atividade em …" e "Mais 2 atividades em …", com o dia de `RotulosDeAgenda.Dia` |

- [ ] **Passo 2: rodar e ver falhar.** Build e depois `--filter "FullyQualifiedName~CalendarioPuroTests"`. Esperado:
  falha de compilação.

- [ ] **Passo 3: implementar** os três arquivos.
  - Reaproveite `RotulosDeAgenda.SegundaDe`, `Dia` e `SubtituloDoMes`/`SubtituloDaSemana` (o último para o
    subtítulo, na tarefa 6).
  - Use `Contagem.De` para os totais.
  - "Todas menos <nome>" vale quando `Marcadas` tem todas as pessoas da lista menos uma e `SemResponsavel` está
    marcado.

- [ ] **Passo 4: rodar e ver passar.**

- [ ] **Passo 5: commit.** `feat(web): período, filtro de pessoas e textos do calendário de atividades`.

---

### Tarefa 4: o filtro guardado na conexão

**Arquivos:**
- Criar: `src/AtividadesJuridicas.Web/Infra/CalendarioDeAtividadesGuardado.cs`
- Modificar: `src/AtividadesJuridicas.Web/Program.cs` (`AddScoped<CalendarioDeAtividadesGuardado>()`, junto de
  `Recados`)
- Modificar: `src/AtividadesJuridicas.Web/Components/Layout/MainLayout.razor` (`@onclick="Guardado.Limpar"` nos três
  links de "Atividades": o `NavLink` do menu, o item do trilho e o da navegação inferior; `@inject
  CalendarioDeAtividadesGuardado Guardado`)
- Modificar: `tests/AtividadesJuridicas.IntegrationTests/TelaInterativa.cs`
  (`Services.AddSingleton<CalendarioDeAtividadesGuardado>()`)
- Criar: `tests/AtividadesJuridicas.IntegrationTests/CalendarioGuardadoTests.cs`

**Interfaces que esta tarefa cria:**

```csharp
public sealed record FiltroDoCalendarioAplicado(Guid? AreaAtuacaoId, bool SemArea, PessoasDoCalendario? Pessoas, bool IncluirEncerradasESuspensas);

public sealed class CalendarioDeAtividadesGuardado : IDisposable
{
    public CalendarioDeAtividadesGuardado(NavigationManager navegacao);   // assina LocationChanged
    public FiltroDoCalendarioAplicado? Filtro { get; }
    public PeriodoDoCalendario? Periodo { get; }
    public void Guardar(FiltroDoCalendarioAplicado filtro);
    public void Guardar(PeriodoDoCalendario periodo);
    public void Limpar();
    /// O endereço do botão "Calendário": o do último período guardado, ou PeriodoDoCalendario.Rota.
    public string Endereco { get; }
}
```

- [ ] **Passo 1: escrever os testes que falham.** Ficam em `CalendarioGuardadoTests : TelaInterativa`. Use o
  `NavigationManager` do bUnit (`Services.GetRequiredService<NavigationManager>()`) e
  `Services.GetRequiredService<CalendarioDeAtividadesGuardado>()`.

  | Teste | O que confere |
  |---|---|
  | `Fica_guardado_dentro_da_secao` | guardar; navegar para `/atividades/{id}?de=calendario`, `/atividades/{id}/editar?de=calendario`, `/atividades/{id}/devolver?de=calendario`, `/atividades/nova?de=calendario`, `/atividades` e `/atividades/calendario` → `Filtro` e `Periodo` continuam |
  | `Sair_da_secao_apaga` | guardar; navegar para `/clientes` → ambos nulos |
  | `Endereco_do_botao` | sem período → `"/atividades/calendario"`; com período guardado → o `Endereco` dele |
  | `Clique_no_menu_apaga` | desenhar o `MainLayout` com um ator de Diretoria (como em `LayoutWebTests`, ou bUnit com `ObterMeuAcesso`), guardar, clicar no link `a[href='/atividades']` do menu, do trilho e da navegação inferior → nulos depois de cada clique |

- [ ] **Passo 2: rodar e ver falhar.** `--filter "FullyQualifiedName~CalendarioGuardadoTests"`.

- [ ] **Passo 3: implementar.**
  - "Dentro da seção" é `navegacao.ToBaseRelativePath(e.Location)`, sem query, cujo primeiro trecho é `atividades`.
  - `Dispose` cancela a assinatura.

- [ ] **Passo 4: rodar e ver passar.** Rode também `--filter "FullyQualifiedName~LayoutWebTests"`.

- [ ] **Passo 5: commit.** `feat(web): o filtro do calendário fica guardado enquanto se está em Atividades`.

---

### Tarefa 4A: as classes do calendário no design system

**Arquivos:**
- Artifact do design system (https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS), arquivo `components/bundle.css`
- Modificar (cópia): `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css`
- Teste: `tests/AtividadesJuridicas.UnitTests/ComponentesCssTests.cs`

- [ ] **Passo 1: teste que falha.** Em `ComponentesCssTests`, um teste confere que o `componentes.css` tem
  `.aj-evento--situacao-<sufixo>` e `.aj-ponto-evento--situacao-<sufixo>` para os dez sufixos da spec §8 (`criada`,
  `andamento`, `feita`, `correcao`, `corrigida`, `reaberta`, `concluida`, `suspensa`, `cancelada`, `atrasada`) e
  `.aj-evento__selo`.
- [ ] **Passo 2: rodar e ver falhar.**
- [ ] **Passo 3: artifact.**
  - `list_files` e `read_file` do `components/bundle.css`.
  - `edit_version` com `path: "components/bundle.css"` e `shared_live: "already_open_to_outside_guests"`.
  - Acrescente ao fim o bloco `/* ---------- Calendário de atividades (dez/2026) ---------- */` com P1 e P3 da spec
    §8.
  - Se o artifact tiver página de componentes que mostra exemplos, acrescente um exemplo curto do cartão por
    situação.
- [ ] **Passo 4: cópia.** Copie só esse bloco, igual, para o fim do `componentes.css`, mantendo o cabeçalho de 2
  linhas do arquivo.
- [ ] **Passo 5: rodar e ver passar** (`ComponentesCssTests`).
- [ ] **Passo 6: commit.** `style(web): componentes.css igual ao design system (cartão do calendário por situação,
  versão <id>)`.

---

### Tarefa 5: os componentes do calendário

**Arquivos:**
- Criar em `src/AtividadesJuridicas.Web/Components/Atividades/`:
  - `CartaoDeAtividadeNoCalendario.razor`
  - `PontosDaAtividade.razor`
  - `MesDoCalendario.razor`
  - `SemanaDoCalendario.razor`
  - `FormaDoCartaoDeAtividade.cs`
- Modificar: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (os quatro `.razor` em `Migradas`)
- Criar: `tests/AtividadesJuridicas.IntegrationTests/MesDoCalendarioTests.cs` e `SemanaDoCalendarioTests.cs`

**Interfaces:**
- Usa: `AtividadeNoCalendario` (tarefa 1); `PeriodoDoCalendario` e `RotulosDoCalendario` (tarefa 3).
- Cria:

```csharp
public enum FormaDoCartaoDeAtividade { Mes, Coluna, Folgado }

// CartaoDeAtividadeNoCalendario: [Parameter, EditorRequired] AtividadeNoCalendario Atividade, FormaDoCartaoDeAtividade Forma, string Href
//   <a class="aj-evento aj-evento--{mes|coluna|folgado} aj-evento--situacao-{sufixo}" href=Href>
//   Mes: <span class="aj-so-leitor">ParaLeitor</span>, [<span class="aj-evento__selo">Revisão</span>], <span class="aj-evento__titulo">
//   Coluna e Folgado: <span class="aj-evento__corpo"> com a situação em aj-evento__tipo ("Em andamento · atrasada"), [<span class="aj-evento__selo">Revisão</span>],
//   título, cliente (aj-evento__meta, se houver) e responsáveis (aj-evento__meta, unidos por ", "); sem aj-evento__hora
// PontosDaAtividade: [Parameter] IReadOnlyList<AtividadeNoCalendario> Atividades → até 6 <span class="aj-ponto-evento aj-ponto-evento--situacao-{sufixo}">
// MesDoCalendario: Periodo, Atividades, Hoje, Carregando, Origem (string: a consulta ?de=calendario&…),
//   EventCallback<DateOnly> AoAbrirSemana ("+N"), EventCallback<DateOnly> AoEscolherDia (grade compacta)
// SemanaDoCalendario: Periodo, Atividades, Hoje, Origem
```

- [ ] **Passo 1: escrever os testes que falham.** São bUnit, renderizando o componente direto. Use `Hoje` =
  10/12/2026.

  **`MesDoCalendarioTests`.**

  | Teste | O que confere |
  |---|---|
  | `Grade_das_semanas_inteiras_e_dia_de_fora_vazio` | dezembro de 2026: 35 células; a de 30/11 tem `aj-mes__celula--fora` e nenhum `a.aj-evento`, mesmo com uma atividade em 30/11 |
  | `Tres_por_dia_e_mais_N` | 5 atividades em 10/12 → 3 cartões e um botão "+2", com `aria-label` "Mais 2 atividades em quinta-feira, 10/12/2026"; o clique chama `AoAbrirSemana` com 10/12 |
  | `Cor_por_situacao_e_atrasada_vermelha` | Feita → `aj-evento--situacao-feita`; em aberto atrasada → `aj-evento--situacao-atrasada`; Concluída → `aj-evento--situacao-concluida` |
  | `Selo_e_texto_do_leitor` | `SomenteRevisao` → `.aj-evento__selo` "Revisão" e `.aj-so-leitor` com "revisão" |
  | `Href_leva_a_origem` | `href` = `/atividades/{id}?de=calendario&visao=mes&data=2026-12-10` |
  | `Ponto_da_concluida_tem_classe_propria` (Foco da revisão 5) | a grade compacta tem `.aj-ponto-evento--situacao-concluida` |
  | `Lista_do_dia_no_mobile` | o total "3 atividades"; sem atividades, "Nenhuma atividade com entrega neste dia" |
  | `Carregando` | desktop e tablet: "Carregando…"; a grade compacta fica, sem pontos |

  **`SemanaDoCalendarioTests`.**

  | Teste | O que confere |
  |---|---|
  | `Sete_dias_que_cruzam_meses` | semana de 28/12/2026: cabeçalhos de 28 a 03 |
  | `Titulo_do_dia_focavel` | todo `h2.aj-semana__cabeca` e `h2.aj-secao-dia__cabeca` tem `tabindex="-1"` e `data-dia="2026-12-28"` (e assim por diante) |
  | `Dia_vazio` | "Sem atividades" nas duas formas |
  | `Cartao_coluna_e_folgado` | etiqueta de situação, selo `aj-etiqueta aj-etiqueta--criada` "Revisão", cliente e "Ana, Pedro"; nenhum `.aj-evento__hora` |

- [ ] **Passo 2: rodar e ver falhar.** `--filter "FullyQualifiedName~MesDoCalendarioTests|FullyQualifiedName~SemanaDoCalendarioTests"`.

- [ ] **Passo 3: implementar** os componentes, seguindo a marcação de `MesDaAgenda`, `GradeCompactaDoMes`,
  `ListaDoDia`, `SemanaDaAgenda` e `SecaoDoDia`, sem hora. Agrupe por `DataEntrega`, mantendo a ordem do servidor. Na
  grade compacta, o dia é um botão (`aj-faixa-dias__dia`) que chama `AoEscolherDia`.

- [ ] **Passo 4: rodar e ver passar.** Rode também `--filter "FullyQualifiedName~TelasNoDesignSystemTests"`.

- [ ] **Passo 5: commit.** `feat(web): mês, semana e cartão do calendário de atividades`.

---

### Tarefa 6: a página do calendário

**Arquivos:**
- Criar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadesCalendario.razor` (`@page "/atividades/calendario"`)
- Modificar: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (a página em `Migradas`)
- Criar: `tests/AtividadesJuridicas.IntegrationTests/CalendarioDeAtividadesInterativoTests.cs` (bUnit, com
  `ComBarraSuperior<AtividadesCalendario>`)

**Interfaces:**
- Usa: tudo das tarefas 1 a 5; `ObterMeuAcesso`, `ListarUsuarios` e `ListarAreasAtuacao(SomenteAtivas: false)`.
- A página tem:
  - `[SupplyParameterFromQuery] visao` e `data`;
  - `@inject IDespachante`, `FusoDoEscritorio`, `Recados`, `NavigationManager`, `Foco` e
    `CalendarioDeAtividadesGuardado`.
- Ids e seletores que os testes usam:
  - painel: `form#filtros-do-calendario`;
  - barra do desktop: `form.aj-barra-filtros`;
  - botão "Pessoas" do desktop: `button[aria-controls=filtros-do-calendario]` dentro de `.aj-so-desktop`;
  - grupo: `fieldset.aj-conjunto` com `legend` "Pessoas";
  - resumo: `p.aj-ajuda` logo antes do calendário.

- [ ] **Passo 1: escrever os testes que falham.** O despachante responde a `ObterMeuAcesso`, `ListarUsuarios` (Diana,
  Pedro, Jonas e uma inativa), `ListarAreasAtuacao` (Trabalhista e uma inativa "Cível") e
  `ListarAtividadesDoCalendario`.

  **Abertura e período.**

  | Teste | O que confere |
  |---|---|
  | `Abre_no_mes_de_hoje_com_Minhas` | consulta com `De/Ate` da grade do mês de hoje, `PessoaIds = [Diana]`, `SemResponsavel` falso, `IncluirEncerradasESuspensas` falso; resumo "Pessoas: Minhas · Todas as áreas · Só em aberto"; subtítulo `RotulosDeAgenda.SubtituloDoMes(hoje)` |
  | `Endereco_dia_ou_estranho_cai_no_mes` (Theory) | `?visao=dia`, `?visao=xyz`, `?data=lixo` → Mês de hoje, uma consulta só |
  | `Setas_Hoje_e_visoes_navegam` | "Semana" → `?visao=semana`, consulta de 7 dias; seta → próxima semana; "Hoje" |
  | `Mais_N_leva_a_semana_e_foca_o_dia` | clique no "+2" de 10/12 → endereço `?visao=semana&data=2026-12-10`, e `UltimoSeletorFocado()` = `[data-dia="2026-12-10"]` |
  | `Outra_navegacao_cancela_o_foco` | "+N" e depois uma seta antes da carga → nenhum pedido para `[data-dia=…]` |

  **Filtros.**

  | Teste | O que confere |
  |---|---|
  | `Pessoas_no_painel_pelo_botao_do_desktop` | o botão tem `aria-expanded` "false" e, depois do clique, "true"; o painel não tem `hidden`; `UltimoSeletorFocado()` = `CamposDoPainel("filtros-do-calendario")`; Esc fecha e devolve o foco a `BotaoDoPainel(...)` |
  | `Todas_desmarcar_Jonas_e_filtrar` | "Todas" e depois desmarcar Jonas → consulta com `PessoaIds` = Diana, Pedro e a inativa, `SemResponsavel` verdadeiro; resumo "Pessoas: Todas menos Jonas Silva · …" |
  | `Nenhuma_pessoa_nao_consulta` | desmarcar Diana em "Minhas" e filtrar → `role=alert` "Marque ao menos uma pessoa.", o painel continua aberto e o número de consultas não muda |
  | `Area_sem_area_e_inativa` | opções "Todas as áreas", "Sem área", "Cível (inativa)", "Trabalhista"; "Sem área" → `SemArea` verdadeiro e `AreaAtuacaoId` nulo |
  | `Caixa_de_encerradas` | marcar e filtrar → `IncluirEncerradasESuspensas` verdadeiro; resumo termina em "Com encerradas e suspensas"; o `title` da caixa |
  | `Filtro_so_vale_no_Filtrar_e_sobrevive_ao_periodo` | mudar a área sem filtrar e trocar o mês → a consulta mantém o filtro aplicado |
  | `Abrir_e_fechar_descarta_o_nao_aplicado` | — |
  | `Limpar_volta_ao_padrao` | — |
  | `Producao_sem_pessoas` | `AtorDaProducao`: sem `fieldset` "Pessoas", sem o botão "Pessoas", resumo "Todas as áreas · Só em aberto", consulta com `PessoaIds` nulo |
  | `Inativa_aparece_marcavel` (Foco da revisão 1) | a caixa "Paula Antiga (inativo)" existe; partindo de "Todas", desmarcá-la gera a seleção sem ela |

  **Guardado, carga e estados.**

  | Teste | O que confere |
  |---|---|
  | `Restaura_o_filtro_guardado` | `CalendarioDeAtividadesGuardado.Guardar(...)` antes de desenhar, com `[Jonas]` e área Trabalhista → a primeira consulta usa esse filtro |
  | `Filtrar_e_trocar_periodo_guardam` | depois de "Filtrar" e de uma seta, `Guardado.Filtro` e `Guardado.Periodo` refletem a tela |
  | `Resposta_antiga_descartada` (Foco da revisão 2) | primeira resposta segura por `TaskCompletionSource`, segunda devolvida antes → a tela mostra a segunda mesmo depois de a primeira chegar |
  | `Erro_e_tentar_de_novo` | — |
  | `Acesso_encerrado` | — |
  | `Recado_da_exclusao_aparece` | `Recados.Deixar("Atividade excluída.")` antes de desenhar → `Aviso` com o texto |
  | `Nova_atividade_leva_a_origem` | o `AcaoHref` é `/atividades/nova?de=calendario&visao=mes&data=…` |

- [ ] **Passo 2: rodar e ver falhar.** `--filter "FullyQualifiedName~CalendarioDeAtividadesInterativoTests"`.

- [ ] **Passo 3: implementar a página.** Use `Agenda.razor` como modelo: período no endereço, contador `_geracao`,
  `Pedido` comparado para não repetir a consulta, `EncerrarAcesso`, `_focarTituloDoDia` e `_calarPeriodo`. O
  cabeçalho e os filtros seguem a spec §7.
  - **Barra do mobile** (`LinhaDoMobile`): as visões e o mês com as setas. O segmentado "Lista | Calendário" entra
    na tarefa 7, antes deles. `Complemento` fica vazio nesta tarefa.
  - **`AcaoDoMobile`:** o botão "Filtros".
  - **Guardado:** ao abrir, `Filtro ?? padrão`. Grave a cada "Filtrar" e a cada troca de período.

- [ ] **Passo 4: rodar e ver passar.** Rode também `--filter "FullyQualifiedName~TelasNoDesignSystemTests"`.

- [ ] **Passo 5: commit.** `feat(web): página do calendário de atividades, com filtros e período no endereço`.

---

### Tarefa 7: o controle "Lista | Calendário"

**Arquivos:**
- Criar: `src/AtividadesJuridicas.Web/Components/Atividades/ListaOuCalendario.razor`, com
  `[Parameter] bool NoCalendario`. Ele injeta `NavigationManager` e `CalendarioDeAtividadesGuardado`.
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/Atividades.razor` (encaixe `<Complemento>` e começo do
  `<LinhaDoMobile>`)
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadesCalendario.razor` (os mesmos dois encaixes)
- Modificar: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (o componente em `Migradas`)
- Testes:
  - em `AtividadesInterativosTests.cs` (lista) e em `CalendarioDeAtividadesInterativoTests.cs`;
  - em `AtividadesWebTests.cs`, o HTML de `/atividades` tem o grupo.

**Interface:**

```razor
<div class="aj-segmentado aj-segmentado--recuado" role="group" aria-label="Como ver as atividades">
  <button type="button" class="aj-segmentado__opcao" aria-pressed="…">Lista</button>
  <button type="button" class="aj-segmentado__opcao" aria-pressed="…">Calendário</button>
</div>
```

- "Lista" navega a `/atividades`.
- "Calendário" navega a `Guardado.Endereco`.
- O botão da página atual não navega.

- [ ] **Passo 1: escrever os testes que falham.**

  | Teste | O que confere |
  |---|---|
  | `Lista_mostra_o_controle_com_Lista_pressionada` | — |
  | `Calendario_leva_ao_ultimo_periodo_guardado` | `Guardado.Guardar(periodo de 10/12, Semana)` → o clique navega a `/atividades/calendario?visao=semana&data=2026-12-10` |
  | `Calendario_sem_guardado_vai_a_rota` | — |
  | `No_calendario_Lista_volta_a_lista_e_o_filtro_fica` | depois do clique, `Guardado.Filtro` não é nulo |
  | `Atividades_html_tem_o_controle` (Web) | `GET /atividades` contém `aria-label="Como ver as atividades"` duas vezes (cabeçalho e barra do mobile) |

- [ ] **Passo 2: rodar e ver falhar.**
  `--filter "FullyQualifiedName~AtividadesInterativosTests|FullyQualifiedName~CalendarioDeAtividadesInterativoTests|FullyQualifiedName~AtividadesWebTests"`.

- [ ] **Passo 3: implementar** o componente e pô-lo nos dois encaixes das duas páginas. Na lista, ele vai antes da
  busca no `LinhaDoMobile`. Não mexa em mais nada de `Atividades.razor`.

- [ ] **Passo 4: rodar e ver passar.** O mesmo filtro, mais `TelasNoDesignSystemTests`.

- [ ] **Passo 5: commit.** `feat(web): Lista ou Calendário na tela de atividades`.

---

### Tarefa 8: a origem `calendario` na ficha, no formulário e nas telas de devolver e reabrir

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Web/Components/Atividades/OrigemDaAtividade.cs`
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFicha.razor`
  - parâmetros `visao` e `data`, ao lado de `de`, `produtor` e `mes`;
  - `Voltar`, `Origem` e `Rota(acao)`;
  - destino da exclusão (`Navegacao.NavigateTo("/atividades")`, perto da linha 542 de hoje).
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFormulario.razor`
  - parâmetros `visao` e `data`;
  - `Voltar`, `VoltarDoCabecalho` e `RotuloDoVoltarNoMobile`;
  - a navegação depois de salvar a nova (perto da linha 552 de hoje).
- Modificar: `AtividadeResponsaveis.razor`, `AtividadeDevolver.razor`, `AtividadeReabrir.razor` e
  `Components/Atividades/MotivoComResponsaveis.razor` (parâmetros `Visao` e `Data`). As ações da #7 são um diálogo
  na ficha e não entram aqui. `PainelDeProdutividade.razor` continua chamando com a origem `produtores`, sem mudança.
- Testes:
  - `tests/AtividadesJuridicas.IntegrationTests/CalendarioPuroTests.cs` (origem pura);
  - `AtividadeFichaInterativaTests.cs`, `AtividadeFormularioInterativoTests.cs` e
    `AtividadeDevolucaoInterativaTests.cs` (os casos novos).

**Interface (`OrigemDaAtividade`, que continua estática; os parâmetros novos são opcionais, e as chamadas antigas
continuam compilando):**

```csharp
public static string Consulta(string? de, string? produtor, string? mes, string? visao = null, string? data = null);
//   "calendario": "?de=calendario" + "&" + PeriodoDoCalendario.ConsultaDeOrigem(visao, data) sem o "?" (quando não vazio)
//   "produtores": como hoje; outro: ""
public static string Ficha(Guid atividadeId, string? de, string? produtor, string? mes, string? visao = null, string? data = null);
public static (string Endereco, string Origem) Voltar(string? de, string? produtor, string? mes, string? visao = null, string? data = null);
//   "calendario": ("/atividades/calendario" + ConsultaDeOrigem(visao, data), "Calendário"); os outros casos como hoje
public static bool DoCalendario(string? de);
```

- [ ] **Passo 1: escrever os testes que falham.**

  **Origem pura (`CalendarioPuroTests`).**

  | Teste | O que confere |
  |---|---|
  | `Origem_do_calendario` | `Consulta("calendario", null, null, "semana", "2026-12-10")` → `"?de=calendario&visao=semana&data=2026-12-10"`; `Voltar` com os mesmos → `("/atividades/calendario?visao=semana&data=2026-12-10", "Calendário")` |
  | `Origem_descarta_so_o_invalido` (Foco da revisão 3) | `("calendario", null, null, "dia", "lixo")` → `"?de=calendario"`; `Voltar` → `("/atividades/calendario", "Calendário")` |
  | `Origem_de_produtores_nao_muda` | `Consulta`/`Voltar` com `("produtores", id, "2026-11")` dão o mesmo de antes |
  | `Sem_origem_nada_muda_na_consulta` | `Consulta(null, null, null)` → `""`; `Voltar(null, null, null)` como hoje |

  **Telas (bUnit).**

  | Teste | O que confere |
  |---|---|
  | `Ficha_do_calendario_volta_ao_calendario` | `/atividades/{id}?de=calendario&visao=mes&data=2026-12-10`: o voltar aponta para `/atividades/calendario?visao=mes&data=2026-12-10`, com o rótulo "Calendário"; os links de Editar, Responsáveis, Devolver e Reabrir levam `?de=calendario&visao=mes&data=2026-12-10` |
  | `Excluir_da_ficha_do_calendario` | confirmar a exclusão → `Recados` tem "Atividade excluída." e o endereço é `/atividades/calendario?visao=mes&data=2026-12-10` |
  | `Formulario_de_edicao_repassa_a_origem` | ficha → editar → salvar volta à ficha com a mesma origem (`?de=calendario&visao=…&data=…`) |
  | `Nova_do_calendario` | `/atividades/nova?de=calendario&visao=mes&data=2026-12-10`: Cancelar e o voltar do cabeçalho → `/atividades/calendario?visao=mes&data=2026-12-10`; salvar → `/atividades/{novo}?de=calendario&visao=mes&data=2026-12-10` |
  | `Devolver_repassa_a_origem` | o Cancelar e o destino depois de gravar levam à ficha com `?de=calendario&…`, em `AtividadeDevolver` |
  | `Sem_origem_nada_muda` | a ficha sem `de` volta a `/atividades` e a exclusão vai a `/atividades` |

- [ ] **Passo 2: rodar e ver falhar.**
  `--filter "FullyQualifiedName~CalendarioPuroTests|FullyQualifiedName~AtividadeFicha|FullyQualifiedName~AtividadeFormulario|FullyQualifiedName~AtividadeDevolucao"`.

- [ ] **Passo 3: implementar.** Cada página com `[SupplyParameterFromQuery(Name = "de"|"produtor"|"mes"|"visao"|"data")]`
  passa os cinco a `OrigemDaAtividade`. `MotivoComResponsaveis` ganha `[Parameter] string? Visao` e `Data`.

- [ ] **Passo 4: rodar e ver passar.** O mesmo filtro, mais
  `--filter "FullyQualifiedName~ProdutoresWebTests|FullyQualifiedName~AtividadeResponsaveis"` (a origem `produtores`
  não regride).

- [ ] **Passo 5: commit.** `feat(web): a ficha e as telas da atividade voltam ao calendário de onde vieram`.

---

### Tarefa 9: a página no servidor de verdade, as emendas e a conferência final

**Arquivos:**
- Criar: `tests/AtividadesJuridicas.IntegrationTests/CalendarioDeAtividadesWebTests.cs`
  (`[Collection(ColecaoBanco.Nome)]`, `AplicacaoDeTeste`, como em `AtividadesWebTests`)
- Modificar: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md` (o texto exato da spec §11: seção 8,
  Permissões, e seção 10, RegistroAcesso)
- Modificar: `docs/superpowers/specs/2026-12-14-calendario-de-atividades-design.md` ("Estado: implementada", e a
  pendência de P1 e P3 se ela ainda existir)

- [ ] **Passo 1: escrever os testes que falham.**

  | Teste | O que confere |
  |---|---|
  | `Diretoria_abre_o_calendario` | `GET /atividades/calendario` → 200, com "Calendário", o resumo "Pessoas: Minhas" e o título de uma atividade de Diana com entrega neste mês |
  | `Producao_abre_sem_pessoas` | o HTML não tem `<legend>Pessoas</legend>` |
  | `Cliente_nao_abre` | o usuário de cliente recebe o mesmo tratamento que em `/atividades` (`PaginasProtegidasTests`: redireciona ou nega) |
  | `Consulta_registra_listou` | depois da página, há um `RegistroAcesso` com `TipoRecurso == "Atividade"`, `Acao == Listou` e `Detalhe` contendo `"De":` |

- [ ] **Passo 2: rodar e ver falhar.** `--filter "FullyQualifiedName~CalendarioDeAtividadesWebTests"`. Se já passarem
  por causa das tarefas anteriores, confira que cada um quebra ao comentar a linha que ele protege, e restaure.

- [ ] **Passo 3: aplicar as emendas da spec §11** à spec de domínio.

- [ ] **Passo 4: conferir o design system** com `Grep "aj-evento--situacao-|aj-ponto-evento--situacao-|aj-evento__selo"
  src/AtividadesJuridicas.Web/wwwroot/css/componentes.css`. Esperado: as classes da tarefa 4A presentes. O
  `componentes.css` continua igual ao bundle do artifact.
  - Rode, em lotes por filtro, as suítes da Agenda (`Agenda`, `MesDaAgenda`, `SemanaDaAgenda`, `DiaDaAgenda`), das
    Atividades e do Layout. Esperado: verdes.

- [ ] **Passo 5: commit.** `test(web): calendário de atividades no servidor; docs: emendas da spec de domínio`.
