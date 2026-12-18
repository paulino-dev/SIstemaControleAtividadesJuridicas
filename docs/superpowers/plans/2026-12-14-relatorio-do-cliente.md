# Relatório do cliente por período: plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Na ficha do cliente, a Diretoria gera o relatório do cliente num período, em duas versões ("Para o cliente" e
"Interna"). Escolhe período, versão e formato num diálogo sobre a ficha, vê o resumo do que vai no arquivo e baixa o
PDF ou o Excel.

**Architecture:** Uma porta de leitura (EF, sem rastreamento) devolve os dados crus do cliente. Um montador puro na
Application aplica as regras de tempo e de versão e devolve o `Relatorio` da base da #8. Duas requisições usam o mesmo
preparo: `ObterRelatorioDoCliente` (resumo do diálogo, `Visualizou`) e `BaixarRelatorioDoCliente` (arquivo pela porta
`IGeradorDeRelatorio`, `Baixou`). O preparo recusa relatórios com mais de 5.000 linhas. A Web ganha a rota em
`RelatoriosEndpoints`, o diálogo `Components/Clientes/RelatorioDoCliente.razor` e o acesso pela ficha (botão no
desktop, cartão-atalho em "Dados").

**Tech Stack:** .NET 10, ASP.NET Core Blazor Server, EF Core + Npgsql, QuestPDF e ClosedXML (já trazidos pela #8),
xUnit + FluentAssertions, bUnit, Testcontainers PostgreSQL.

**Spec:** `docs/superpowers/specs/2026-12-14-relatorio-do-cliente-design.md`. Leia a spec inteira antes da primeira
tarefa. As seções citadas abaixo (§) são dela.

## Global Constraints

- **Só começar** com a #8 (base de relatórios), a #7 (situações `Suspensa` e `Cancelada`) e a #9 (`ProcessoConsulta`)
  na `main`.
- **Build e testes:**
  - um comando por vez, nesta ordem: `dotnet build -m:1`, depois `dotnet test --no-build` (com `--filter` quando
    indicado);
  - nunca em paralelo: a máquina reinicia com carga;
  - Docker só na conferência visual (Tarefa 11).
- **Sem migração:** a feature só lê.
- **Texto de tela e de relatório:** os rótulos, mensagens e textos de vazio são os da spec, letra por letra (§4, §5,
  §8).
- **Versão para o cliente:** só as seções "Atividades" e "Solicitações", com exatamente as colunas da §5. Sem aviso de
  faixa, `EmitidoPor` nulo, CPF ou CNPJ mascarado.
- **Período:** `inicio = InicioDoDiaEmUtc(De)` e `fim = InicioDoDiaEmUtc(Até + 1)`, num intervalo `[inicio, fim)`.
  Transições ordenadas por `DataHora` e, no empate, por `Ordem`. "Não encerrada" = nem `Concluida` nem `Cancelada`.
- **Rótulos:** os que saem da Web para a Application mantêm os textos atuais. A Web passa a delegar e as classes CSS
  ficam na Web.
- **Commits:**
  - no branch do worktree, mensagens em português no estilo do `git log`;
  - toda mensagem termina com a linha `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`;
  - sem push, sem merge.

## Review Focus

1. **Cliente sem nada no período.** Todas as seções vazias, com o texto de vazio, e os totais zerados. O PDF e o
   Excel saem do mesmo jeito. Teste na Tarefa 9 (endpoint, cliente recém-criado).
2. **Nome do cliente com barra, dois-pontos, acento ou emoji.** O nome do arquivo sai saneado pela função da base,
   sem quebrar o `Content-Disposition`. Teste na Tarefa 7, com `"Ana / Beatriz: Ltda. 🙂"`.
3. **Período de um dia** (De = Até, inclusive De = Até = hoje). É válido e cobre o dia inteiro no fuso do escritório.
   Teste na Tarefa 7.
4. **Atividade sem área, sem processo, sem entrega e sem responsáveis.** Células vazias, que a formatação comum
   escreve "—", sem exceção. Teste na Tarefa 5.
5. **Transição às 02:59 UTC do dia De.** Ainda é o dia anterior no fuso do escritório (UTC−3), portanto conta como
   antes do início. Teste na Tarefa 6, com banco.

## Nomes da base (conferidos na origin/main 4bb0099)

A base da #8 entrou com os nomes da spec `983cb66`. Correspondências e detalhes que importam aqui:

- `Application/Relatorios/Relatorio.cs`: `Relatorio(Titulo, NomeDoArquivo, Orientacao, Cabecalho, Totais, Tabelas,
  EmitidoEm, EmitidoPor, Aviso = null, Observacao = null)`; `TabelaDoRelatorio(Titulo, Colunas, Grupos, TextoDeVazio,
  RotuloDoGrupo = null)` com `TotalDeLinhas`; `GrupoDaTabela(Titulo?, Linhas)`; `ColunaDoRelatorio(Titulo, Tipo, Peso,
  TextoQuandoZero)`; `TotalDoRelatorio(Rotulo, int Valor, Destaque)`; `ItemDoCabecalho(Rotulo, Valor)`;
  `OrientacaoDoRelatorio { Retrato, Paisagem }`; `RelatorioLimites` (texto 500, texto longo 4000, nome 80).
- Células: `CelulaDeTexto`, `CelulaDeData(DateOnly?)`, `CelulaDeDataHora(DateTime?)` (já em hora local),
  `CelulaDeNumero(int?)`. `FormatacaoDeRelatorio.Texto(celula, coluna)`.
- `FormatoDeRelatorio { Pdf, Excel }` e `FormatosDeRelatorio.TentarLer(texto, out formato)`.
- `IGeradorDeRelatorio.Gerar(Relatorio, FormatoDeRelatorio) -> ArquivoParaBaixar`; `NomeDeArquivo.Limpo(string)`.
- Caso de uso de molde: `ExportarProdutividadeDoProdutor` (acesso antes dos textos, `Detalhe` com textos cortados em
  20 caracteres, mensagem "Formato inválido. Use pdf ou excel.").
- Endpoint: `Web/Infra/RelatoriosEndpoints.cs`, `ResponderSemPaginaDeStatus`, `nosniff` e `no-store`.
- Geradores: `Infrastructure/Relatorios/GeradorDePdf.cs` e `GeradorDeExcel.cs`. Nenhum dos dois preenche metadados
  (Tarefa 9). QuestPDF 2026.9.2: fontes registradas pelo arquivo, `ThrowOnMissingTextGlyphs = false`,
  `UseSystemFonts = false`.
- Testes de molde: `IntegrationTests/GeradorDePdfTests.cs`, `GeradorDeExcelTests.cs`, `RelatoriosWebTests.cs` e
  `RelatorioDeExemplo.cs` (`Texto(bytes)` extrai o texto do PDF com PdfPig).

---

### Task 0: Preparação sobre a base

**Files:** nenhum arquivo de produto.

- [ ] **Step 1:** `git fetch` e conferir que a `main` tem os commits da #8, da #7 e da #9 (`git log --oneline main`).
  Se faltar algum, parar e avisar o coordenador.
- [ ] **Step 2:** `git rebase main` no branch do worktree. Ele só tem os commits da spec e do plano.
- [ ] **Step 3:** Ler na `main` o código da base: `Application/Relatorios/*`, `Infrastructure/Relatorios/*`,
  `Web/Infra/RelatoriosEndpoints.cs`, a função única de nome de arquivo, a formatação comum de célula,
  `ICalendarioDoEscritorio.InicioDoDiaEmUtc` e `ParaLocal`, e `TextosDeSituacao`. Ler também os testes de gerador da
  #8 e o ajudante de extração de texto do PDF.
- [ ] **Step 4:** Se os nomes reais da base diferirem dos usados neste plano, anotar a correspondência no topo deste
  arquivo, numa seção "Nomes da base", e seguir com os nomes reais. Os nomes usados aqui são os da spec da #8
  (commit `983cb66`):
  - modelo: `Relatorio` (com `Aviso` e `EmitidoPor` anulável), `TabelaDoRelatorio`, `GrupoDaTabela`,
    `ColunaDoRelatorio`, `TipoDeColuna { Texto, TextoLongo, Data, DataHora, Numero }`, `TotalDoRelatorio`;
  - formato e arquivo: `FormatoDeRelatorio { Pdf, Excel }`, `ArquivoParaBaixar` (em `Application/Comum`);
  - funções: `IGeradorDeRelatorio.Gerar(Relatorio, FormatoDeRelatorio)`, `FormatacaoDeRelatorio.Texto(celula, coluna)`,
    `NomeDeArquivo.Limpo(string)`.
- [ ] **Step 5:** `dotnet build -m:1`, depois `dotnet test --no-build`. Tudo verde antes de começar.
- [ ] **Step 6:** Commit, se houve anotação: `docs: nomes da base no plano do relatório do cliente`.

### Task 1: Rótulos para a Application

**Files:**
- Create: `src/AtividadesJuridicas.Application/Cadastros/TextosDeProcesso.cs`
- Create: `src/AtividadesJuridicas.Application/Solicitacoes/TextosDeSolicitacao.cs`
- Create: `src/AtividadesJuridicas.Application/Atividades/TextosDoAndamento.cs`
- Create: `src/AtividadesJuridicas.Application/Agenda/TextosDeAgenda.cs`
- Modify: `src/AtividadesJuridicas.Web/Infra/RotulosDeProcesso.cs`, `Infra/RotulosDeSolicitacao.cs`,
  `Infra/RotulosDoAndamento.cs`, `Components/Agenda/RotulosDeAgenda.cs` (passam a delegar)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/TextosDoRelatorioTests.cs`

**Interfaces:**
- Produces:
  - `TextosDeProcesso.Situacao(StatusProcesso)`, `TextosDeProcesso.Polo(PoloProcessual)`, `TextosDeProcesso.Numero(string?)`;
  - `TextosDeSolicitacao.Urgencia(UrgenciaDaSolicitacao)`, `TextosDeSolicitacao.ParaOCliente(SituacaoParaOCliente)`,
    `TextosDeSolicitacao.ParaADiretoria(SituacaoDaSolicitacao)`;
  - `TextosDoAndamento.Da(SituacaoDoAndamento)`;
  - `TextosDeAgenda.Tipo(TipoEvento)`.

- [ ] **Step 1: Testes.** Um `[Theory]` por função, com todos os valores do enum e os textos atuais:
  - "Ativo", "Suspenso", "Arquivado", "Encerrado";
  - "Ativo", "Passivo", "Terceiro";
  - `Numero(null)` = "Sem número";
  - "Baixa", "Média", "Alta";
  - "Aguardando análise", "Cancelada", "Em andamento", "Concluída";
  - "Aguardando", "Cancelada", "Distribuída";
  - Andamento: "Em andamento", "Concluída", "Cancelada" (a #7);
  - Tipos de evento: copiar de `RotulosDeAgenda.Tipo`.
- [ ] **Step 2:** `dotnet build -m:1` falha (tipos inexistentes).
- [ ] **Step 3:** Criar as quatro classes estáticas, com os textos movidos. As funções da Web viram uma linha que
  delega. As que devolvem classe CSS (`Etiqueta`) ficam na Web.
- [ ] **Step 4:** `dotnet build -m:1`, depois `dotnet test --no-build`. Todos verdes, inclusive os testes atuais da Web.
- [ ] **Step 5:** Commit: `refactor: rótulos de processo, solicitação, andamento e agenda na Application`.

### Task 2: Situação da solicitação para o cliente como função pura

**Files:**
- Create: `src/AtividadesJuridicas.Application/Solicitacoes/SituacaoDaSolicitacaoParaOCliente.cs`
- Modify: `src/AtividadesJuridicas.Application/Solicitacoes/ObterMinhaSolicitacao.cs` (a precedência atual,
  logo depois do `ObterAtividadeAsync`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/SituacaoDaSolicitacaoParaOClienteTests.cs`
- Test: `tests/AtividadesJuridicas.IntegrationTests/SolicitacoesPersistenciaTests.cs` (caso novo)

**Interfaces:**
- Produces: `SituacaoDaSolicitacaoParaOCliente.De(StatusAtividade? statusDaAtividade, bool canceladaPeloCliente) -> SituacaoParaOCliente`.

- [ ] **Step 1: Teste unitário** `De_segue_a_precedencia_da_7`, um `[Theory]` com cinco casos:
  - `(Concluida, true)` → `Concluida`;
  - `(Cancelada, false)` → `Cancelada`;
  - `(Suspensa, true)` → `EmAndamento`;
  - `(null, true)` → `Cancelada`;
  - `(null, false)` → `AguardandoAnalise`.
- [ ] **Step 2: Teste de integração** `A_lista_do_portal_e_a_funcao_pura_concordam`. Cria cinco solicitações, uma por
  caso, e confere que `ListarDoClienteAsync` devolve, para cada uma, o mesmo valor de `De` com o status da atividade
  viva.
- [ ] **Step 3:** Build falha. Implementar `De`. Trocar a precedência de `ObterMinhaSolicitacao` por
  `De(atividade?.Status, solicitacao.CanceladaEm is not null)`.
- [ ] **Step 4:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~Solicitac"`. Verde.
- [ ] **Step 5:** Commit: `refactor(app): precedência da situação da solicitação para o cliente numa função só`.

### Task 3: A atividade no período

**Files:**
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/AtividadeNoPeriodo.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/AtividadeNoPeriodoTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record TransicaoLida(DateTime DataHora, int Ordem, StatusAtividade StatusNovo);`
  - `public sealed record SituacaoNoPeriodo(bool Entra, StatusAtividade? SituacaoNoFim, DateTime CriadaEm, DateTime? ConcluidaEm, bool ConcluidaNoPeriodo);`
  - `public static class AtividadeNoPeriodo { SituacaoNoPeriodo Avaliar(IReadOnlyList<TransicaoLida> transicoes, DateTime inicio, DateTime fim); StatusAtividade? SituacaoEm(IReadOnlyList<TransicaoLida> transicoes, DateTime instante); bool NaoEncerrada(StatusAtividade s); }`
  - `SituacaoEm` devolve a situação da última transição com `DataHora < instante`, ou nulo se não houver.
  - `CriadaEm` é a `DataHora` da primeira transição.

- [ ] **Step 1: Testes**, com `inicio = 2026-11-01T03:00Z` e `fim = 2026-12-01T03:00Z`, um por linha da tabela da §4
  e os limites da §10:

  | Teste | Espera |
  |---|---|
  | `Criada_antes_e_nao_encerrada_entra` | |
  | `Criada_dentro_entra` | |
  | `Criada_exatamente_no_inicio_entra` | |
  | `Criada_exatamente_no_fim_nao_entra` | |
  | `Concluida_antes_nao_entra` | |
  | `Concluida_dentro_entra_com_data` | `SituacaoNoFim == Concluida`, `ConcluidaEm` igual à transição, `ConcluidaNoPeriodo` |
  | `Concluida_depois_do_fim_entra_sem_data` | situação do fim, `ConcluidaEm` nulo |
  | `Cancelada_antes_nao_entra` | |
  | `Cancelada_dentro_entra` | |
  | `Concluida_antes_e_reaberta_dentro_entra` | |
  | `Suspensa_o_periodo_todo_entra` | |
  | `Feita_e_concluida_no_mesmo_instante_seguem_a_ordem` | transições com o mesmo `DataHora`, `Ordem` 3 e 4, uma vez antes do início (não entra) e uma vez dentro (entra, concluída) |
  | `Transicoes_fora_de_ordem_na_lista_sao_ordenadas` | |
  | `Sem_transicao_lanca_InvalidOperationException` | |
- [ ] **Step 2:** Build falha.
- [ ] **Step 3:** Implementar. Ordenar por `(DataHora, Ordem)`. "Entra" =
  `transições com DataHora < fim existem && (NaoEncerrada(SituacaoEm(inicio)) || existe t com inicio <= t.DataHora < fim && NaoEncerrada(t.StatusNovo))`.
  A primeira parte do "ou" é falsa quando `SituacaoEm(inicio)` é nulo.
- [ ] **Step 4:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~AtividadeNoPeriodoTests"`. Verde.
- [ ] **Step 5:** Commit: `feat(app): regra da atividade no período do relatório do cliente`.

### Task 4: Máscara do documento e situação da solicitação no fim

**Files:**
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/DocumentoMascarado.cs`
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/SolicitacaoNoPeriodo.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/DocumentoMascaradoTests.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/SolicitacaoNoPeriodoTests.cs`

**Interfaces:**
- Consumes: `AtividadeNoPeriodo.SituacaoEm` (Tarefa 3) e `SituacaoDaSolicitacaoParaOCliente.De` (Tarefa 2).
- Produces:
  - `DocumentoMascarado.Cpf(string digitos) -> string`;
  - `DocumentoMascarado.Cnpj(string digitos) -> string`;
  - `SolicitacaoNoPeriodo.ParaOCliente(IReadOnlyList<TransicaoLida>? transicoesDaAtividade, DateTime? canceladaEm, DateTime fim) -> SituacaoParaOCliente`;
  - `SolicitacaoNoPeriodo.ParaADiretoria(...)`, com os mesmos parâmetros, `-> SituacaoDaSolicitacao`;
  - `SolicitacaoNoPeriodo.AtividadeExistiaNoFim(IReadOnlyList<TransicaoLida>? transicoes, DateTime fim) -> bool`.

- [ ] **Step 1: Testes.**
  - `Cpf("28574196355") == "***.741.963-**"`.
  - `Cnpj("12345678000190") == "**.345.678/0001-**"`.
  - Solicitação, um teste por caso da §10:
    - atividade criada depois do fim → `AguardandoAnalise`, ou `Cancelada` com `canceladaEm < fim`;
    - concluída dentro → `Concluida`;
    - concluída depois do fim → `EmAndamento`;
    - cancelada dentro → `Cancelada`;
    - versão da Diretoria → `EmAtividade`, `Cancelada` e `Aguardando` nos casos correspondentes.
- [ ] **Step 2:** Build falha.
- [ ] **Step 3:** Implementar.
  - A atividade conta no fim quando a primeira transição dela tem `DataHora < fim`.
  - Cancelada pelo cliente no fim = `canceladaEm < fim`.
  - Para o cliente, delegar a `SituacaoDaSolicitacaoParaOCliente.De(situação da atividade no fim, cancelada no fim)`.
- [ ] **Step 4:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~DocumentoMascarado|FullyQualifiedName~SolicitacaoNoPeriodo"`. Verde.
- [ ] **Step 5:** Commit: `feat(app): documento mascarado e situação da solicitação no fim do período`.

### Task 5: Dados crus e montador (atividades, solicitações, cabeçalho)

**Files:**
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/PortasDoRelatorioDoCliente.cs`
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/MontadorDoRelatorioDoCliente.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/MontadorDoRelatorioDoClienteTests.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/DadosDeRelatorioComSentinelas.cs`
  (fábrica dos dados de teste, usada também nas Tarefas 6, 9 e 10)

**Interfaces:**
- Consumes: Tarefas 1 a 4; os tipos da base (Tarefa 0).
- Produces (em `PortasDoRelatorioDoCliente.cs`):

```csharp
public enum VersaoDoRelatorioDoCliente { ParaOCliente = 1, Interna = 2 }
public sealed record ClienteLido(Guid Id, string Nome, TipoCliente Tipo, string? CpfDigitos, string? CnpjDigitos);
public sealed record AtividadeLida(Guid Id, string Titulo, string? AreaNome, Guid? ProcessoId, string? ProcessoTexto,
    DateOnly? DataEntrega, IReadOnlyList<string> Responsaveis, string? RevisorNome, DateTime? SolicitacaoAbertaEm,
    IReadOnlyList<TransicaoLida> Transicoes);
public sealed record VinculoLido(DateTime MaisAntigoEm, PoloProcessual? PoloVivo); // PoloVivo nulo: sem vínculo vivo hoje
public sealed record ProcessoLido(Guid Id, string Titulo, string? NumeroCnj, string? AreaNome, StatusProcesso Status,
    string? ParteContraria, VinculoLido? Vinculo);
public sealed record ConsultaLida(Guid ProcessoId, DateTime ConsultadaEm, DateTime RegistradaEm, Guid Id,
    DateOnly? UltimaMovimentacaoEm, string Texto, string EscritaPor, DateTime EscritaEm);
public sealed record EventoLido(Guid Id, TipoEvento Tipo, DateTime InicioEm, string Titulo, string? Local, Guid? ClienteId,
    Guid? ProcessoId, string? ProcessoTexto, Guid? AtividadeId, string? AtividadeTitulo, bool AtividadeEhDoCliente,
    IReadOnlyList<string> Participantes);
public sealed record SolicitacaoLida(Guid Id, DateTime AbertaEm, string SolicitanteNome, string Trecho,
    UrgenciaDaSolicitacao Urgencia, DateTime? CanceladaEm, string? AtividadeTitulo,
    IReadOnlyList<TransicaoLida>? TransicoesDaAtividade);
public sealed record DadosDoRelatorioDoCliente(ClienteLido Cliente, IReadOnlyList<AtividadeLida> Atividades,
    IReadOnlyList<ProcessoLido> Processos, IReadOnlyList<ConsultaLida> Consultas, IReadOnlyList<EventoLido> Eventos,
    IReadOnlyList<SolicitacaoLida> Solicitacoes);
public sealed record ParametrosDoRelatorioDoCliente(VersaoDoRelatorioDoCliente Versao, DateOnly De, DateOnly Ate,
    DateTime InicioUtc, DateTime FimUtc, DateTime AgoraUtc, string EmitidoPor, Func<DateTime, DateTime> ParaLocal);
public interface IDadosDoRelatorioDoCliente
{
    Task<ClienteLido?> ObterClienteAsync(Guid clienteId, CancellationToken ct);
    Task<DadosDoRelatorioDoCliente> LerAsync(ClienteLido cliente, DateTime inicioUtc, DateTime fimUtc, CancellationToken ct);
}
```

  - `MontadorDoRelatorioDoCliente.Montar(DadosDoRelatorioDoCliente dados, ParametrosDoRelatorioDoCliente p) -> Relatorio`.
  - Nesta tarefa, as seções internas da §5 ("Processos", "Última consulta…", "Audiências e reuniões", "Próximos
    compromissos") saem vazias. A Tarefa 6 as preenche.

- [ ] **Step 1: Fábrica de dados com sentinelas.**
  - `DadosDeRelatorioComSentinelas.Completo()` devolve um `DadosDoRelatorioDoCliente` com uma atividade de cada caso
    da §4, solicitações dos casos da §10, processos, consultas e eventos.
  - Também expõe `DadosDeRelatorioComSentinelas.Sentinelas`, a lista de strings
    `SENTINELA-RESPONSAVEL`, `SENTINELA-REVISOR`, `SENTINELA-PARTICIPANTE`, `SENTINELA-ANDAMENTO`,
    `SENTINELA-PARTE-CONTRARIA`, `SENTINELA-ATIVIDADE-DA-SOLICITACAO`, `SENTINELA-EMISSOR`, `SENTINELA-TITULO-DO-PROCESSO`,
    `SENTINELA-EVENTO`, e o CPF completo `285.741.963-55`.
  - O processo de título `SENTINELA-TITULO-DO-PROCESSO` tem número CNJ. Sem número, o título vai legitimamente para a
    coluna "Processo" da versão para o cliente.
  - Polo e parte contrária são conferidos pelo texto do polo ("Passivo") só na interna.
  - Descrição, direcionamento e motivo nem chegam aos dados crus. A Tarefa 6 confere que a leitura não os traz.
- [ ] **Step 2: Testes da versão para o cliente.**
  - `Versao_do_cliente_tem_so_atividades_e_solicitacoes`: `Tabelas.Select(t => t.Titulo)` é exatamente
    `["Atividades", "Solicitações"]`.
  - `Versao_do_cliente_tem_exatamente_as_colunas_do_portal`: as colunas de "Atividades" são
    `["Título", "Área", "Processo", "Situação em 30/11/2026", "Concluída em"]`; as de "Solicitações", `["Aberta em",
    "Solicitante", "Pedido", "Urgência", "Situação em 30/11/2026"]`.
  - `Versao_do_cliente_nao_tem_aviso_nem_emissor_e_mascara_o_cpf`: aviso nulo, `EmitidoPor` nulo, o par "CPF" é
    `***.741.963-**` e os totais são `["Atividades", "Concluídas no período", "Solicitações"]`.
  - `Versao_do_cliente_nao_contem_nenhuma_sentinela`: junta em texto todos os pares, totais, títulos, células,
    observação e aviso, e confere `NotContain` para cada sentinela.
  - `Face_do_portal`: a suspensa sai "Em andamento"; a cancelada sai "Cancelada", com "Concluída em" vazia.
  - `Observacao_do_cliente`: igual ao Texto A da §5.
- [ ] **Step 3: Testes da versão interna** (só o que esta tarefa monta).
  - `Interna_tem_aviso_emissor_cpf_completo_e_texto_B`.
  - `Interna_atividades_tem_as_dez_colunas`, na ordem da §5.
  - `Solicitacao_interna_mostra_situacao_da_diretoria_e_atividade`.
  - `Atividades_ordenadas_pela_criacao_e_depois_pelo_id`.
  - `Atividade_sem_area_processo_entrega_e_responsaveis_tem_celulas_vazias` (Review Focus 4).
  - `Responsaveis_em_ordem_alfabetica_separados_por_virgula`.
  - `Solicitacoes_abertas_no_inicio_entram_e_no_fim_nao`.
  - `Textos_de_vazio`: "Nenhuma atividade no período." e "Nenhuma solicitação no período."
  - `Concluidas_no_periodo_conta_so_as_concluidas_dentro`.
- [ ] **Step 4:** Build falha.
- [ ] **Step 5: Implementar** o montador para o cabeçalho, os totais, a observação, "Atividades" e "Solicitações".
  - Valores fixados pela spec:
    - título "Relatório do cliente";
    - aviso "Uso interno — não enviar ao cliente";
    - pares "Cliente", "CPF" ou "CNPJ", "Período" (`"01/11/2026 a 30/11/2026"`);
    - Textos A e B da §5, letra por letra;
    - o rótulo "Situação em dd/MM/aaaa" com a data Até.
  - Datas: `ParaLocal` antes de pôr no modelo. "Concluída em" vai como `DateOnly` local; "Criada em" e "Aberta em",
    como data e hora local.
  - Nome do arquivo:
    `NomeDeArquivo.Limpo($"relatorio cliente {De:yyyy-MM-dd} a {Ate:yyyy-MM-dd} {(cliente ? "para o cliente" : "interno")} {nome}")`.
  - Colunas `TextoLongo` só no andamento da consulta (Tarefa 6). As outras são `Texto`, até 500 caracteres; os
    títulos e trechos do sistema cabem nesse limite.
- [ ] **Step 6:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~MontadorDoRelatorioDoCliente"`. Verde.
- [ ] **Step 7:** Commit: `feat(app): montador do relatório do cliente (atividades, solicitações e as duas versões)`.

### Task 6: Montador, seções internas

**Files:**
- Modify: `src/AtividadesJuridicas.Application/Relatorios/Cliente/MontadorDoRelatorioDoCliente.cs`
- Test: `tests/AtividadesJuridicas.UnitTests/Application/MontadorDoRelatorioDoClienteTests.cs` (mais casos)

**Interfaces:**
- Consumes: os tipos da Tarefa 5.
- Produces: as seções "Processos", "Última consulta dos processos", "Audiências e reuniões" e "Próximos compromissos",
  só na versão interna, nessa ordem, depois de "Atividades" e "Solicitações" (a ordem da §5).

- [ ] **Step 1: Testes de processos.**
  - `Processo_ativo_e_suspenso_com_vinculo_entram`.
  - `Arquivado_so_entra_com_atividade`.
  - `Vinculo_criado_depois_do_fim_nao_entra`: ativo, `MaisAntigoEm >= fim`.
  - `Quem_saiu_e_voltou_vale_o_vinculo_mais_antigo`.
  - `Atividades_no_periodo_conta_por_processo`.
  - `Atividade_de_outro_cliente_no_mesmo_processo_nao_conta`. A leitura só traz atividades do cliente. O teste
    garante que a contagem vem da seção "Atividades", não de outra fonte.
  - `Polo_vazio_sem_vinculo_vivo`.
- [ ] **Step 2: Testes de consultas.**
  - `Consulta_mais_recente_antes_do_fim`.
  - `Empate_de_ConsultadaEm_desempata_por_RegistradaEm`.
  - `Consulta_depois_do_fim_e_ignorada`.
  - `Processo_sem_consulta_mostra_Nenhuma_consulta_registrada`.
  - `Mostra_quem_escreveu_o_texto_vigente`.
- [ ] **Step 3: Testes de eventos.**
  - `Evento_do_cliente_entra`.
  - `Evento_sem_cliente_no_processo_dele_entra`.
  - `Evento_sem_cliente_em_processo_de_dois_clientes_entra_no_relatorio_dos_dois`: monta os dados de dois clientes
    com o mesmo evento.
  - `Evento_de_outro_cliente_no_processo_dele_nao_entra`.
  - `Evento_so_com_atividade_do_cliente_entra`.
  - `Prazo_nao_entra`.
  - `Evento_de_hoje_depois_de_agora_entra_tambem_em_proximos_compromissos`.
  - `Proximos_compromissos_exigem_vinculo_vivo_hoje`.
  - Textos de vazio "Nenhum processo.", "Nenhuma audiência ou reunião no período." e "Nenhum compromisso marcado.".
  - Totais da interna:
    `["Atividades", "Concluídas no período", "Processos", "Audiências e reuniões", "Próximos compromissos", "Solicitações"]`.
- [ ] **Step 4:** Os testes falham.
- [ ] **Step 5: Implementar** as regras da §5.
  - "Vínculo no período" = `Vinculo is { PoloVivo: not null } && Vinculo.MaisAntigoEm < fim`.
  - Processo de atividade = `Vinculo is not null && Vinculo.MaisAntigoEm < fim`.
  - Evento do cliente, nesta ordem: `ClienteId == cliente`; `ClienteId is null && ProcessoId` com vínculo no período
    (nos próximos compromissos, vínculo vivo hoje); `ClienteId is null && ProcessoId is null && AtividadeEhDoCliente`.
  - O texto longo da consulta usa a célula de texto longo da base.
- [ ] **Step 6:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~MontadorDoRelatorioDoCliente"`.
  Verde, inclusive os testes de vazamento da Tarefa 5, que continuam valendo com as seções novas.
- [ ] **Step 7:** Commit: `feat(app): seções internas do relatório do cliente (processos, consultas e agenda)`.

### Task 7: Casos de uso

**Files:**
- Create: `src/AtividadesJuridicas.Application/Relatorios/Cliente/RelatorioDoCliente.cs` (as duas requisições, os
  dois manipuladores e o preparo comum `PreparoDoRelatorioDoCliente`)
- Modify: `src/AtividadesJuridicas.Application/DependencyInjection.cs`, se o registro não for por varredura
- Modify: `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs` (`DadosDoRelatorioDoClienteFalso` e
  `GeradorDeRelatorioFalso`)
- Test: `tests/AtividadesJuridicas.UnitTests/Application/RelatorioDoClienteTests.cs`

**Interfaces:**
- Consumes: `IDadosDoRelatorioDoCliente`, o montador, `IGeradorDeRelatorio`, `ICalendarioDoEscritorio`
  (`Hoje`, `InicioDoDiaEmUtc`, `ParaLocal`), `IRelogio` e `IContextoDeAcesso`.
- Produces:

```csharp
public sealed record ObterRelatorioDoCliente(Guid ClienteId, DateOnly? De, DateOnly? Ate, VersaoDoRelatorioDoCliente Versao)
    : IRequisicao<Resultado<Relatorio>>, IConsultaAuditavel;   // TipoRecurso "RelatorioDoCliente", Acao Visualizou
public sealed record BaixarRelatorioDoCliente(Guid ClienteId, string? De, string? Ate, string? Versao, string? Formato)
    : IRequisicao<Resultado<ArquivoParaBaixar>>, IConsultaAuditavel; // Acao Baixou
```

  - `RecursoId = ClienteId`.
  - `Detalhe = DetalheDeConsulta.Serializar(new { De, Ate, Versao, Formato })`; sem `Formato` no resumo. No
    download, os textos vão cortados em 20 caracteres, como na #8.
  - O download confere o acesso **antes** de ler os textos.
    - Datas: `DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, …)`; falha dá a mensagem de
      data ausente.
    - Versão: `cliente` ou `interna`; outro valor dá "Versão inválida."
    - Formato: `pdf` ou `excel`; outro valor dá "Formato inválido.", ou a mensagem que a #8 já usa para isso.

- [ ] **Step 1: Testes.**
  - `Producao_e_cliente_recebem_acesso_negado` (as duas requisições).
  - `Cliente_inexistente_responde_nao_encontrado`, com a mensagem "Cliente não encontrado."
  - `Validacoes_do_periodo`: cinco casos, com as mensagens exatas da §4.
  - `Periodo_de_um_dia_e_valido_e_vai_de_um_inicio_de_dia_ao_seguinte` (Review Focus 3): De = Até = hoje e a leitura
    recebe `[InicioDoDiaEmUtc(hoje), InicioDoDiaEmUtc(hoje + 1))`.
  - `Baixar_entrega_o_mesmo_relatorio_do_resumo_ao_gerador`: o gerador falso guarda o `Relatorio` recebido, e ele
    é igual ao do resumo com os mesmos dados.
  - `Mais_de_5000_linhas_pede_periodo_menor`: com 5.001 linhas somando as tabelas, as duas requisições respondem
    `Validacao` "O relatório passou de 5.000 linhas. Escolha um período menor." e o gerador não é chamado; com 5.000,
    passa.
  - `Nome_do_arquivo_saneado` (Review Focus 2): cliente `"Ana / Beatriz: Ltda. 🙂"` gera
    `relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-ana-beatriz-ltda`. Outro teste: um nome de 120
    caracteres mantém as datas e a versão, e só o nome é cortado.
  - `Download_sem_acesso_com_parametros_invalidos_da_acesso_negado`: a Produção com `formato=doc` recebe
    `AcessoNegado`, não `Validacao`.
  - `Download_com_textos_invalidos`: `de` ausente, `de=2026-13-01`, `versao=outra` e `formato=doc`, cada um com a sua
    mensagem.
  - `Registros_de_acesso`: `Visualizou` e `Baixou`, com o detalhe.
  - `Versao_do_cliente_emite_sem_nome`: `EmitidoPor` nulo, mesmo com o ator tendo nome.
- [ ] **Step 2:** Build falha.
- [ ] **Step 3: Implementar.**
  - `PreparoDoRelatorioDoCliente.MontarAsync(ator, clienteId, de, ate, versao, ct) -> Resultado<Relatorio>` concentra:
    acesso (`EhDiretoria`), validação, cliente, leitura e montador.
  - `Versao` fora do enum dá `Validacao`, "Versão inválida."
  - `Hoje` vem de `ICalendarioDoEscritorio.Hoje` e `AgoraUtc` de `IRelogio`.
  - Os dois manipuladores chamam o preparo; o de baixar entrega o resultado a `IGeradorDeRelatorio.Gerar`.
  - Limite: `RelatorioDoClienteLimites.LinhasMaximas = 5000`, conferido sobre `Tabelas.Sum(t => t.TotalDeLinhas)`
    depois de montar.
- [ ] **Step 4:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~RelatorioDoClienteTests"`. Verde.
- [ ] **Step 5:** Commit: `feat(app): resumo e download do relatório do cliente`.

### Task 8: Leitura no banco

**Files:**
- Create: `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/DadosDoRelatorioDoCliente.cs`
- Modify: `src/AtividadesJuridicas.Infrastructure/DependencyInjection.cs` (registro scoped)
- Test: `tests/AtividadesJuridicas.IntegrationTests/RelatorioDoClienteTests.cs`

**Interfaces:**
- Produces: `DadosDoRelatorioDoCliente : IDadosDoRelatorioDoCliente`. As consultas são `AsNoTracking`; os vínculos
  são lidos com `IgnoreQueryFilters()`, para achar o mais antigo.

- [ ] **Step 1: Testes** (com banco, no molde de `ProdutividadeTests`; os dados são criados pelos casos de uso
  reais, e as datas são fixadas pelo `IRelogio` de teste):
  - `Diretoria_gera_e_os_dois_registros_de_acesso_ficam_gravados`.
  - `Leitura_nao_traz_descricao_direcionamento_nem_motivo`: reflexão sobre os records da Tarefa 5 confirma que nenhum
    tem essas propriedades, e o montador com dados reais não contém a descrição gravada.
  - `Filtro_previo_nao_perde_caso_nenhum`: cria uma atividade por linha da tabela da §4 e confere que o conjunto que
    entra no relatório é igual ao que `AtividadeNoPeriodo` daria sobre todas as atividades do cliente.
  - `Transicao_as_02h59_UTC_do_dia_De_conta_como_antes` (Review Focus 5).
  - `Atividade_evento_e_solicitacao_excluidos_nao_entram`.
  - `Vinculo_mais_antigo_conta_com_vinculo_removido`: tira o cliente do processo e devolve.
  - `Evento_sem_cliente_em_processo_de_dois_clientes`: aparece nos dois relatórios internos.
  - `Ultima_consulta_corrigida_traz_a_versao_vigente_e_quem_escreveu`.
  - `Solicitacao_de_outro_cliente_nao_entra`.
- [ ] **Step 2:** Build falha (classe inexistente).
- [ ] **Step 3: Implementar** a leitura com o filtro prévio da §6:
  - atividades `ClienteId == id` com `Historico.Any(h => h.DataHora < fim)` e
    `(status atual não encerrado || Historico.Any(h => h.DataHora >= inicio))`;
  - transições e responsáveis em consultas separadas por lista de Ids;
  - processos candidatos;
  - consultas: a última por processo com `ConsultadaEm < fim`;
  - eventos `Audiencia` ou `Reuniao` com `InicioEm >= inicio` e com cliente igual, ou processo candidato, ou
    atividade do cliente;
  - solicitações com `CriadoEm` no período;
  - nome do usuário desconhecido = "Autor não identificado";
  - `Trecho` com a função de trecho que o portal já usa.
- [ ] **Step 4:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~RelatorioDoClienteTests"`. Verde.
- [ ] **Step 5:** Commit: `feat(infra): leitura dos dados do relatório do cliente`.

### Task 9: Acréscimos à base e download

**Files:**
- Modify: `src/AtividadesJuridicas.Infrastructure/Relatorios/GeradorDePdf.cs` e `GeradorDeExcel.cs` (metadados; a
  base não os preenche)
- Modify: `src/AtividadesJuridicas.Web/Infra/RelatoriosEndpoints.cs` (rota nova)
- Test: `tests/AtividadesJuridicas.IntegrationTests/GeradorDePdfTests.cs` e `GeradorDeExcelTests.cs` (acrescentar
  casos)
- Test: `tests/AtividadesJuridicas.IntegrationTests/RelatorioDoClienteWebTests.cs`

**Interfaces:**
- Produces: `GET /relatorios/clientes/{id:guid}?de=&ate=&versao=cliente|interna&formato=pdf|excel`. Os quatro
  parâmetros são lidos como texto opcional e repassados a `BaixarRelatorioDoCliente`, que valida (contrato da #8).

- [ ] **Step 1: Testes de gerador.**
  - `Metadados_nao_levam_o_nome_de_quem_emitiu`: `EmitidoPor = "SENTINELA-EMISSOR"`. O `Author` do PDF (lido com
    PdfPig) e o `Author`/`LastModifiedBy` do Excel são "Araújo Advocacia" e não contêm a sentinela.
  - `Texto_longo_de_4000_caracteres_sem_espacos`: uma palavra só, nos dois formatos. O texto extraído do PDF contém a
    palavra inteira (espaços normalizados), e a célula do Excel tem os 4.000 caracteres.
- [ ] **Step 2:** Rodar. Para cada teste que falhar, corrigir o gerador da base.
  - Metadados: `DocumentMetadata.Author` na QuestPDF; `workbook.Properties.Author` e `LastModifiedBy` na ClosedXML.
  - Se a palavra de 4.000 caracteres não puder ser partida entre páginas na QuestPDF (exceção de layout ou texto
    cortado), seguir o plano B da §3, item 4: um tipo de seção em blocos na base, nos dois geradores.
    "Última consulta dos processos" passa a usá-lo. Registrar a escolha no commit.
- [ ] **Step 3: Testes do endpoint** (no molde de `DocumentosWebTests`, com `AplicacaoDeTeste`):
  - `Diretoria_baixa_pdf_e_excel_como_anexo`: tipo de conteúdo de cada formato, `Content-Disposition: attachment`, o
    nome esperado, `Cache-Control: no-store`.
  - `Producao_recebe_403` e `Usuario_de_cliente_recebe_403`.
  - `Cliente_inexistente_404`.
  - `Parametros_invalidos_400`: sem `de`; `de=2026-13-01`; `versao=outra`; `formato=doc`. Resposta sem corpo.
  - `Producao_com_parametros_invalidos_recebe_403`.
  - `Cliente_sem_nada_no_periodo_gera_os_dois_arquivos` (Review Focus 1).
  - `Versao_do_cliente_nao_vaza_nos_arquivos`: com os dados sentinela gravados por casos de uso, inclusive a
    descrição da atividade, o direcionamento e o motivo de uma devolução (`SENTINELA-DESCRICAO`,
    `SENTINELA-DIRECIONAMENTO`, `SENTINELA-MOTIVO`), nenhuma sentinela
    aparece no texto do PDF nem em nenhuma célula de nenhuma aba do Excel. Na interna, as sentinelas aparecem.
- [ ] **Step 4:** Build falha (rota inexistente devolve 404 nos testes de sucesso). Implementar a rota, executando
  `BaixarRelatorioDoCliente` pelo `ExecutorDeRequisicoes`, com as respostas da base.
- [ ] **Step 5:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~GeradorDe|FullyQualifiedName~RelatorioDoClienteWeb"`. Verde.
- [ ] **Step 6:** Commit: `feat: download do relatório do cliente; geradores sem o nome de quem emitiu nos metadados`.

### Task 10: Diálogo do relatório e acesso pela ficha

**Files:**
- Create: `src/AtividadesJuridicas.Web/Components/Clientes/RelatorioDoCliente.razor`
- Modify: `src/AtividadesJuridicas.Web/Components/Layout/CartaoAtalho.razor` (parâmetros opcionais `AoClicar` e `Id`)
- Modify: `src/AtividadesJuridicas.Web/Components/Pages/ClienteFicha.razor` (`AcoesDoDesktop`, painel "Dados" e o
  diálogo)
- Modify: `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css` (seção "Cartão-atalho como botão (dez/2026)",
  copiada do artefato do design system depois de entrar lá)
- Modify: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (`Migradas`)
- Test: `tests/AtividadesJuridicas.IntegrationTests/RelatorioDoClienteInterativoTests.cs`
- Modify: `tests/AtividadesJuridicas.IntegrationTests/ClienteFichaInterativaTests.cs`

**Interfaces:**
- Consumes: `ObterRelatorioDoCliente` (o diálogo mostra `Relatorio.Totais`), a rota da Tarefa 9 e `Dialogo.razor`.
- Produces: `RelatorioDoCliente` com os parâmetros `ClienteId`, `NomeDoCliente`, `Aberto`, `AoFechar` e
  `AoNegarAcesso`, no molde de `MudancaDeSituacao.razor`.

- [ ] **Step 1: CSS no artefato.** No artefato do design system (`components/bundle.css`), uma seção nova
  "Cartão-atalho como botão (dez/2026)" para `button.aj-cartao--atalho`: largura total, texto à esquerda, cursor,
  sem a aparência nativa do botão, fonte herdada. Publicar e copiar só essa seção para `componentes.css`, com o
  cabeçalho de 2 linhas.
- [ ] **Step 2: Testes do diálogo** (`TelaInterativa`, despachante falso):
  - `Abre_com_o_mes_corrente_ate_hoje_versao_do_cliente_pdf_e_o_resumo`: "No arquivo: Atividades 6 · Concluídas no
    período 3 · Solicitações 1".
  - `Baixar_leva_o_periodo_a_versao_e_o_formato_do_resumo`: `href` =
    `/relatorios/clientes/{id}?de=2026-12-01&ate=2026-12-14&versao=cliente&formato=pdf`; com "Excel", `formato=excel`
    sem nova consulta.
  - `Mudar_o_periodo_ou_a_versao_refaz_o_resumo`: a nova requisição leva os valores novos e o `href` acompanha.
  - `Enquanto_calcula_o_baixar_fica_desligado`: "Calculando…", sem `href`, `aria-disabled="true"`.
  - `Resposta_atrasada_e_descartada`.
  - `Versao_interna_mostra_o_aviso` "Versão interna: contém dados que não vão para o cliente."
  - `Erro_de_validacao_aparece_no_aviso_e_preserva_os_campos` (inclui o limite de 5.000 linhas).
  - `Falha_mostra_tentar_de_novo`: "Não foi possível calcular o resumo."
  - `Acesso_negado_encerra`.
  - Ajudas fixas: "Atividades e solicitações de {nome} num período." e "O arquivo é gerado na hora do download, com
    os dados desse momento."
- [ ] **Step 3: Testes da ficha.**
  - `Relatorio_no_cabecalho_do_desktop_so_para_a_diretoria`: botão `relatorio-desktop` que abre o diálogo.
  - `Cartao_de_relatorio_no_painel_Dados_so_para_a_diretoria`: botão `relatorio-cartao` com o título "Relatório do
    cliente" e a descrição "Atividades e solicitações de um período, em PDF ou Excel.", que abre o diálogo.
  - A barra fixa continua com dois botões.
- [ ] **Step 4:** Os testes falham.
- [ ] **Step 5: Implementar** o diálogo, o cartão como botão e a ficha, com o leiaute da §8.
  - Link ligado: `<a class="aj-botao aj-botao--primario" download data-enhance-nav="false" href=…>`.
  - Link desligado: o mesmo sem `href`, com `aria-disabled="true"`.
  - Ao fechar, o foco volta ao botão que abriu (`Foco.FocarPrimeiroVisivelAsync`).
  - `RelatorioDoCliente` entra em `Migradas`.
- [ ] **Step 6:** Build, depois `dotnet test --no-build --filter "FullyQualifiedName~RelatorioDoClienteInterativo|FullyQualifiedName~ClienteFicha|FullyQualifiedName~TelasNoDesignSystem"`. Verde.
- [ ] **Step 7:** Commit: `feat(web): diálogo do relatório do cliente e acesso pela ficha`.

### Task 11: Emendas, suíte inteira e conferência visual

**Files:**
- Modify: `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md` (seção 5, matriz de acesso; seção 10,
  consultas registradas; texto exato na §11 da spec)

- [ ] **Step 1:** Aplicar as duas emendas, letra por letra.
- [ ] **Step 2:** `dotnet build -m:1`, depois `dotnet test --no-build`. A suíte inteira fica verde.
- [ ] **Step 3:** Conferência visual no ambiente descartável nas portas 5197 (aplicação) e 5599 (banco), sem tocar no
  `atividades-testes-*` (memória "Verificação no navegador em ambiente descartável"):
  - um cliente com atividades em vários casos, processos, consultas, eventos e solicitações;
  - a ficha em 1440, 834 e 390 de largura: botão no desktop, cartão em "Dados" no tablet e no celular, o diálogo
    aberto nas três;
  - alternar as versões e baixar os quatro arquivos, gerados pela aplicação no contêiner `aspnet:10.0`;
  - conferir a olho o PDF (logo, faixa só na interna, rodapé, quebra de página com a consulta longa) e o Excel (abas,
    datas como datas, "Resumo").
  - Desligar tudo ao final.
- [ ] **Step 4:** Commit: `docs: emendas do relatório do cliente na modelagem do domínio`.
