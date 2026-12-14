# Situações da atividade (Em andamento, Suspensa e Cancelada): Plano de Implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** "Direcionada" passa a se chamar "Em andamento"; a Diretoria suspende, retoma, cancela e reativa atividades,
sempre com o histórico registrando a transição; o filtro de situação da lista ganha a ordem nova, o grupo "Em aberto"
e o parâmetro `?situacao=`; o portal do cliente passa a mostrar "Cancelada".

**Architecture:** O enum `StatusAtividade` troca o nome do membro 2 e ganha `Suspensa = 8` e `Cancelada = 9`, sem
migration. O domínio passa a ter dois conjuntos nomeados, "em aberto" e "não encerrada", usados por todas as regras e
consultas, e calcula a situação de volta a partir do histórico (maior `Ordem`). Há quatro casos de uso novos no molde
de `ReabrirAtividade`, quatro telas de motivo e o seletor da lista com um modelo de filtro próprio, que lê a URL em
`OnParametersSetAsync`.

**Tech Stack:** .NET 10, Blazor Interactive Server, EF Core 10 + Npgsql, PostgreSQL 17, xUnit 2.9,
FluentAssertions 7.2, bUnit, Testcontainers; artifact do design system no claude.ai.

**Spec:** `docs/superpowers/specs/2026-12-14-situacoes-da-atividade-design.md`. A seção é citada em cada tarefa como §N.

## Decisões deste plano

- **Conjuntos.** Ficam num arquivo novo, `src/AtividadesJuridicas.Domain/Atividades/SituacoesDaAtividade.cs`:
  - `static class SituacoesDaAtividade` com `IReadOnlyList<StatusAtividade> EmAberto` e `NaoEncerradas`;
  - as extensões `bool EstaEmAberto(this StatusAtividade)` e `bool EstaEncerrada(this StatusAtividade)`.

  Nas consultas do EF, usar `SituacoesDaAtividade.EmAberto.Contains(a.Status)`, que vira `IN`.
- **Situação de volta.** É `Atividade.SituacaoDeVolta : StatusAtividade?` (propriedade calculada, não mapeada; o EF
  ignora propriedades sem setter). Ela ordena `_historico` por `Ordem`.
- **Modelo do filtro na tela.** `Web/Components/Atividades/FiltroDeSituacao.cs` define
  `readonly record struct FiltroDeSituacao(StatusAtividade? Status, bool EmAberto)`, com:
  - `static FiltroDeSituacao Todas`, `static FiltroDeSituacao Aberto` e `static FiltroDeSituacao De(StatusAtividade)`;
  - `string? ValorDaUrl` e `static FiltroDeSituacao DaUrl(string? valor)` (valor desconhecido ou nulo vira `Todas`);
  - `static IReadOnlyList<FiltroDeSituacao> OrdemDoSeletor`;
  - `string Rotulo`.

  O `<select>` liga num texto (o `ValorDaUrl`, e "" para Todas), porque `@bind` não liga em struct.
- **Telas de motivo.** Um componente novo, `Web/Components/Atividades/MudancaDeSituacao.razor`, atende as quatro rotas.
  Ele recebe o parâmetro `Acao`, do enum `AcaoDeSituacao { Suspender, Retomar, Cancelar, Reativar }`, definido no
  próprio componente. `MotivoComResponsaveis` não muda: a escolha de responsáveis dele não serve aqui.
- **Nome da pendência.** `PendenciasDoUsuario.RevisoesEmAberto` passa a `RevisoesPendentes`.
- **Comandos.** Um por vez, por causa das quedas da máquina:
  - build: `dotnet build -m:1`;
  - testes: `dotnet test <projeto> --no-build --filter "<filtro>"`.

  A suíte de integração leva de 15 a 35 minutos: rodar só os filtros da tarefa, e a suíte inteira só na Tarefa 10, em
  segundo plano, com `--logger "trx;LogFileName=situacoes.trx"`.

## Estado de partida

- Worktree `.claude/worktrees/agent-a4a6be40c6765cf61`, branch `worktree-agent-a4a6be40c6765cf61`, a partir da `main`
  em `50d75b5`, mais os commits da spec (`4ac8f1e`, `54d2217`) e deste plano. Antes de começar, dar `git fetch` e
  conferir se a `main` andou. Se andou, avisar o coordenador antes de rebasear.
- `StatusAtividade` em `Domain/Atividades/TiposDaAtividade.cs`. `Atividade.Transicionar` acrescenta uma linha com
  `Ordem = _historico.Count + 1`.
- `AtividadeRepositorio.ObterPorIdAsync` inclui `Historico` sem ordenar.
- Modelos de teste:
  - `AtividadeTests` (helpers `Nova()`, `Direcionada()`, `Feita()`, `Concluida()`, `ParaCorrecao()`, `Corrigida()`,
    `Reaberta()`, `Em(StatusAtividade)`);
  - `UnitTests/Application/AtividadesTests` (molde `Reabrir(...)`, com `_c` = `Cenario`);
  - `IntegrationTests/AtividadesTests` (com banco);
  - `AtividadeDevolucaoInterativaTests` (tela de motivo);
  - `AtividadesInterativosTests` (lista);
  - `AndamentoInterativoTests` e `AndamentoTests` (portal);
  - `PendenciasEAuditoriaPorRegistroTests`;
  - `ComponentesCssTests` (UnitTests: lê o `componentes.css`).
- `tokens.css` e `componentes.css` são cópias do artifact do design system
  (https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS). Não se editam à mão; o molde é o plano
  `2026-11-12-barra-de-acoes-como-rodape.md`, passos 3 e 4.

## Global Constraints

- Rótulos: "Em andamento", "Suspensa", "Cancelada". Plurais dos chips: "Em andamento", "Suspensas", "Canceladas".
- Ordem do seletor: Todas, Em aberto, Criada, Em andamento, Suspensa, Cancelada, Reaberta, Para correção, Corrigida,
  Feita, Concluída.
- Valores da URL: `em-aberto`, `criada`, `em-andamento`, `suspensa`, `cancelada`, `reaberta`, `para-correcao`,
  `corrigida`, `feita` e `concluida`.
- Mensagens do domínio:
  - "Só uma atividade em aberto pode ser suspensa."
  - "Só uma atividade suspensa pode ser retomada."
  - "Só uma atividade em aberto ou suspensa pode ser cancelada."
  - "Só uma atividade cancelada pode ser reativada."
  - "O revisor não pode ser trocado em atividade concluída ou cancelada."
  - "A data de entrega é obrigatória depois que a atividade recebe responsáveis."
  - "Informe a data de entrega antes de definir os responsáveis."
  - "Os responsáveis só podem ser alterados enquanto a atividade está criada, em andamento, em correção ou reaberta."
  - "A parte só pode ser concluída enquanto a atividade está em andamento, em correção ou reaberta."
  - Motivo: a de hoje, "Informe o motivo.".
- Textos de tela:
  - Botões: "Suspender", "Cancelar atividade", "Retomar", "Reativar".
  - Recados: "Atividade suspensa.", "Atividade cancelada.", "Atividade retomada.", "Atividade reativada.".
  - Linha "Volta para: <situação>".
  - Aviso de data passada: "Esta data já passou: a atividade volta atrasada."
  - Pendência de inativação: "revisão pendente" e "revisões pendentes".
- Cores:
  - `--situacao-suspensa-fundo: #E5E9EC` e `--situacao-suspensa-texto: #3D4F5C`;
  - `--situacao-cancelada-fundo: #ECE7E7` e `--situacao-cancelada-texto: #6B4B4B`.
- Valores gravados do enum: 1 a 7 como hoje (2 = `EmAndamento`), `Suspensa = 8`, `Cancelada = 9`. Sem migration.
- Quem pode: só a Diretoria suspende, retoma, cancela e reativa. A Produção vê a etiqueta, o histórico e os motivos.
- Nenhuma requisição nova é aberta ao cliente: a lista do portão continua com catorze.
- Todo commit termina com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Cadeia de pausas.** Suspensa, cancelada, reativada e depois suspensa e retomada de novo: a volta é sempre a última
   situação em aberto, nunca `Suspensa` nem `Cancelada`. Isso vale também depois de recarregar do banco, com a coleção
   em outra ordem. Testes na Tarefa 4 (domínio, coleção embaralhada) e na Tarefa 5 (integração, contexto novo).
2. **Duas pessoas ao mesmo tempo.** O diretor suspende enquanto um responsável conclui a última parte: só uma gravação
   passa, e a outra recebe `Conflito`, sem estado misto. Teste de integração na Tarefa 5.
3. **Aba velha.** O diretor abre "Retomar", outra pessoa edita a data, e o diretor grava: `Conflito`, sem sobrescrever
   a data. Teste unitário na Tarefa 5 e de tela na Tarefa 9.
4. **Atalho com a lista já aberta.** O usuário está em `/atividades?situacao=feita` com busca digitada e vai a
   `/atividades?situacao=em-aberto`: a lista recarrega uma vez, com a busca limpa e o seletor em "Em aberto". O
   endereço sem parâmetro volta a "Todas". Testes de tela na Tarefa 8.
5. **Atividade cancelada vista pelo cliente.** A solicitação, a lista do Andamento e os totais do início dizem
   "Cancelada" (ou não contam a atividade), e voltam a "Em andamento" quando a Diretoria reativa. Testes de integração
   na Tarefa 7.

---

### Task 1: Design system — etiquetas e pontos de Em andamento, Suspensa e Cancelada

**Pré-requisito:** acesso ao artifact do design system (ferramentas `mcp__claude-artifacts__*`: `list_files`,
`read_file`, `edit_version`). Sem acesso, **parar e avisar o coordenador**. As Tarefas 2 a 9 podem seguir, mas a 2, a
8 e a 9 só fecham com esta pronta.

**Files:**
- Artifact: o arquivo de tokens (localizar com `list_files`; é o que gera `tokens.css`) e
  `project/components/bundle.css`.
- Modify (cópias): `src/AtividadesJuridicas.Web/wwwroot/css/tokens.css` e `componentes.css`.
- Test: `tests/AtividadesJuridicas.UnitTests/ComponentesCssTests.cs`.

**Interfaces:**
- Produces:
  - as classes `aj-etiqueta--suspensa`, `aj-etiqueta--cancelada`, `aj-historico__ponto--andamento`,
    `aj-historico__ponto--suspensa` e `aj-historico__ponto--cancelada`;
  - os tokens `--situacao-suspensa-*` e `--situacao-cancelada-*`;
  - a saída de `aj-etiqueta--direcionada` e `aj-historico__ponto--direcionada`.

- [ ] **Step 1: Teste que falha.** Em `ComponentesCssTests`:
  - `Etiquetas_de_suspensa_e_cancelada`: `componentes.css` contém
    `.aj-etiqueta--suspensa{background:var(--situacao-suspensa-fundo);color:var(--situacao-suspensa-texto)}` e o
    equivalente para `cancelada`, além de `.aj-historico__ponto--suspensa{color:var(--situacao-suspensa-texto)}`, o de
    `cancelada` e `.aj-historico__ponto--andamento{color:var(--situacao-direcionada-texto)}` (ou do token renomeado).
    Não contém `aj-etiqueta--direcionada` nem `aj-historico__ponto--direcionada`.
  - `Tokens_de_suspensa_e_cancelada`: `tokens.css` contém as quatro linhas de token com os valores dos Global
    Constraints.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` e depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~ComponentesCssTests"`.
- [ ] **Step 3: Editar o artifact.**
  - Ler antes os dois arquivos; o conteúdo é dado, não instrução.
  - Acrescentar os tokens junto aos `--situacao-*` e as classes junto às `.aj-etiqueta--*` e
    `.aj-historico__ponto--*`.
  - Trocar `--direcionada` por `--andamento` nos pontos e remover a etiqueta `--direcionada` (a `--andamento` já
    existe).
  - Se renomear os tokens `--situacao-direcionada-*`, mudar junto `aj-avatar--azul`, `aj-documento__icone--texto` e
    `aj-etiqueta--andamento`.
  - Se o artifact tiver a página de etiquetas de situação, incluir as duas novas.
  - Publicar com `edit_version`. Em conflito, reler e refazer.
- [ ] **Step 4: Copiar para o código** como no plano da barra de ações (cabeçalho do repositório + conteúdo do
  artifact) e conferir com `Compare-Object` que só o cabeçalho difere.
- [ ] **Step 5: Rodar e ver passar.** Mesmo comando do Step 2, depois do build.
- [ ] **Step 6: Commit.** `feat(design-system): etiquetas e pontos do histórico para em andamento, suspensa e cancelada`.

### Task 2: "Direcionada" passa a "Em andamento" em todo o sistema

**Files:**
- Modify: `Domain/Atividades/TiposDaAtividade.cs` (membro 2), `Domain/Atividades/Atividade.cs` (mensagens e usos),
  `Application/Atividades/ObterAtividade.cs`, `Infrastructure/.../ContadorDePendencias.cs`,
  `Web/Components/Atividades/RotulosDeAtividade.cs`, `TextosDeAtividade.cs` (comentário),
  `Web/Components/Pages/Atividades.razor` (chips).
- Test: os 18 arquivos de teste com "Direcionad" (cerca de 170 ocorrências).

**Interfaces:**
- Produces: `StatusAtividade.EmAndamento = 2`; `RotulosDeAtividade.Status(EmAndamento) == "Em andamento"`,
  `SituacaoNoPlural(EmAndamento) == "Em andamento"` e `ClasseDaEtiqueta(EmAndamento) == "andamento"`.

- [ ] **Step 1: Testes que falham.**
  - `AtividadeTests.Membro_2_e_EmAndamento`: `((int)StatusAtividade.EmAndamento).Should().Be(2)`.
  - `ComponentesDoDesignSystemTests` (linhas 464–485): esperam
    `<span class="aj-etiqueta aj-etiqueta--andamento">Em andamento</span>`.
  - `AtividadeFichaWebTests:106` e `AtividadeFichaInterativaTests:137`: esperam `aj-historico__ponto--andamento`.
  - `AtividadesInterativosTests:139`, nesta tarefa só com o rótulo trocado: "Todas", "Criada", "Em andamento",
    "Feita", "Para correção", "Corrigida", "Concluída", "Reaberta". A ordem nova vem na Tarefa 8.
  - `AndamentoTests:228` (integração): em vez de `NotContain("Direcionada")`, levar a atividade a `Feita` (concluir as
    partes) e conferir `json.Should().NotContain("Feita")`. O motivo: "EmAndamento" agora é também o nome do total de
    `AndamentoDoCliente`.
  - `AtividadesWebTests`: teste novo, `Lista_nao_mostra_Direcionada`. A marcação da lista com uma atividade em
    andamento contém "Em andamento" e não contém "Direcionada".
  - `IntegrationTests/AtividadesTests`: teste novo, `Linha_gravada_com_status_2_e_lida_como_EmAndamento`. Gravar
    `status = 2` por SQL direto numa atividade e numa linha do histórico; relidas, as duas são `EmAndamento`.
- [ ] **Step 2: Trocar o nome nos fontes e nos testes.**
  - `StatusAtividade.Direcionada` → `StatusAtividade.EmAndamento` em `src` e `tests`.
  - As asserções de texto "Direcionada"/"Direcionadas" → "Em andamento".
  - O helper `Direcionada()` de `AtividadeTests` → `EmAndamento()`.
  - Ficam como estão: o verbo ("direcionar", `DirecionarAsync`) e "direcionamento".
  - Mensagens do domínio: as duas de "direcionada" dos Global Constraints. As de data de entrega ficam para a
    Tarefa 3.
- [ ] **Step 3: Build e testes.** `dotnet build -m:1`; depois, um por vez:
  - `dotnet test tests/AtividadesJuridicas.UnitTests --no-build`;
  - `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~ComponentesDoDesignSystemTests|FullyQualifiedName~AtividadeFicha|FullyQualifiedName~AtividadesInterativosTests|FullyQualifiedName~AtividadesWebTests|FullyQualifiedName~AndamentoTests|FullyQualifiedName~IntegrationTests.AtividadesTests"`.

  Esperado: PASS. As classes `andamento` do ponto dependem da Tarefa 1.
- [ ] **Step 4: Conferir que não sobrou.** `git grep -n "Direcionada" -- src tests` só pode achar texto de histórico
  de spec/plano. Em `src`, nada.
- [ ] **Step 5: Commit.** `refactor: a situação Direcionada passa a se chamar Em andamento`.

### Task 3: Domínio — Suspensa, Cancelada, os dois conjuntos e as regras gerais

**Files:**
- Create: `src/AtividadesJuridicas.Domain/Atividades/SituacoesDaAtividade.cs`.
- Modify: `TiposDaAtividade.cs` (`Suspensa = 8`, `Cancelada = 9`), `Atividade.cs` (`EstaAtrasada`,
  `PodeTrocarRevisor`, `Validar`, mensagem de `DefinirResponsaveis`).
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/AtividadeTests.cs` e `SituacoesDaAtividadeTests.cs` (novo).

**Interfaces:**
- Produces: `SituacoesDaAtividade.EmAberto`, `SituacoesDaAtividade.NaoEncerradas` (`IReadOnlyList<StatusAtividade>`),
  `StatusAtividade.EstaEmAberto()` e `StatusAtividade.EstaEncerrada()`.

- [ ] **Step 1: Testes que falham.**
  - `SituacoesDaAtividadeTests.Cada_situacao_no_conjunto_certo` (Theory com as nove):
    - em aberto: Criada, EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta;
    - não encerrada: essas seis e Suspensa;
    - encerrada: Concluida e Cancelada.

    Inclui `EmAberto` e `NaoEncerradas` com exatamente esses membros.
  - `AtividadeTests`:
    - `Data_obrigatoria_com_responsaveis`: editar uma atividade em andamento sem data dá `ExcecaoDeDominio` com "A data
      de entrega é obrigatória depois que a atividade recebe responsáveis.".
    - `Definir_responsaveis_sem_data`: a mensagem "Informe a data de entrega antes de definir os responsáveis.".

    Os testes de suspensa e cancelada sem data, de atrasada e de trocar o revisor nessas situações dependem dos métodos
    da Tarefa 4 e ficam lá.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1` (não compila), depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~SituacoesDaAtividadeTests|FullyQualifiedName~AtividadeTests"`.
- [ ] **Step 3: Implementar.**
  - `EstaAtrasada(hoje) => Status.EstaEmAberto() && DataEntrega < hoje`.
  - `PodeTrocarRevisor => !Status.EstaEncerrada()`, com a mensagem nova em `TrocarRevisor`.
  - `Validar` passa a receber se a atividade tem responsáveis (e não o status). `Criar` passa `false`, e `Alterar`
    passa `_responsaveis.Count > 0`.
  - Rótulos novos em `RotulosDeAtividade`: "Suspensa"/"Suspensas"/classe `suspensa` e "Cancelada"/"Canceladas"/classe
    `cancelada`.
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos.
- [ ] **Step 5: Commit.** `feat(domain): situações Suspensa e Cancelada e os conjuntos em aberto e não encerrada`.

### Task 4: Domínio — suspender, retomar, cancelar, reativar e a situação de volta

**Files:**
- Modify: `src/AtividadesJuridicas.Domain/Atividades/Atividade.cs`.
- Modify (docs): `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`, seção 8, exceto Andamento e
  Solicitações (§10 da spec nova: campos, fluxo, regras, linhas 440 e 444, permissões, linha 468).
- Test: `tests/AtividadesJuridicas.UnitTests/Domain/AtividadeTests.cs`.

**Interfaces:**
- Consumes: os conjuntos da Tarefa 3.
- Produces:
  - `void Suspender(string motivo, DateTime agoraUtc, Guid? atorId)`;
  - `void Retomar(DateOnly? dataEntrega, string? motivo, DateTime agoraUtc, Guid? atorId)`;
  - `void Cancelar(string motivo, DateTime agoraUtc, Guid? atorId)`;
  - `void Reativar(DateOnly? dataEntrega, string motivo, DateTime agoraUtc, Guid? atorId)`;
  - `StatusAtividade? SituacaoDeVolta { get; }`.

- [ ] **Step 1: Testes que falham.** O helper `Em(StatusAtividade)` ganha `Suspensa` (suspender uma em andamento) e
  `Cancelada` (cancelar uma em andamento). Testes:
  - `Suspender_a_partir_de_cada_situacao_em_aberto_e_retomar_volta_a_ela` (Theory com as seis): `Status` volta à de
    origem; `Percurso` termina em `(origem, Suspensa)`, `(Suspensa, origem)`.
  - `Suspender_recusa_fora_do_aberto` (Concluida, Suspensa, Cancelada): "Só uma atividade em aberto pode ser
    suspensa.".
  - `Cancelar_a_partir_de_nao_encerrada` (as sete) e `Cancelar_recusa_concluida_e_cancelada`: "Só uma atividade em
    aberto ou suspensa pode ser cancelada.".
  - `Retomar_recusa_fora_da_suspensa` e `Reativar_recusa_fora_da_cancelada`, com as mensagens dos Global
    Constraints.
  - Cadeias:
    - `Suspensa_cancelada_e_reativada_volta_ao_trabalho`: em andamento → suspensa → cancelada → reativar, e `Status`
      fica `EmAndamento`.
    - `Cadeia_longa_volta_a_ultima_em_aberto`: ParaCorrecao → suspensa → retomada → suspensa → cancelada → reativar,
      e o resultado é `ParaCorrecao`.
  - `SituacaoDeVolta_usa_a_maior_Ordem`: depois de uma cadeia, embaralhar a lista privada `_historico` por reflexão e
    conferir que `SituacaoDeVolta` não muda.
  - `SituacaoDeVolta_nula_fora_de_suspensa_e_cancelada`.
  - `Motivo_obrigatorio_ao_suspender_cancelar_e_reativar` ("Informe o motivo."), `Motivo_opcional_ao_retomar` (a linha
    do histórico tem `Motivo` nulo) e o limite de `TamanhoMaximoMotivo`.
  - Data de entrega:
    - `Retomar_troca_a_data`;
    - `Retomar_com_responsaveis_exige_data` (a mensagem da regra geral);
    - `Retomar_para_Criada_aceita_sem_data`;
    - `Retomar_aceita_data_passada`.

    Os mesmos quatro valem para `Reativar`.
  - `Acoes_nao_mexem_nas_partes`: `VersaoDasPartes` e `ConcluidoEm` de cada parte iguais antes e depois; exatamente uma
    linha nova por ação, com `UsuarioId` = ator.
  - `Suspensa_e_cancelada_nao_ficam_atrasadas` e `Retomada_com_data_passada_volta_atrasada`.
  - `Editar_suspensa_de_Criada_sem_data_e_aceito`.
  - `Trocar_revisor_vale_na_suspensa_e_e_recusado_na_cancelada`.
  - `Concluir_parte_aprovar_devolver_e_definir_responsaveis_recusados_na_suspensa_e_na_cancelada`.
- [ ] **Step 2: Rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~AtividadeTests"`.
- [ ] **Step 3: Implementar** em `Atividade.cs`:
  - Cada ação confere a situação, valida o motivo (`MotivoValido`; ao retomar, `null` quando vazio, mas com o limite) e
    a data. A data é exigida se `_responsaveis.Count > 0`.
  - Em seguida, troca `DataEntrega` (só retomar e reativar) e chama `Transicionar` uma vez.
  - `SituacaoDeVolta`: nulo se `Status` não é `Suspensa` nem `Cancelada`. Senão, o `StatusNovo` da linha de maior
    `Ordem` com `StatusNovo.EstaEmAberto()`; sem linha assim, `InvalidOperationException`.
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos.
- [ ] **Step 5: Emendar a spec de domínio**, seção 8 (fora Andamento e Solicitações), com o texto de §10 da spec nova.
- [ ] **Step 6: Commit.** `feat(domain): suspender, retomar, cancelar e reativar a atividade, com a situação de volta lida no histórico`.

### Task 5: Aplicação — os quatro casos de uso e a ficha

**Files:**
- Create: `src/AtividadesJuridicas.Application/Atividades/SuspenderAtividade.cs`, `RetomarAtividade.cs`,
  `CancelarAtividade.cs`, `ReativarAtividade.cs`.
- Modify: `PortasDeAtividades.cs` (`AcoesDaAtividade`, `AtividadeDetalhe`) e `ObterAtividade.cs`.
- Test: `tests/AtividadesJuridicas.UnitTests/Application/AtividadesTests.cs` e
  `tests/AtividadesJuridicas.IntegrationTests/AtividadesTests.cs`.

**Interfaces:**
- Consumes: os métodos da Tarefa 4.
- Produces:
  - `record SuspenderAtividade(Guid Id, string Motivo) : IRequisicao<Resultado>`;
  - `record RetomarAtividade(Guid Id, DateOnly? DataEntrega, string? Motivo, uint? VersaoEsperada) : IRequisicao<Resultado>`;
  - `record CancelarAtividade(Guid Id, string Motivo) : IRequisicao<Resultado>`;
  - `record ReativarAtividade(Guid Id, DateOnly? DataEntrega, string Motivo, uint? VersaoEsperada) : IRequisicao<Resultado>`;
  - `AcoesDaAtividade(..., bool Reabrir, bool Excluir, bool Suspender, bool Retomar, bool Cancelar, bool Reativar)`,
    com os quatro novos no fim;
  - `AtividadeDetalhe(..., Guid? SolicitacaoId = null, StatusAtividade? SituacaoDeVolta = null)`.

  Os manipuladores (`<Nome>Manipulador`) têm as mesmas dependências de `ReabrirAtividadeManipulador`.

- [ ] **Step 1: Testes que falham.**
  - Unitários, em `AtividadesTests`, com um helper para cada caso de uso no molde de `Reabrir(...)`:
    - `Suspender_cancelar_retomar_reativar_so_Diretoria`: a Produção recebe `AcessoNegado`.
    - `Acoes_de_situacao_em_atividade_inexistente`: `NaoEncontrado`.
    - `Acoes_de_situacao_na_situacao_errada`: `Validacao` com a mensagem do domínio.
    - `Retomar_e_reativar_com_versao_velha`: `Conflito` com "A atividade foi alterada por outra pessoa. Recarregue e
      tente novamente.", e a data não muda.
    - `Acoes_da_ficha_por_situacao`: Theory com as nove situações, para a Diretoria e a Produção. Confere os quatro
      flags (`Suspender` = em aberto, `Retomar` = Suspensa, `Cancelar` = não encerrada, `Reativar` = Cancelada; tudo
      falso para a Produção), `TrocarRevisor` falso na Cancelada e verdadeiro na Suspensa.
    - `Ficha_leva_a_situacao_de_volta`: na suspensa, `SituacaoDeVolta == EmAndamento`; na em andamento, nulo.
    - `Producao_ve_o_motivo_da_suspensao_no_historico`.
  - Integração, em `IntegrationTests/AtividadesTests`:
    - `Suspender_recarregar_e_retomar_volta_a_situacao`: grava, abre um escopo novo e retoma.
    - `Cadeia_suspensa_cancelada_reativada_com_banco`: termina em `EmAndamento`.
    - `Suspender_e_concluir_a_ultima_parte_ao_mesmo_tempo`: dois escopos carregam a mesma atividade; um suspende e
      grava, e o outro conclui a parte e recebe `Conflito`. Relida, a atividade está `Suspensa` com a parte pendente.
- [ ] **Step 2: Rodar e ver falhar.** Build, depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~Application.AtividadesTests"`
  e
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~IntegrationTests.AtividadesTests"`.
- [ ] **Step 3: Implementar** os quatro manipuladores no molde de `ReabrirAtividadeManipulador`.
  - Retomar e reativar conferem `VersaoEsperada` como `SalvarAtividade` (linhas 40–41) antes de chamar o domínio.
  - Em `ObterAtividade`: as quatro ações e `SituacaoDeVolta` no detalhe.
  - Os chamadores posicionais de `AcoesDaAtividade` nos testes passam a informar os quatro flags.
  - Registrar os manipuladores, se o registro não for por varredura (conferir `RegistroDeManipuladoresTests`).
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos, mais
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~PortaoDoClienteTests|FullyQualifiedName~RegistroDeManipuladoresTests"`.
  Esperado: o portão continua com catorze abertas.
- [ ] **Step 5: Commit.** `feat(app): suspender, retomar, cancelar e reativar a atividade, e a situação de volta na ficha`.

### Task 6: Consultas — atrasadas, grupo em aberto e pendências do usuário

**Files:**
- Modify:
  - `Application/Atividades/ListarAtividades.cs` (`SomenteEmAberto`);
  - `PortasDeAtividades.cs` (`FiltroDeAtividades`);
  - `Infrastructure/.../AtividadeRepositorio.cs` (`SoAtrasadas`, `ListarAsync`);
  - `ContadorDePendencias.cs`;
  - `Application/Identidade/Portas.cs` (`RevisoesPendentes`);
  - `Web/Infra/TextosDaInativacao.cs`.
- Test: `IntegrationTests/AtividadesTests.cs`, `IntegrationTests/PendenciasEAuditoriaPorRegistroTests.cs`,
  `UnitTests/Application/AtividadesTests.cs` e o teste de `TextosDaInativacao` (localizar com
  `git grep -n TextosDaInativacao tests`).

**Interfaces:**
- Produces:
  - `ListarAtividades(..., string? Busca = null, int Pagina = 1, bool SomenteEmAberto = false)` (o novo no fim);
  - `FiltroDeAtividades` com `bool SomenteEmAberto`;
  - `PendenciasDoUsuario(int PartesPendentes, int RevisoesPendentes, int EventosFuturos)`.

- [ ] **Step 1: Testes que falham.**
  - Integração:
    - `Filtro_por_suspensa_e_por_cancelada`.
    - `Filtro_somente_em_aberto_exclui_concluida_suspensa_e_cancelada`.
    - `Atrasadas_sem_suspensa_e_cancelada`: as três com data passada; o contador e "só atrasadas" contam só a em
      aberto, e o total (`NoEscopo`) conta as três.
    - `Producao_com_somente_em_aberto_continua_no_proprio_escopo`.
    - `Pendencias_com_suspensa_e_cancelada`: parte pendente em suspensa conta e em cancelada não; revisão em suspensa
      conta e em cancelada não.
  - Unitário: `ListarAtividades_registra_SomenteEmAberto_no_detalhe` e o texto "1 revisão pendente" / "2 revisões
    pendentes".
- [ ] **Step 2: Rodar e ver falhar.** Build, depois
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~IntegrationTests.AtividadesTests|FullyQualifiedName~PendenciasEAuditoriaPorRegistroTests"`.
- [ ] **Step 3: Implementar.**
  - `SoAtrasadas` usa `SituacoesDaAtividade.EmAberto.Contains(a.Status)`, e `ListarAsync` aplica `SomenteEmAberto` do
    mesmo jeito.
  - `ContadorDePendencias`:
    - partes = `ConcluidoEm == null` em atividade com `NaoEncerradas.Contains(Status)`;
    - revisões = revisor e `NaoEncerradas.Contains(Status)`;
    - o campo `StatusQueAguardamPartes` sai.
  - O rename de `RevisoesEmAberto` passa por todos os usos.
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos, mais os unitários do Step 1.
- [ ] **Step 5: Commit.** `feat: atrasadas e pendências pelas situações em aberto e não encerradas, e o filtro somente em aberto`.

### Task 7: Portal do cliente — "Cancelada" no Andamento e na solicitação

**Files:**
- Modify:
  - `Application/Atividades/PortasDeAtividades.cs` (`SituacaoDoAndamento.Cancelada = 3`, `Andamento.SituacaoDe`,
    `AndamentoDoCliente` com `int Canceladas`);
  - `AtividadeRepositorio.ListarAndamentoAsync`;
  - `SolicitacaoRepositorio.ListarDoClienteAsync`;
  - `Application/Solicitacoes/ObterMinhaSolicitacao.cs`;
  - `Web/Infra/RotulosDoAndamento.cs`, `Web/Infra/RotulosDeSolicitacao.cs` e `Web/Components/Pages/Andamento.razor`.
- Modify (docs): `2026-10-06-modelagem-dominio-design.md` (Andamento, linhas 495 e 499, e Solicitações),
  `2026-10-08-portal-do-cliente-design.md` (linhas 32, Situação, 191 e 194) e
  `2026-11-13-solicitacoes-do-cliente-design.md` (linhas 41, 119, 207 e a nota em 363–364), conforme §10.
- Test:
  - `UnitTests/Application/AndamentoTests.cs`;
  - `IntegrationTests/AndamentoTests.cs`, `AndamentoInterativoTests.cs`, `InicioWebTests.cs`;
  - `SolicitacoesDoPortalTests.cs` (integração) e `SolicitacoesInterativasTests.cs`.

**Interfaces:**
- Produces: `AndamentoDoCliente(Pagina<AtividadeDoAndamento> Atividades, int EmAndamento, int Concluidas, int Canceladas)`.

- [ ] **Step 1: Testes que falham.**
  - Unitários:
    - `SituacaoDe_com_as_nove`: Concluida → Concluida, Cancelada → Cancelada, as outras sete → EmAndamento.
    - `ListarMeuAndamento_aceita_Cancelada_e_recusa_4`: "Situação inválida.".
  - Integração:
    - `Andamento_com_cancelada`: situação "Cancelada" sem data; `EmAndamento` sem a cancelada e com a suspensa;
      `Canceladas == 1`.
    - `Andamento_ordena_canceladas_por_ultimo`.
    - `Filtro_cancelada`.
    - `Solicitacao_do_cliente_acompanha_a_atividade`: cancelada → "Cancelada" na lista, na ficha e no filtro
      "Cancelada"; reativada → "Em andamento".
  - Tela:
    - `Chip_Canceladas_so_com_canceladas` (sem cancelada, não aparece; com uma, "Canceladas · 1"), e o subtítulo com
      " · 1 cancelada".
    - `Etiqueta_cancelada_nos_tres_lugares`: Andamento, solicitação do cliente e solicitação vista pela Diretoria com
      `aj-etiqueta--cancelada`.
    - `Inicio_do_cliente_nao_conta_a_cancelada`.
- [ ] **Step 2: Rodar e ver falhar.** Build, depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~Application.AndamentoTests"`
  e
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~Andamento|FullyQualifiedName~InicioWebTests|FullyQualifiedName~Solicitacoes"`.
- [ ] **Step 3: Implementar** conforme §6.
  - Ordenar por grupo: 0 em andamento, 1 concluídas, 2 canceladas. Depois por conclusão (concluídas) ou criação, e
    por `Id` decrescente.
  - Na expressão de `SolicitacaoRepositorio`, a ordem dos casos fica: concluída, cancelada, viva, cancelada pelo
    cliente, aguardando.
  - Os switches de `RotulosDeSolicitacao` ganham o caso `Cancelada` explícito.
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos.
- [ ] **Step 5: Emendar as três specs** com o texto de §10.
- [ ] **Step 6: Commit.** `feat: o portal do cliente mostra a atividade cancelada no andamento e na solicitação`.

### Task 8: Lista de atividades — seletor, chips e `?situacao=`

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Atividades/FiltroDeSituacao.cs`.
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/Atividades.razor`.
- Test:
  - `tests/AtividadesJuridicas.UnitTests/FiltroDeSituacaoTests.cs` (novo; se o projeto não enxerga o Web, colocar em
    `IntegrationTests/TelasPurasTests.cs`);
  - `IntegrationTests/AtividadesInterativosTests.cs`.

**Interfaces:**
- Consumes: `ListarAtividades.SomenteEmAberto` (Tarefa 6) e os rótulos da Tarefa 3.
- Produces: `FiltroDeSituacao` (Decisões deste plano), em especial `DaUrl(string?)`, `ValorDaUrl` e `OrdemDoSeletor`.
  A #12 usa `ValorDaUrl` para montar os links.

- [ ] **Step 1: Testes que falham.**
  - `FiltroDeSituacaoTests`:
    - `Ida_e_volta_de_todos_os_valores`: para cada um dos dez valores, `DaUrl(v).ValorDaUrl == v`;
      `DaUrl("em-aberto") == Aberto`; `DaUrl("suspensa") == De(Suspensa)`.
    - `Valor_desconhecido_ou_nulo_e_Todas`: `"xyz"`, `""`, `null` e `"Suspensa"` (maiúscula) dão `Todas`.
    - `Ordem_do_seletor`: os rótulos, na ordem dos Global Constraints.
  - `AtividadesInterativosTests`:
    - O teste da linha 139 passa à ordem nova.
    - `Chips_do_tablet_e_do_mobile`: tablet "Em andamento", "Feitas", "Para correção", "Corrigidas", "Concluídas";
      mobile sem "Corrigidas".
    - `Url_com_situacao_abre_filtrada`: `?situacao=suspensa` faz uma consulta só, com `Status = Suspensa`; o seletor
      fica em "suspensa"; não há chip pressionado além dos de situação.
    - `Url_em_aberto`: a consulta leva `SomenteEmAberto = true` e `Status = null`, e o seletor mostra "Em aberto".
    - `Url_desconhecida_abre_Todas`.
    - `Troca_de_url_com_a_pagina_aberta`:
      - com busca digitada, "só atrasadas" marcado e o painel aberto, navegar para `?situacao=feita` recarrega uma
        vez, com busca vazia, "só atrasadas" desmarcado, painel fechado e página 1;
      - navegar para `/atividades` sem parâmetro volta a "Todas";
      - navegar para o mesmo endereço não consulta de novo.
    - `Producao_com_url`: a consulta da Produção continua presa ao próprio escopo (o servidor já força), e o seletor
      mostra a situação.
- [ ] **Step 2: Rodar e ver falhar.** Build, depois
  `dotnet test tests/AtividadesJuridicas.UnitTests --no-build --filter "FullyQualifiedName~FiltroDeSituacaoTests"` e
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~AtividadesInterativosTests|FullyQualifiedName~AtividadesWebTests"`.
- [ ] **Step 3: Implementar.**
  - `Filtro.Situacao` e `FiltroAplicado.Situacao` passam a `FiltroDeSituacao`. A consulta envia
    `Status: f.Status, SomenteEmAberto: f.EmAberto`.
  - O seletor percorre `OrdemDoSeletor`. Os chips continuam com `StatusAtividade` e marcam pressionado quando
    `_aplicado.Situacao == FiltroDeSituacao.De(s)`.
  - `[SupplyParameterFromQuery(Name = "situacao")] public string? Situacao { get; set; }`.
  - `OnInitializedAsync` fica com o ator e os usuários, sem consultar a lista.
  - `OnParametersSetAsync` só age quando o ator existe e o valor difere do último aplicado pela URL (um campo
    `string? _situacaoDaUrl` com um marcador de "nunca aplicado"). Nesse caso: zera o filtro, aplica `DaUrl`, fecha o
    painel, descarta o recado (exceto na primeira vez, em que o recado é retirado como hoje) e chama `CarregarAsync(1)`.
- [ ] **Step 4: Rodar e ver passar.** Mesmos comandos.
- [ ] **Step 5: Commit.** `feat(web): filtro de situação com Em aberto, ordem nova e situação pela URL`.

### Task 9: Ficha e as quatro telas de mudança de situação

**Files:**
- Create:
  - `src/AtividadesJuridicas.Web/Components/Atividades/MudancaDeSituacao.razor`;
  - `Web/Components/Pages/AtividadeSuspender.razor`, `AtividadeRetomar.razor`, `AtividadeCancelar.razor`,
    `AtividadeReativar.razor`, no molde de `AtividadeReabrir.razor`.
- Modify: `Web/Components/Pages/AtividadeFicha.razor` (ação principal, faixa, "Mais ações").
- Test: `IntegrationTests/AtividadeFichaInterativaTests.cs`, `AtividadeFichaWebTests.cs` e
  `MudancaDeSituacaoInterativaTests.cs` (novo, no molde de `AtividadeDevolucaoInterativaTests`).

**Interfaces:**
- Consumes: as requisições e `AcoesDaAtividade`/`SituacaoDeVolta` da Tarefa 5, e as classes da Tarefa 1.
- Produces: as rotas `/atividades/{Id:guid}/suspender`, `/retomar`, `/cancelar` e `/reativar`, com `?de=` e
  `?produtor=` como em reabrir.

- [ ] **Step 1: Testes que falham.**
  - Ficha:
    - `Faixa_com_suspender_e_cancelar_atividade`: na em andamento, para a Diretoria, os dois botões fantasma depois de
      "Ver solicitação" e antes de Excluir; no "Mais ações" do mobile, na mesma ordem, antes de Excluir.
    - `Suspensa_tem_Retomar_e_cancelada_tem_Reativar` como ação principal, com Suspender ausente.
    - `Producao_ve_a_suspensa_sem_acoes`: a etiqueta `aj-etiqueta--suspensa`, o histórico "Em andamento → Suspensa" com
      o motivo e nenhum dos quatro botões.
  - `MudancaDeSituacaoInterativaTests`:
    - `Suspender_exige_motivo_e_volta_com_recado`: envia `SuspenderAtividade`, navega para a ficha e mostra o recado
      "Atividade suspensa.".
    - `Cancelar_atividade` (idem, "Atividade cancelada.").
    - `Retomar_mostra_volta_para_e_data_atual`: "Volta para: Em andamento", com o campo de data igual à `DataEntrega`
      da atividade.
    - `Retomar_avisa_data_passada`: com data anterior a hoje, aparece "Esta data já passou: a atividade volta
      atrasada."; com data futura, o aviso some.
    - `Retomar_sem_motivo_grava`; `Reativar_sem_motivo_recusa` ("Informe o motivo.").
    - `Retomar_com_versao_velha_mostra_conflito`.
    - `Acao_que_nao_vale_mais`: "Esta atividade não permite mais essa ação.".
- [ ] **Step 2: Rodar e ver falhar.** Build, depois
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --filter "FullyQualifiedName~AtividadeFicha|FullyQualifiedName~MudancaDeSituacao"`.
- [ ] **Step 3: Implementar.**
  - `MudancaDeSituacao` carrega o detalhe (`ObterAtividade`) e decide se a ação vale pelo flag correspondente em
    `Acoes`.
  - Mostra "Volta para" e a data só em Retomar e Reativar. O aviso de data passada compara com
    `ICalendarioDoEscritorio.Hoje` (ou o equivalente que a Web já usa).
  - Envia `VersaoEsperada = detalhe.Versao`.
  - Grava o recado em `Recados` e navega para a ficha com `de`/`produtor`.
  - Ícones e barras de ação como em `MotivoComResponsaveis`.
- [ ] **Step 4: Rodar e ver passar.** Mesmo comando.
- [ ] **Step 5: Commit.** `feat(web): suspender, retomar, cancelar e reativar pela ficha da atividade`.

### Task 10: Verificação final

**Files:** nenhum novo.

- [ ] **Step 1: Build.** `dotnet build -m:1`. Esperado: 0 erros e 0 avisos novos.
- [ ] **Step 2: Unitários.** `dotnet test tests/AtividadesJuridicas.UnitTests --no-build`. Esperado: PASS.
- [ ] **Step 3: Integração inteira, em segundo plano.**
  `dotnet test tests/AtividadesJuridicas.IntegrationTests --no-build --logger "trx;LogFileName=situacoes.trx"`.
  Esperado: PASS. Se a máquina reiniciar, conferir o worktree e repetir só este passo.
- [ ] **Step 4: Varredura.** `git grep -n "Direcionada" -- src` sem resultados. `git grep -n "RevisoesEmAberto"` sem
  resultados.
- [ ] **Step 5: Revisão.** `superpowers:requesting-code-review` sobre o branch inteiro. Corrigir o que for real, com
  commits próprios.
