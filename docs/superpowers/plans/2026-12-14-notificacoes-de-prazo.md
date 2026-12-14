# Notificações de prazo das atividades: Plano de Implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cada pessoa da equipe vê, no topo do Início, numa página `/notificacoes` e num contador do menu, os lembretes de prazo das atividades em que tem algo a fazer (véspera útil, dia do prazo e todo dia depois), com "novo" e "visto" por dia.

**Architecture:** Os lembretes são calculados na hora por uma consulta (`ILembretesDePrazo`) sobre as atividades em aberto, com `hoje` do fuso do escritório e `limite` = próximo dia útil (`DiasUteis`, no domínio, com feriados no código e dias sem expediente da configuração). Só o "visto" é gravado, numa tabela sem auditoria (`lembretes_vistos`), por SQL direto. Na Web, um serviço de escopo do circuito (`ContadorDeLembretes`) é o único que consulta o contador; o layout o assina; a página, o quadro do Início e a ficha marcam e avisam o serviço.

**Tech Stack:** .NET 10, Blazor Interactive Server, EF Core 10 + Npgsql, PostgreSQL 17, xUnit 2.9, FluentAssertions 7.2, bUnit, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-14-notificacoes-de-prazo-design.md` (todas as seções; a 7 decide a ordem da parte visual).

## Decisões deste plano

- **Pasta da Application:** `Application/Lembretes/` (portas, requisições e manipuladores). Os tipos do domínio ficam em `Domain/Atividades` (`TipoDeLembrete`, `RazaoDoLembrete`, `LembreteDePrazo`, `LembreteVisto`) e em `Domain/Comum` (`DiasUteis`).
- **Ordenação na Application** (`LembretesDoDia.Ordenar`, pura e testada em unidade); a porta devolve sem ordem.
- **Marcar = reler e cruzar:** os dois comandos de marcar releem os lembretes atuais do ator pela porta e gravam só os que conferem, com a `OrdemDaSituacao` lida agora. O que não confere é ignorado sem erro.
- **`DiasUteis` é montada na subida:** `Program.cs` lê `Escritorio:DiasSemExpediente` e a constrói antes de `builder.Build()`; entrada inválida derruba a subida com a entrada na mensagem.
- **Textos na Web:** `Components/Notificacoes/RotulosDeLembrete.cs` monta "Venceu há 3 dias", "Vence na segunda-feira, 21/12", o contador "99+" e o texto do leitor. O domínio só decide o tipo.
- **Nomes de classe propostos para o design system** (o artifact decide; se mudarem, a Tarefa 9 troca): `aj-menu__contador` (pílula), `aj-selo` (selo sobre o ícone), `aj-trilho__icone` (invólucro do ícone no trilho), `aj-marca-novo` (marca "Novo"), `aj-lembretes` e `aj-lembretes__item` (lista compacta do quadro). Classe sem regra no `componentes.css` não quebra nenhum teste: `TelasNoDesignSystemTests` só exige o prefixo `aj-`. O invólucro do trilho é seguro antes do CSS: os seletores de ícone do trilho são de descendente (`.aj-trilho svg`).

## Estado de partida

- Worktree `.claude/worktrees/issue-11-notificacoes`, branch `issue-11-notificacoes-de-prazo`. Antes da Tarefa 1: `git fetch` e `git rebase origin/main`, **com a #7 já na `main`** (pré-requisito da spec). Se a #12 também já estiver, a regra "prazo hoje" vem pronta.
- Git só pelo PowerShell. Todo commit termina com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Build e testes, um comando por vez: `dotnet build -m:1` e depois `dotnet test --no-build` com filtro. A suíte de integração inteira leva de 15 a 35 minutos: rode-a em segundo plano com `--logger "trx;LogFileName=..."`. A máquina já reiniciou sozinha em build: ao retomar, confira `git status` e o último commit.
- Já existem: `Atividade.AguardaPartes` e `AguardaRevisao` (privados); a mesma lista repetida em `ContadorDePendencias.StatusQueAguardamPartes` e em `ObterAtividade.Acoes`; `ICalendarioDoEscritorio.Hoje`; `RelogioFixo` (unitários, `Falsos.cs`) e relógios de teste nos de integração (`AtividadesTests.RelogioDeTeste`); `TelaInterativa` e o `Despachante` falso do bUnit (`Despachante.Responde<TReq, TResp>`); `GravacoesPorForaTests.Permitidos`; `TelasNoDesignSystemTests.Migradas`; o portão do cliente no `ExecutorDeRequisicoes` (requisição não aberta ao cliente volta `AcessoNegado` e grava o evento `acesso_negado`).

## Global Constraints

- Situações: só as do conjunto "em aberto" da #7 geram lembrete; "atrasada" e "prazo hoje" são as do domínio. Nenhuma lista própria de situações fora do domínio.
- Tipos e textos (spec 3.2): "Venceu ontem"; "Venceu há N dias"; "Vence hoje"; "Vence amanhã"; senão "Vence" + dia da semana com artigo + data `dd/MM` ("Vence no sábado, 19/12", "Vence no domingo, 20/12", "Vence na segunda-feira, 21/12").
- Razões: "Ainda não distribuída", "Sua parte está pendente", "Aguarda a sua revisão", "Sem ninguém ativo para agir".
- Menu: item "Notificações", ícone `sino`, depois de "Início", rota `/notificacoes`; contador "1" a "99", depois "99+"; texto do leitor ", 1 notificação nova" / ", N notificações novas".
- Página: título "Notificações"; subtítulo "N lembretes · M novos" ("1 lembrete · 1 novo"; sem lembretes, "Nenhum lembrete"); grupos `h2` "Vencidas", "Vencem hoje", "Próximos prazos"; marca "Novo"; botão "Marcar todos como vistos"; aviso "Os lembretes foram marcados como vistos."; vazio "Nenhum prazo vencido, para hoje ou para o próximo dia útil."; erro padrão "Não foi possível consultar as notificações."
- Quadro do Início: `h2` "Notificações", até 5 lembretes, "Ver todas (N)".
- Configuração: `Escritorio:DiasSemExpediente`, lista de `MM-DD`, `AAAA-MM-DD` ou `AAAA-MM-DD/AAAA-MM-DD`; vazia no `appsettings.json`.
- Banco: tabela `lembretes_vistos` (`usuario_id`, `dia`, `atividade_id`, `data_entrega`, `ordem_situacao`, `visto_em`), chave primária nessa ordem dos cinco primeiros, FKs `RESTRICT`; uma migration só, `LembretesVistos`.
- Nenhuma requisição nova é aberta ao cliente; nenhuma implementa `IConsultaAuditavel`.
- Nada no `app.css`; nada de estilo embutido; classes `aj-`.

## Review Focus

1. **Atividade concluída, excluída ou com prazo trocado entre listar e "Marcar todos":** nada dela é marcado e não há erro; o resto é marcado. Teste de integração na Tarefa 5 (`Marcar_ignora_o_que_mudou_desde_a_lista`).
2. **Usuário inativado com a sessão aberta:** o contador some (não mostra "0") e o serviço para de consultar, sem laço de novas tentativas. Teste bUnit na Tarefa 6 (`Contador_some_e_para_com_acesso_negado`).
3. **Produção abre a ficha de uma atividade que não pode ver:** a ficha mostra "não encontrada" e nenhuma marcação é enviada. Teste bUnit na Tarefa 8 (`Ficha_sem_acesso_nao_marca`).
4. **Configuração com espaços, entradas repetidas, intervalos sobrepostos e intervalo de um dia (`X/X`):** aceita, e cada dia conta uma vez. Teste unitário na Tarefa 2 (`Configuracao_tolerante_a_repeticao_e_sobreposicao`).
5. **Mais de 99 lembretes:** a pílula mostra "99+", a página lista todos sem paginação, e a contagem continua igual a `Novos`. Teste de integração na Tarefa 4 (`Cento_e_vinte_lembretes`) e bUnit na Tarefa 6.

---

### Task 1: Domínio — conjuntos "aguarda partes" e "aguarda revisão" num lugar só

**Files:**
- Modify: a classe de conjuntos de situação criada pela #7 (em `src/AtividadesJuridicas.Domain/Atividades/`; o nome real se confere depois do rebase — abaixo, `ConjuntosDeSituacao`)
- Modify: `src/AtividadesJuridicas.Domain/Atividades/Atividade.cs` (as duas propriedades privadas passam a usar os conjuntos)
- Modify: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/ContadorDePendencias.cs`
- Modify: `src/AtividadesJuridicas.Application/Atividades/ObterAtividade.cs` (método `Acoes`)
- Se a #12 ainda não estiver na `main`: criar "prazo hoje" ao lado de "atrasada", no padrão da #12 (spec da #12, seção 4)
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/ConjuntosDeSituacaoTests.cs` (ou o arquivo de testes dos conjuntos da #7)

**Interfaces:**
- Produces: `ConjuntosDeSituacao.AguardamPartes : IReadOnlyList<StatusAtividade>` (`EmAndamento`, `ParaCorrecao`, `Reaberta`); `ConjuntosDeSituacao.AguardamRevisao` (`Feita`, `Corrigida`); extensões `StatusAtividade.AguardaPartes()` e `StatusAtividade.AguardaRevisao()`. Se criada aqui: "prazo hoje" com o nome e a forma da spec da #12.
- Consumes: o conjunto "em aberto" e "atrasada" da #7.

- [ ] **Step 1: Teste que falha.** `Cada_situacao_pertence_aos_conjuntos_certos`: `[Theory]` sobre `Enum.GetValues<StatusAtividade>()`, com a tabela esperada de (em aberto, aguarda partes, aguarda revisão) para cada valor; Suspensa, Cancelada e Concluida fora de tudo; um valor novo no enum sem linha na tabela reprova. Se "prazo hoje" nasce aqui, os testes da spec da #12 (seção 10, "Prazo hoje") entram também.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` — não compila.
- [ ] **Step 3: Implementar.** As listas e as extensões; `Atividade`, `ContadorDePendencias` e `ObterAtividade` passam a usá-las. Nenhuma outra lista literal de `EmAndamento or ParaCorrecao or Reaberta` sobra em `src` (conferir com `Grep`).
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.UnitTests --no-build`.
- [ ] **Step 5: Commit.** `refactor(domain): aguarda partes e aguarda revisão num lugar só`.

### Task 2: Domínio — dias úteis e tipo do lembrete

**Files:**
- Create: `src/AtividadesJuridicas.Domain/Comum/DiasUteis.cs`
- Create: `src/AtividadesJuridicas.Domain/Atividades/LembreteDePrazo.cs` (o enum `TipoDeLembrete`, o enum `RazaoDoLembrete` e a função do tipo)
- Modify: `src/AtividadesJuridicas.Infrastructure/DependencyInjection.cs` (parâmetro novo), `src/AtividadesJuridicas.Web/Program.cs`, `src/AtividadesJuridicas.Web/appsettings.json`
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/DiasUteisTests.cs`, `LembreteDePrazoTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class DiasUteis(IEnumerable<string>? diasSemExpediente)`; `bool EhDiaUtil(DateOnly dia)`; `DateOnly ProximoDiaUtil(DateOnly dia)` (estritamente depois). Entrada inválida → `ArgumentException` cuja mensagem contém a entrada.
  - `enum TipoDeLembrete { Vencida = 1, VenceHoje = 2, Vespera = 3 }`; `enum RazaoDoLembrete { NaoDistribuida = 1, PartePendente = 2, AguardaRevisao = 3, SemNinguemAtivo = 4 }`.
  - `static TipoDeLembrete? LembreteDePrazo.Tipo(DateOnly prazo, DateOnly hoje, DateOnly limite)`.
  - `AddInfrastructure(..., DiasUteis? diasUteis = null)` registra o singleton (nulo → `new DiasUteis(null)`).

- [ ] **Step 1: Testes que falham.**
  - `DiasUteisTests`:
    - `Feriados_fixos_nao_sao_uteis`: os nove de 2026.
    - `Pascoa_e_moveis`: 2026 → Carnaval 16 e 17/2, Sexta-feira Santa 3/4, Corpus Christi 4/6; 2027 → Carnaval 8 e 9/2, Sexta-feira Santa 26/3, Corpus Christi 27/5.
    - `Proximo_dia_util`: de sexta 18/12/2026 → segunda 21/12; de sábado 19/12 → 21/12; de quinta 31/12/2026 → segunda 4/1/2027 (1º/1 é feriado); de terça 20/4/2027 → quinta 22/4 (21/4 feriado).
    - `Formatos_da_configuracao`: `"12-24"` vale em 2026 e 2027; `"2027-01-25"` só em 2027; `"2026-12-20/2027-01-06"` tira os dias úteis do intervalo, pontas incluídas.
    - `Configuracao_tolerante_a_repeticao_e_sobreposicao` (Review Focus 4): `" 12-24 "`, `"12-24"`, dois intervalos sobrepostos e `"2026-12-28/2026-12-28"` — aceitos, sem erro.
    - `Entrada_invalida_e_recusada`: `"24/12"`, `"2026-02-30"`, `"2027-01-06/2026-12-20"`, `""` → `ArgumentException` com a entrada na mensagem.
  - `LembreteDePrazoTests`: cada linha da tabela da spec 3.2 e os três exemplos (prazo na segunda visto de sexta, sábado, domingo, segunda e terça; prazo no sábado visto de sexta, sábado e domingo; prazo na quinta com a quarta sem expediente, visto de terça e quarta). O `limite` é montado com `DiasUteis`.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` — não compila.
- [ ] **Step 3: Implementar.** Páscoa pelo algoritmo de Meeus/Jones/Butcher (computus gregoriano); Carnaval = Páscoa − 48 e − 47; Sexta-feira Santa = − 2; Corpus Christi = + 60. Os dias da configuração viram um `HashSet<DateOnly>` (anuais num `HashSet<(int Mes, int Dia)>`) no construtor. `Program.cs` lê `builder.Configuration.GetSection("Escritorio:DiasSemExpediente").Get<string[]>()`, constrói a `DiasUteis` antes de `builder.Build()` e a passa a `AddInfrastructure`. `appsettings.json` ganha `"DiasSemExpediente": []` dentro de `"Escritorio"`.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~DiasUteisTests|FullyQualifiedName~LembreteDePrazoTests"`.
- [ ] **Step 5: Commit.** `feat(domain): dias úteis com feriados e dias sem expediente, e o tipo do lembrete de prazo`.

### Task 3: Persistência — tabela `lembretes_vistos`

**Files:**
- Create: `src/AtividadesJuridicas.Domain/Atividades/LembreteVisto.cs` (classe só de mapeamento: construtor privado, propriedades `UsuarioId`, `Dia`, `AtividadeId`, `DataEntrega`, `OrdemSituacao`, `VistoEm`; não herda `Entidade`)
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Configuracoes/LembreteVistoConfiguracao.cs`
- Create: migration `LembretesVistos` (`dotnet ef migrations add LembretesVistos --project src/AtividadesJuridicas.Infrastructure --startup-project src/AtividadesJuridicas.Infrastructure --output-dir Persistencia/Migrations`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/MigracaoDosLembretesVistosTests.cs` (no molde de `MigracaoDaAtividadeDaSolicitacaoTests`); se algum teste lista os tipos mapeados que não são `Entidade` (como `RegistroAcesso`), `LembreteVisto` entra nele

**Interfaces:**
- Produces: `db.Set<LembreteVisto>()`; tabela e chave da spec, seção 4.

- [ ] **Step 1: Testes que falham.** `Tabela_tem_a_chave_e_as_fks_restritas`: consulta `information_schema`/`pg_constraint` e confere a chave primária (`usuario_id, dia, atividade_id, data_entrega, ordem_situacao`) e as duas FKs com `confdeltype = 'r'`. `Down_remove_a_tabela`.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~MigracaoDosLembretesVistosTests"`.
- [ ] **Step 3: Implementar.** `HasKey(...)` na ordem da spec; `HasOne<Usuario>().WithMany().HasForeignKey(...).OnDelete(DeleteBehavior.Restrict)` e o mesmo para `Atividade`; a migration só tem DDL.
- [ ] **Step 4: Rodar e ver passar.** Mesmo comando.
- [ ] **Step 5: Commit.** `feat(infra): tabela dos lembretes vistos`.

### Task 4: Aplicação — listar e contar os lembretes

**Files:**
- Create: `src/AtividadesJuridicas.Application/Lembretes/PortasDeLembretes.cs`, `ListarMeusLembretes.cs`, `ContarMeusLembretesNovos.cs`
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/LembretesDePrazo.cs` (registrado em `AddInfrastructure`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/LembretesTests.cs`; `tests/AtividadesJuridicas.IntegrationTests/LembretesDePrazoTests.cs`

**Interfaces:**
- Consumes: Tarefas 1 a 3; `ICalendarioDoEscritorio`, `IContextoDeAcesso`.
- Produces:
  - `record LembreteDoDia(Guid AtividadeId, string Titulo, string? ClienteNome, DateOnly DataEntrega, int OrdemDaSituacao, TipoDeLembrete Tipo, int DiasDeAtraso, RazaoDoLembrete Razao, bool Novo)`.
  - `record LembretesDoDia(DateOnly Dia, int Total, int Novos, IReadOnlyList<LembreteDoDia> Itens)` com `static IReadOnlyList<LembreteDoDia> Ordenar(IEnumerable<LembreteDoDia>)`.
  - `interface ILembretesDePrazo { Task<IReadOnlyList<LembreteDoDia>> ListarAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct); Task<int> ContarNovosAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct); }` (a gravação entra na Tarefa 5).
  - `record ListarMeusLembretes() : IRequisicao<Resultado<LembretesDoDia>>`; `record ContarMeusLembretesNovos() : IRequisicao<Resultado<int>>`. Ator nulo ou não interno → `AcessoNegado`, "Acesso negado.".

- [ ] **Step 1: Testes que falham.**
  - Unitários (`LembretesTests`): `Ordenar` (vencidas da mais atrasada para a menos, depois hoje, depois véspera pela data, título dentro do grupo); os manipuladores passam à porta `hoje` do calendário e `limite = DiasUteis.ProximoDiaUtil(hoje)`; recusam ator nulo e ator cliente.
  - Integração (`LembretesDePrazoTests`, banco real, relógio de teste em UTC):
    - Quem recebe, uma linha da spec 3.3 por teste: `Criada_com_data_vai_para_todos_os_diretores_ativos`; `Criada_sem_data_nao_gera`; `Responsavel_com_parte_concluida_nao_recebe`; `Um_pendente_ativo_e_outro_inativo_so_o_ativo_recebe`; `Pendentes_todos_inativos_repassa_a_Diretoria`; `Revisor_so_em_Feita_e_Corrigida`; `Revisor_inativo_repassa`; `Revisor_rebaixado_repassa` (perfil trocado para Produção); `Mesma_pessoa_por_dois_caminhos_recebe_um_so_com_a_razao_direta`; `Producao_nunca_recebe_atividade_em_que_nao_e_responsavel`; `Excluida_concluida_suspensa_e_cancelada_nao_geram`.
    - `Virada_do_dia_no_fuso`: relógio em 02h30 UTC (23h30 do dia anterior em São Paulo) e em 03h30 UTC (00h30): o `Dia` e os tipos mudam.
    - `Contagem_igual_aos_novos_da_lista`: cenário com novos e vistos misturados (vistos inseridos direto na tabela).
    - `Cento_e_vinte_lembretes` (Review Focus 5): 120 atividades vencidas de um responsável → `Total` 120, `Novos` 120, `ContarNovosAsync` 120.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` — não compila.
- [ ] **Step 3: Implementar.** Uma composição de `IQueryable` única na porta, que lista e conta: atividades vivas em aberto com `DataEntrega <= limite`; os candidatos por papel (responsável pendente ativo, revisor ativo de Diretoria, Diretoria ativa nas Criadas e no repasse) unidos e reduzidos a um por pessoa pela precedência da spec; `OrdemDaSituacao` = maior `Ordem` do histórico; `Novo` = não existe linha em `lembretes_vistos` com (usuário, `hoje`, atividade, `DataEntrega`, ordem). Filtrar pelo `usuarioId` antes de materializar. `Tipo` e `DiasDeAtraso` (`hoje.DayNumber - prazo.DayNumber`) calculados em memória com `LembreteDePrazo.Tipo`.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~LembretesTests"`, depois `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~LembretesDePrazoTests"`.
- [ ] **Step 5: Commit.** `feat(app): lembretes de prazo do dia, com quem recebe, novos e contagem`.

### Task 5: Aplicação — marcar como visto

**Files:**
- Create: `src/AtividadesJuridicas.Application/Lembretes/MarcarLembretesVistos.cs`, `MarcarLembreteDaAtividadeVisto.cs`
- Modify: `PortasDeLembretes.cs`, `LembretesDePrazo.cs`
- Modify: `tests/AtividadesJuridicas.UnitTests/GravacoesPorForaTests.cs` (`["LembretesDePrazo.cs"] = "visto dos lembretes: estado de leitura, não é alteração de negócio; INSERT ON CONFLICT e limpeza do próprio usuário"`)
- Test: `LembretesTests.cs`, `LembretesDePrazoTests.cs`

**Interfaces:**
- Produces:
  - `ILembretesDePrazo.MarcarVistosAsync(Guid usuarioId, DateOnly hoje, IReadOnlyList<LembreteDoDia> lembretes, DateTime agoraUtc, CancellationToken ct)`: `INSERT … ON CONFLICT DO NOTHING` das linhas e `DELETE` das linhas do usuário com `dia < hoje`, por `ExecuteSqlAsync`, como `AcessoInicialDePerfil`.
  - `record LembreteMostrado(Guid AtividadeId, DateOnly DataEntrega)`.
  - `record MarcarLembretesVistos(DateOnly Dia, IReadOnlyList<LembreteMostrado> Lembretes) : IRequisicao<Resultado>`.
  - `record MarcarLembreteDaAtividadeVisto(Guid AtividadeId) : IRequisicao<Resultado>`.

- [ ] **Step 1: Testes que falham.**
  - Unitários: `Dia` diferente de hoje → `Ok` e a porta não grava; ator cliente → `AcessoNegado`; só os pares que conferem com a releitura vão à porta.
  - Integração:
    - `Marcar_e_listar`: o lembrete marcado volta com `Novo` falso e sai da contagem.
    - `Volta_como_novo_no_dia_seguinte` (relógio avançado um dia).
    - `Prazo_trocado_volta_como_novo`.
    - `Devolvida_para_correcao_no_mesmo_dia_volta_como_nova`: o responsável vê, conclui a parte, o revisor devolve, e o lembrete volta novo.
    - `Marcar_duas_vezes_nao_da_erro`.
    - `Limpeza_apaga_so_dias_anteriores_do_proprio_usuario`.
    - `Marcar_ignora_o_que_mudou_desde_a_lista` (Review Focus 1): na lista mostrada, uma atividade foi concluída, outra excluída e outra teve o prazo trocado; as três ficam sem marcação, a quarta é marcada, e a resposta é `Ok`.
    - `Atividade_alheia_e_ignorada_sem_auditoria`: par de atividade em que o ator não recebe lembrete → `Ok`, nenhuma linha gravada, nenhum `RegistroAuditoria` nem `RegistroAcesso` novo.
    - `Marcar_pela_ficha`: marca só o lembrete daquela atividade; atividade sem lembrete → `Ok` sem gravar.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` — não compila.
- [ ] **Step 3: Implementar.** Os dois manipuladores releem com `ListarAsync(ator.Id, hoje, limite)`, filtram (por par ou por atividade) e chamam `MarcarVistosAsync` com o `agoraUtc` do `IRelogio`. Parâmetros do SQL com `CAST`, como em `AcessoInicialDePerfil`.
- [ ] **Step 4: Rodar e ver passar.** Os mesmos comandos da Tarefa 4, mais `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~GravacoesPorForaTests"`.
- [ ] **Step 5: Commit.** `feat(app): marcar lembretes como vistos pela lista e pela ficha`.

### Task 6: Web — serviço do contador, menu e ícone

**Files:**
- Create: `src/AtividadesJuridicas.Web/Infra/ContadorDeLembretes.cs` (registrado como `AddScoped` em `Program.cs`)
- Create: `src/AtividadesJuridicas.Web/Components/Notificacoes/RotulosDeLembrete.cs`
- Modify: `src/AtividadesJuridicas.Web/Components/Layout/MainLayout.razor`, `Icone.razor` (traçado `sino`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/RotulosDeLembreteTests.cs` (pura); `MainLayoutInterativoTests.cs`; `ContadorDeLembretesTests.cs` (pura, com `Despachante` falso)

**Interfaces:**
- Consumes: `ContarMeusLembretesNovos` (Tarefa 4).
- Produces:
  - `ContadorDeLembretes`: `int? Novos` (nulo = escondido); `event Action? Mudou`; `void ConhecerAtor(UsuarioAutenticado? ator)`; `Task AtualizarAsync()`. Só consulta com ator interno conhecido; numera os pedidos e descarta resposta que não é do mais recente; falha → `Novos = null`; `AcessoNegado` → `Novos = null` e para de consultar.
  - `RotulosDeLembrete`: `string Prazo(LembreteDoDia l, DateOnly hoje)`, `string Razao(RazaoDoLembrete r)`, `string Contador(int novos)`, `string ParaLeitor(int novos)`, `string Subtitulo(int total, int novos)`.
  - No layout: `notificacoes` em `MenuDaProducao` e `MenuDaDiretoria` (depois de `""`), fora de `TrilhoDaEquipe` e `BarraDaEquipe`.

- [ ] **Step 1: Testes que falham.**
  - `RotulosDeLembreteTests`: os textos da seção Global Constraints (inclusive "Venceu ontem", "há 3 dias", "Vence amanhã", "Vence no sábado, 19/12", "Vence no domingo, 20/12", "Vence na segunda-feira, 21/12"); `Contador(99)` "99", `Contador(100)` "99+"; `ParaLeitor(1)` ", 1 notificação nova", `ParaLeitor(3)` ", 3 notificações novas"; `Subtitulo(0,0)` "Nenhum lembrete", `Subtitulo(1,1)` "1 lembrete · 1 novo", `Subtitulo(5,2)` "5 lembretes · 2 novos".
  - `ContadorDeLembretesTests`: cliente não consulta; ator nulo não consulta; resposta antiga descartada (dois pedidos, o primeiro responde depois); falha deixa nulo; `Contador_some_e_para_com_acesso_negado` (Review Focus 2): depois do `AcessoNegado`, novo `AtualizarAsync` não envia nada.
  - `MainLayoutInterativoTests`:
    - `Menu_da_equipe_tem_Notificacoes_depois_de_Inicio_com_o_contador`: `aj-menu__contador` com "3" e `aria-hidden="true"`, e `aj-so-leitor` com ", 3 notificações novas".
    - `Contador_acima_de_99`: "99+".
    - `Selo_no_Inicio_do_trilho_e_da_barra_inferior`, com o ícone do trilho dentro de `span.aj-trilho__icone`.
    - `Sem_contador_quando_a_consulta_falha` e `Sem_contador_com_zero`.
    - `Mais_acende_em_notificacoes`.
    - `Cliente_nao_consulta_o_contador`: o `Despachante` falso não recebe `ContarMeusLembretesNovos`.
    - `Troca_so_de_consulta_nao_reconsulta`: navegar de `/atividades` para `/atividades?pagina=2` não envia outro pedido; para `/agenda`, envia.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` — não compila.
- [ ] **Step 3: Implementar.** O layout chama `ConhecerAtor` quando sabe o ator, `AtualizarAsync` no primeiro `OnAfterRenderAsync` (nunca na pré-renderização) e em `AoNavegar` só quando o caminho muda (já calculado em `_caminho`); assina `Mudou` com `InvokeAsync(StateHasChanged)` e desassina no `DisposeAsync`. O comentário do topo do layout e as listas de destinos são atualizados.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~RotulosDeLembreteTests|FullyQualifiedName~ContadorDeLembretesTests|FullyQualifiedName~MainLayoutInterativoTests|FullyQualifiedName~LayoutWebTests"`.
- [ ] **Step 5: Commit.** `feat(web): contador de notificações no menu, no trilho e na barra inferior`.

### Task 7: Web — página `/notificacoes`

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Pages/Notificacoes.razor`
- Modify: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (`Migradas`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/NotificacoesInterativasTests.cs`, `NotificacoesWebTests.cs`

**Interfaces:**
- Consumes: `ListarMeusLembretes`, `MarcarLembretesVistos` (Tarefas 4 e 5); `ContadorDeLembretes.AtualizarAsync`; `RotulosDeLembrete`.

- [ ] **Step 1: Testes que falham.**
  - Interativos (bUnit):
    - `Tres_grupos_com_h2_e_uma_tabela_por_grupo_no_desktop`: grupos na ordem, grupo vazio ausente, `aj-so-desktop` com uma `table.aj-tabela` por grupo, cartões em `aj-tablet-mobile`.
    - `Vencida_usa_a_classe_de_atrasada` (`aj-tabela__data--atrasada` e `aj-cartao__data--atrasada`).
    - `Marca_Novo_so_nos_novos` (`aj-marca-novo`).
    - `Marcar_todos`: envia `MarcarLembretesVistos` com o `Dia` da lista e os pares mostrados; recarrega; mostra o `Aviso` com `role="status"`; o botão some; pede foco no `h1`; chama o contador.
    - `Sem_novos_nao_mostra_o_botao`; `Vazio`; `Erro_nao_e_vazio`.
  - Web (`AplicacaoDeTeste`): `Cliente_em_notificacoes_cai_em_nao_encontrada`; `Producao_ve_a_pagina`.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois os filtros dos testes novos.
- [ ] **Step 3: Implementar.** `CabecalhoDePagina` com título, subtítulo e a ação; estados "Carregando…", `Aviso` de erro e vazio como em `Atividades.razor`; o título de cada lembrete é o link para `/atividades/{id}`.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~Notificacoes"` e `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~TelasNoDesignSystemTests"`.
- [ ] **Step 5: Commit.** `feat(web): página de notificações com os grupos e o marcar todos`.

### Task 8: Web — quadro do Início e visto pela ficha

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Inicio/QuadroDeNotificacoes.razor`
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Home.razor` (inclui o quadro no topo, para quem não é cliente; não tira cartão nenhum)
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFicha.razor`
- Modify: `TelasNoDesignSystemTests.cs` (`Migradas`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/QuadroDeNotificacoesInterativoTests.cs`, `InicioWebTests.cs`, `AtividadeFichaInterativaTests.cs`

**Interfaces:**
- Consumes: `ListarMeusLembretes`, `MarcarLembretesVistos`, `MarcarLembreteDaAtividadeVisto`; `ContadorDeLembretes`.

- [ ] **Step 1: Testes que falham.**
  - Quadro:
    - `Mostra_no_maximo_cinco_e_Ver_todas_com_o_total`.
    - `Marcar_todos_so_com_todos_os_novos_a_vista`: 4 novos entre os 5 → botão; 6 lembretes com um novo no 6º → sem botão.
    - `Marcar_todos_no_quadro`: aviso `role="status"`, foco no `h2`, contador avisado.
    - `Vazio_sem_Ver_todas`.
    - `Erro_no_quadro_nao_derruba_o_Inicio`: o quadro mostra o `Aviso`, e o resto da `Home` (os cartões de hoje, ou os blocos da #12 e da #13, se já estiverem) continua.
  - `InicioWebTests`: o quadro vem antes dos outros blocos da equipe; o Início do cliente não o tem. Ajuste os testes que hoje contam os blocos do Início.
  - Ficha:
    - `Ficha_marca_o_visto_na_fase_interativa`: depois da carga, envia `MarcarLembreteDaAtividadeVisto(id)` uma vez e chama o contador.
    - `Prerenderizacao_nao_marca` (`AtividadeFichaWebTests`, requisição HTTP sem circuito: o `Despachante` real não recebe a marcação; conferir pela tabela vazia).
    - `Falha_ao_marcar_nao_aparece`.
    - `Ficha_sem_acesso_nao_marca` (Review Focus 3).
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois os filtros dos testes novos.
- [ ] **Step 3: Implementar.** O quadro tem a consulta e os estados próprios (`aj-painel` com cabeçalho, lista `aj-lembretes`). Na ficha, a marcação entra em `OnAfterRenderAsync` depois da primeira carga com sucesso daquele `Id` (uma vez por `Id`), protegida por `try/catch` que engole a falha.
- [ ] **Step 4: Rodar e ver passar.** `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~QuadroDeNotificacoes|FullyQualifiedName~InicioWebTests|FullyQualifiedName~AtividadeFicha"`.
- [ ] **Step 5: Commit.** `feat(web): quadro de notificações no Início e visto ao abrir a ficha`.

### Task 9: Design system e emendas (espera o artifact, a partir de 16/12)

**Files:**
- Modify (cópia do artifact): `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css` (e `tokens.css`, se mudar)
- Modify: `Icone.razor` (o traçado `sino` publicado, se diferente do provisório da Tarefa 6), e os nomes de classe, se o artifact os mudou
- Modify: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`, `docs/superpowers/specs/2026-10-10-migracao-para-o-design-system-design.md` (texto da spec, seção 11)
- Test: `tests/AtividadesJuridicas.UnitTests/ComponentesCssTests.cs` (regras novas que importam: a pílula dentro de `.aj-menu__item`, o selo posicionado sobre o ícone)

**Interfaces:**
- Consumes: as cinco peças da spec, seção 7, publicadas no artifact (ícone, pílula, selo com invólucro do trilho, marca "Novo", quadro compacto).

- [ ] **Step 1: Publicar as peças no artifact do design system** (prévia e regra de uso de cada uma) e sincronizar a cópia do canvas, como manda a seção 4.1 da spec do design system.
- [ ] **Step 2: Copiar** `components/bundle.css` → `componentes.css` (e `tokens.css`); trocar nomes de classe que mudaram.
- [ ] **Step 3: Testes do CSS** em `ComponentesCssTests` e rodar: `dotnet build -m:1`, depois `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~ComponentesCssTests|FullyQualifiedName~AppCssTests|FullyQualifiedName~TelasNoDesignSystemTests"`.
- [ ] **Step 4: Conferir no navegador** em ambiente descartável (desktop 1440, tablet 1024, mobile 390): o menu com a pílula (normal e ativo), o selo no trilho e na barra inferior, a página nas três visões, o quadro do Início, o foco depois de "Marcar todos".
- [ ] **Step 5: Emendas** das duas specs anteriores (texto da spec, seção 11).
- [ ] **Step 6: Suíte inteira** em segundo plano (`dotnet test --no-build --logger "trx;LogFileName=notificacoes.trx"`) e conferir zero falhas.
- [ ] **Step 7: Commit.** `feat(web): notificações no design system; docs: emendas da #11`.
