# Exportação da produtividade e base comum de relatórios — plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: use superpowers:subagent-driven-development (recomendado) ou
> superpowers:executing-plans para executar este plano tarefa a tarefa. Os passos usam caixas (`- [ ]`) para o
> acompanhamento.

**Objetivo:** a Diretoria baixa, do painel de produtividade, um PDF ou um Excel com as atividades que o produtor
concluiu no mês, com atraso por atividade. Isso sai de uma base de relatórios que a #14 vai reaproveitar.

**Arquitetura:**
- Um modelo de relatório neutro na Application (`Application/Relatorios`) e uma porta `IGeradorDeRelatorio`.
- Dois geradores na Infrastructure (`Infrastructure/Relatorios`): QuestPDF e ClosedXML, com fontes embutidas.
- Um caso de uso que monta o relatório, gera o arquivo e devolve `ArquivoParaBaixar`.
- Um endpoint `/relatorios/...` na Web, no molde de `/documentos/{id}/baixar`.
- No painel, dois links de download.

**Tecnologia:** .NET 10, ASP.NET Core (Blazor Server), EF Core + PostgreSQL, QuestPDF 2026.9.2, ClosedXML 0.105.1,
PdfPig (só nos testes), xUnit + FluentAssertions + Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-14-exportacao-da-produtividade-design.md`. Leia a spec inteira antes de
começar; as seções citadas abaixo têm os textos exatos.

## Restrições globais

- Comandos pesados, um por vez: `dotnet build -m:1` e depois `dotnet test --no-build` (com `--filter` quando o passo
  indicar). A máquina reinicia sozinha com carga. Nada de dois builds ou testes em paralelo.
- Git só pelo PowerShell: o `git` não está no PATH do Bash. Antes de cada commit, confira que o branch é
  `worktree-agent-ad103341d0c966c94`.
- Commits em português, no estilo do `git log`, terminando com a linha
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push, sem merge, sem PR.
- `TreatWarningsAsErrors` está ligado: aviso de pacote (NU1903) se resolve fixando a versão corrigida em
  `Directory.Packages.props`, como `System.Security.Cryptography.Xml`.
- Versões fixas: `QuestPDF` 2026.9.2, `ClosedXML` 0.105.1. PdfPig na versão estável mais recente, fixada.
- Não editar `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css` nem `tokens.css`. Só classes `aj-` que já
  existem.
- Nunca usar nem alterar o compose `atividades-testes` (porta 5133) nem o banco da porta 5544.
- Todo texto visível é o da spec, com acentuação. Datas em pt-BR com calendário gregoriano fixo, sem depender da
  cultura da thread.
- A Application não referencia QuestPDF, ClosedXML, EF nem a Web.
- Na Web, dados só pelo `IDespachante` ou, em endpoint, pelo `ExecutorDeRequisicoes`
  (`WebSoPeloDespachanteTests`).

## Foco da revisão

1. **Dois downloads ao mesmo tempo:** a inicialização estática dos geradores (licença, fontes, motor gráfico) não
   pode correr duas vezes nem falhar em paralelo. Teste na Tarefa 5 e na 6.
2. **Atividade com dois responsáveis:** "Parte concluída em" é a do produtor do relatório, nunca a do colega. Teste
   na Tarefa 7.
3. **Conclusão perto da meia-noite:** as datas das células são do dia no fuso do escritório. Uma aprovação em
   01/10 02:30 UTC sai como 30/09/2026, e a parte concluída às 23:30 do dia da entrega é no prazo. Teste na Tarefa 8.
4. **Nome do produtor sem letra latina** (só emoji ou ideogramas): o nome do arquivo não pode ficar vazio nem
   inválido, e sai `produtividade-2026-11`. Teste na Tarefa 8.
5. **Valores no tamanho máximo do domínio** (título 200, cliente 200, processo 25 + 200, área 100): cabem nos limites
   do modelo (`Texto` até 500) e não derrubam o download. Teste na Tarefa 8.

---

## Estrutura de arquivos

**Application**
- `Application/Comum/ConversaoDeFuso.cs` — vem da #9 (Tarefa 1).
- `Application/Comum/ArquivoParaBaixar.cs` — o tipo que sai de `Documentos/PortasDeDocumentos.cs` (Tarefa 2).
- `Application/Atividades/TextosDeSituacao.cs` e `TextosDeProdutividade.cs` (Tarefa 3).
- `Application/Relatorios/`:
  - `Relatorio.cs`: o modelo e a validação;
  - `CelulaDoRelatorio.cs`;
  - `FormatoDeRelatorio.cs`;
  - `FormatacaoDeRelatorio.cs`;
  - `NomeDeArquivo.cs`;
  - `IGeradorDeRelatorio.cs`

  (Tarefa 4).
- `Application/Atividades/AcessoAProdutividade.cs` — a verificação de acesso e de produtor, comum ao painel e ao
  arquivo (Tarefa 9).
- `Application/Atividades/MontadorDoRelatorioDeProdutividade.cs` (Tarefa 8).
- `Application/Atividades/ExportarProdutividadeDoProdutor.cs` (Tarefa 9).

**Infrastructure**
- `Infrastructure/Relatorios/`:
  - `GeradorDePdf.cs` (Tarefa 5);
  - `GeradorDeExcel.cs` (Tarefa 6);
  - `GeradorDeRelatorio.cs` (Tarefa 6);
  - `RecursosDeRelatorio.cs`: leitura das fontes e da logo embutidas (Tarefa 5);
  - `Fontes/`: os quatro TTF e `OFL-HankenGrotesk.txt` e `OFL-Newsreader.txt` (Tarefa 5).
- `Persistencia/Repositorios/AtividadeRepositorio.cs`: `ListarRealizadasAsync` (Tarefa 7).

**Web**
- `Web/Infra/RelatoriosEndpoints.cs` e `Program.cs` (Tarefa 10).
- `Components/Produtores/PainelDeProdutividade.razor` (Tarefa 11).

**Docs**
- `docs/licencas-de-terceiros.md` (Tarefa 5).
- Emendas nas specs (Tarefa 12).

---

### Tarefa 1: fuso do escritório na Application (o commit da #9) — JÁ NA `main`

A #9 entrou na `main` antes desta entrega: `ConversaoDeFuso`, os dois membros novos de `ICalendarioDoEscritorio` e o
`CalendarioFixo` já existem. Só o Passo 2 pode faltar: confira se `CalendarioDoEscritorioTests` já cobre o `Kind`
`Unspecified`. Se não cobrir, acrescente o teste e faça commit. Os Passos 1, 3 e 5 não se aplicam.

**Arquivos (referência):** os do commit `d8179d8`:
- `Application/Comum/ConversaoDeFuso.cs`;
- `Application/Comum/Portas.cs`;
- `Infrastructure/Comum/CalendarioDoEscritorio.cs`;
- `Web/Infra/FusoDoEscritorio.cs`;
- `tests/.../CalendarioDoEscritorioTests.cs`;
- `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs`.

**Interfaces:**
- Produz:
  - `ICalendarioDoEscritorio.ParaLocal(DateTime utc) : DateTime` (`Kind` `Unspecified`; entrada `Unspecified` é
    tratada como UTC);
  - `ICalendarioDoEscritorio.InicioDoDiaEmUtc(DateOnly dia) : DateTime`;
  - `ConversaoDeFuso.ParaLocal(TimeZoneInfo, DateTime)` e `ConversaoDeFuso.InicioDoDiaEmUtc(TimeZoneInfo, DateOnly)`;
  - `CalendarioFixo` (testes) implementando os dois, com `America/Sao_Paulo`.

- [ ] **Passo 1:** No PowerShell, `git -C <worktree> cherry-pick d8179d8`. Se o commit não existir mais, recrie o
  mesmo conteúdo a partir de `git show d8179d8` no worktree da #9 (`agent-a29c3dab19e572b31`). Se nem isso existir,
  escreva os membros da interface acima, com o corpo de `FusoDoEscritorio.InicioDoDiaEmUtc` atual movido para
  `ConversaoDeFuso`.
- [ ] **Passo 2:** Acrescente a `CalendarioDoEscritorioTests` (se ainda não houver) o teste
  `ParaLocal_trata_unspecified_como_utc_e_devolve_unspecified`: `ParaLocal(new DateTime(2026,10,1,2,30,0, Unspecified))`
  é `2026-09-30 23:30` com `Kind` `Unspecified`.
- [ ] **Passo 3:** `dotnet build -m:1`. Esperado: sem erros.
- [ ] **Passo 4:** `dotnet test --no-build --filter "FullyQualifiedName~CalendarioDoEscritorio|FullyQualifiedName~FusoDoEscritorio|FullyQualifiedName~Produtividade"`.
  Esperado: tudo passa.
- [ ] **Passo 5:** Commit. Se o cherry-pick entrou limpo, o commit dele já vale; o teste novo vai num commit
  `test: ParaLocal trata Kind Unspecified como UTC`.

### Tarefa 2: `ArquivoParaBaixar` em `Comum`, com tipo de conteúdo

**Arquivos:**
- Criar `src/AtividadesJuridicas.Application/Comum/ArquivoParaBaixar.cs`.
- Remover o tipo de `src/AtividadesJuridicas.Application/Documentos/PortasDeDocumentos.cs:120`.
- Ajustar os `using` onde o compilador pedir: `BaixarDocumento.cs`, `DocumentosEndpoints.cs` e os testes que o citam
  (`grep -rn ArquivoParaBaixar src tests`).
- Teste: `tests/AtividadesJuridicas.UnitTests/Application/DocumentosTests.cs`.

**Interfaces:**
- Produz `public sealed record ArquivoParaBaixar(string NomeArquivo, long TamanhoBytes, Stream Conteudo, string TipoDeConteudo = "application/octet-stream") : IAsyncDisposable, IDisposable`,
  no namespace `AtividadesJuridicas.Application.Comum`.

- [ ] **Passo 1: o teste.** Em `DocumentosTests`, `Arquivo_baixado_tem_o_tipo_neutro_por_padrao`: o
  `ArquivoParaBaixar` de um download de documento tem `TipoDeConteudo == "application/octet-stream"`.
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha de compilação (`TipoDeConteudo` não existe).
- [ ] **Passo 3:** Mover o record para `Comum`, com o parâmetro novo. `DocumentosEndpoints` continua mandando
  `DocumentosOpcoes.TipoDeConteudoPadrao` e não lê o campo novo. Ponha um comentário dizendo que o documento nunca é
  interpretado pelo navegador.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~Documento|FullyQualifiedName~ExecutorDeRequisicoes"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `refactor(app): ArquivoParaBaixar passa para Comum e ganha o tipo de conteúdo`.

### Tarefa 3: textos compartilhados na Application

**Arquivos:**
- Criar:
  - `src/AtividadesJuridicas.Application/Atividades/TextosDeSituacao.cs`;
  - `src/AtividadesJuridicas.Application/Atividades/TextosDeProdutividade.cs`.
- Modificar:
  - `src/AtividadesJuridicas.Web/Components/Atividades/RotulosDeAtividade.cs`: `Status` e `SituacaoNoPlural`
    delegam;
  - `src/AtividadesJuridicas.Web/Components/Produtores/RotulosDeProdutividade.cs`: `Coluna` e `Mes` delegam.
- Teste: criar `tests/AtividadesJuridicas.UnitTests/Application/TextosCompartilhadosTests.cs`.

**Interfaces:**
- Produz:
  - `TextosDeSituacao.Status(StatusAtividade) : string`;
  - `TextosDeSituacao.StatusNoPlural(StatusAtividade) : string`;
  - `TextosDeProdutividade.Coluna(int complexidade) : string` ("Complexidade 2");
  - `TextosDeProdutividade.Mes(DateOnly mes) : string` ("novembro/2026", com cultura pt-BR fixa).

- [ ] **Passo 1: os testes.**
  - `Status_tem_os_nomes_de_hoje`: os nove valores (com "Em andamento", "Suspensa" e "Cancelada", da #7) e os textos
    atuais de `RotulosDeAtividade.Status`.
  - `StatusNoPlural_tem_os_nomes_de_hoje`: os nove plurais.
  - `Textos_de_produtividade_nao_dependem_da_cultura_da_thread`: com a cultura `ar-SA`, `Mes(2026-10-01)` é
    "outubro/2026" e `Coluna(2)` é "Complexidade 2".
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha (as classes não existem).
- [ ] **Passo 3:** Mover os `switch` e a formatação para as classes novas, e a Web passa a delegar. Ponha no topo de
  cada classe nova um comentário com a convenção da seção 9 da spec.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~TextosCompartilhados|FullyQualifiedName~RotulosDeProdutividade|FullyQualifiedName~Atividades"`.
  Esperado: passa, inclusive os testes atuais da Web.
- [ ] **Passo 5:** Commit `refactor: textos da situação e da produtividade na Application, com a Web delegando`.

### Tarefa 4: modelo de relatório, formatação, nome de arquivo e porta

**Arquivos:** criar em `src/AtividadesJuridicas.Application/Relatorios/`:
- `Relatorio.cs`;
- `CelulaDoRelatorio.cs`;
- `FormatoDeRelatorio.cs`;
- `FormatacaoDeRelatorio.cs`;
- `NomeDeArquivo.cs`;
- `IGeradorDeRelatorio.cs`.

Testes: criar `tests/AtividadesJuridicas.UnitTests/Application/RelatoriosTests.cs` e modificar
`tests/AtividadesJuridicas.UnitTests/ArquiteturaTests.cs`.

**Interfaces (produz):**
```csharp
public enum OrientacaoDoRelatorio { Retrato = 1, Paisagem = 2 }
public enum TipoDeColuna { Texto = 1, TextoLongo = 2, Data = 3, DataHora = 4, Numero = 5 }
public enum FormatoDeRelatorio { Pdf = 1, Excel = 2 }

public abstract record CelulaDoRelatorio;            // e os casos:
public sealed record CelulaDeTexto(string? Valor) : CelulaDoRelatorio;      // vale para Texto e TextoLongo
public sealed record CelulaDeData(DateOnly? Valor) : CelulaDoRelatorio;
public sealed record CelulaDeDataHora(DateTime? Valor) : CelulaDoRelatorio; // hora local, Kind Unspecified
public sealed record CelulaDeNumero(int? Valor) : CelulaDoRelatorio;

public sealed record ColunaDoRelatorio(string Titulo, TipoDeColuna Tipo, float Peso = 1, string? TextoQuandoZero = null);
public sealed record GrupoDaTabela(string? Titulo, IReadOnlyList<IReadOnlyList<CelulaDoRelatorio>> Linhas);
public sealed record TabelaDoRelatorio(string Titulo, IReadOnlyList<ColunaDoRelatorio> Colunas,
    IReadOnlyList<GrupoDaTabela> Grupos, string TextoDeVazio, string? RotuloDoGrupo = null);  // valida no construtor
public sealed record TotalDoRelatorio(string Rotulo, int Valor, bool Destaque = false);
public sealed record ItemDoCabecalho(string Rotulo, string Valor);
public sealed record Relatorio(string Titulo, string NomeDoArquivo, OrientacaoDoRelatorio Orientacao,
    IReadOnlyList<ItemDoCabecalho> Cabecalho, IReadOnlyList<TotalDoRelatorio> Totais,
    IReadOnlyList<TabelaDoRelatorio> Tabelas, DateTime EmitidoEm, string? EmitidoPor,
    string? Aviso = null, string? Observacao = null);                                         // valida no construtor

public static class RelatorioLimites { TextoMaximo = 500; TextoLongoMaximo = 4000; AvisoMaximo = 200; ObservacaoMaxima = 600; NomeDeArquivoMaximo = 80; }
public static class FormatacaoDeRelatorio { public static string Texto(CelulaDoRelatorio celula, ColunaDoRelatorio coluna); }
public static class NomeDeArquivo { public static string Limpo(string texto); }
public static class FormatosDeRelatorio
{
    public static bool TentarLer(string? texto, out FormatoDeRelatorio formato);  // "pdf"/"excel", sem diferenciar maiúsculas
    public static string Extensao(this FormatoDeRelatorio f);                     // ".pdf" / ".xlsx"
    public static string TipoDeConteudo(this FormatoDeRelatorio f);               // spec §5.1
}
public interface IGeradorDeRelatorio { ArquivoParaBaixar Gerar(Relatorio relatorio, FormatoDeRelatorio formato); }
```

Validação (`ArgumentException`, spec §4):
- célula do tipo da coluna (`CelulaDeTexto` para `Texto` e `TextoLongo`);
- quantidade de células igual à de colunas;
- `Texto` até 500 e `TextoLongo` até 4.000;
- `Aviso` até 200 e `Observacao` até 600;
- títulos de coluna únicos e diferentes do `RotuloDoGrupo`;
- tabela com pelo menos uma coluna;
- `NomeDoArquivo` igual a `NomeDeArquivo.Limpo(NomeDoArquivo)`.

- [ ] **Passo 1: os testes de `RelatoriosTests`.**
  - `Celula_de_tipo_diferente_da_coluna_e_recusada`;
  - `Linha_com_numero_errado_de_celulas_e_recusada`;
  - `Texto_acima_de_500_e_recusado_e_texto_longo_aceita_4000_mas_nao_4001`;
  - `Titulos_de_coluna_repetidos_ou_iguais_ao_rotulo_do_grupo_sao_recusados`;
  - `Aviso_e_observacao_acima_do_limite_sao_recusados`;
  - `Nome_de_arquivo_nao_limpo_e_recusado`;
  - `Formatacao_de_cada_tipo`: vazia "—"; `Data(2026,11,5)` "05/11/2026"; `DataHora 2026-11-05 14:07` "05/11/2026 14:07";
    `Numero 12` "12"; `Numero 0` com `TextoQuandoZero` "No prazo" e sem ele "0". Roda também com a cultura `ar-SA`.
  - `Nome_limpo`:
    - "Produtividade Rafael Tanaka 2026-11" → "produtividade-rafael-tanaka-2026-11";
    - "  Ação: João/Maria!! " → "acao-joao-maria";
    - "🙂🙂" → "relatorio";
    - texto de 200 letras → 80 caracteres sem hífen no fim.
  - `Formatos`:
    - `TentarLer("PDF")` → `Pdf`, `TentarLer("excel")` → `Excel`;
    - `TentarLer("xlsx")` e `TentarLer(null)` → falso;
    - extensões e tipos de conteúdo da spec §5.1.
- [ ] **Passo 2: o teste em `ArquiteturaTests`.** `Application_nao_referencia_geradores_de_arquivo`: as referências
  do assembly não começam com "QuestPDF", "ClosedXML" nem "DocumentFormat".
- [ ] **Passo 3:** `dotnet build -m:1`. Esperado: falha de compilação.
- [ ] **Passo 4:** Implementar os tipos. Em `NomeDeArquivo.Limpo`:
  1. normalizar para FormD e tirar as marcas;
  2. passar para minúsculas (invariante);
  3. trocar `[^a-z0-9]+` por "-";
  4. tirar os hífens das pontas;
  5. cortar em 80 e tirar o hífen final de novo;
  6. se ficar vazio, usar "relatorio".
- [ ] **Passo 5:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~RelatoriosTests|FullyQualifiedName~ArquiteturaTests"`.
  Esperado: passa.
- [ ] **Passo 6:** Commit `feat(app): modelo neutro de relatório, formatação de célula, nome de arquivo e porta do gerador`.

### Tarefa 5: gerador de PDF (QuestPDF), fontes, logo e licenças

**Arquivos:**
- Modificar:
  - `Directory.Packages.props`: `QuestPDF` 2026.9.2 e `UglyToad.PdfPig`;
  - `src/AtividadesJuridicas.Infrastructure/AtividadesJuridicas.Infrastructure.csproj`: `PackageReference QuestPDF`,
    `EmbeddedResource` das fontes e da logo;
  - `tests/AtividadesJuridicas.IntegrationTests/AtividadesJuridicas.IntegrationTests.csproj`: `PackageReference UglyToad.PdfPig`.
- Criar:
  - `Infrastructure/Relatorios/Fontes/HankenGrotesk-Regular.ttf`, `HankenGrotesk-SemiBold.ttf`,
    `HankenGrotesk-Bold.ttf`, `Newsreader-Medium.ttf`, `OFL-HankenGrotesk.txt`, `OFL-Newsreader.txt`;
  - `Infrastructure/Relatorios/RecursosDeRelatorio.cs`;
  - `Infrastructure/Relatorios/GeradorDePdf.cs`;
  - `docs/licencas-de-terceiros.md`.
- Teste: criar `tests/AtividadesJuridicas.IntegrationTests/GeradorDePdfTests.cs`, com um construtor de relatório de
  exemplo compartilhado com a Tarefa 6 em `tests/AtividadesJuridicas.IntegrationTests/RelatorioDeExemplo.cs`.

**Interfaces:**
- Consome: Tarefa 4.
- Produz:
  - `public sealed class GeradorDePdf { public static void Inicializar(); public byte[] Gerar(Relatorio relatorio); }`.
    `Inicializar` é idempotente e seguro entre threads (`Lazy<bool>`), e `Gerar` o chama.
  - `RecursosDeRelatorio.Abrir(string nome) : Stream`, que lê os recursos embutidos.

O que entra em cada parte:
- **Autorização (14/12/2026).** O usuário autorizou baixar os quatro TTF (subconjunto latino) do CDN do Fontsource e
  as licenças OFL do repositório `google/fonts`, e versioná-los no repositório.
- **Fontes.** São os TTF estáticos do subconjunto latino, por exemplo
  `https://cdn.jsdelivr.net/fontsource/fonts/hanken-grotesk@latest/latin-{400,600,700}-normal.ttf` e
  `https://cdn.jsdelivr.net/fontsource/fonts/newsreader@latest/latin-500-normal.ttf`. Baixe para o scratchpad,
  confira que abrem como TrueType e copie para o projeto com os nomes da spec §5.3. A licença OFL de cada família vem
  do repositório `google/fonts` (`ofl/hankengrotesk/OFL.txt` e `ofl/newsreader/OFL.txt`).
- **Logo.** No `.csproj`:
  `<EmbeddedResource Include="..\AtividadesJuridicas.Web\wwwroot\img\logo-horizontal-compacta-claro.svg" Link="Relatorios\logo.svg" LogicalName="Relatorios.logo.svg" />`.
  As fontes ganham `LogicalName` `Relatorios.Fontes.<arquivo>`.
- **Inicialização** (spec §5.2):
  - `Settings.License = LicenseType.Community`;
  - `Settings.CheckIfAllTextGlyphsAreAvailable = false`;
  - `Settings.UseEnvironmentFonts = false`, se existir na versão;
  - `FontManager.RegisterFontWithCustomName("Hanken Grotesk", ...)` para os três pesos e
    `RegisterFontWithCustomName("Newsreader", ...)`;
  - estilo padrão `FontFamily("Hanken Grotesk", "Lato")`.
- **Desenho:** spec §5.4. Para as datas e os números use `FormatacaoDeRelatorio.Texto`; não formate nada no gerador.
- **`docs/licencas-de-terceiros.md`:** o texto da spec §10, com a autodeclaração datada de 14/12/2026 e a fonte
  https://www.questpdf.com/license/community.html.

- [ ] **Passo 1: os testes de `GeradorDePdfTests`.** Abra o PDF com `PdfDocument.Open(bytes)`. Compare o texto
  extraído com `string.Join(" ", page.GetWords().Select(w => w.Text))`, com os espaços colapsados, e nunca os bytes.
  - `Pdf_tem_titulo_cabecalho_colunas_grupos_com_quantidade_e_rodape`: contém o título, "Produtor: …", os títulos das
    colunas, "Complexidade 1 (2)", "Nenhuma atividade.", "No prazo", "Emitido em 05/11/2026 14:07 por Diana Diretora"
    e "Página 1 de 1".
  - `Pdf_sem_emitido_por_omite_o_por`: contém "Emitido em 05/11/2026 14:07" e não contém " por ".
  - `Pdf_com_aviso_repete_a_faixa_em_todas_as_paginas`: com 150 linhas, `NumberOfPages >= 2`, e cada página contém o
    aviso pelo menos duas vezes (topo e pé).
  - `Pdf_embute_as_duas_familias_da_marca`: os `Letter.FontName` incluem um que contém "Hanken" e outro que contém
    "Newsreader".
  - `Glifo_ausente_nao_derruba_a_geracao`: título "Relatório 🙂 测试 ✓" gera bytes que começam com "%PDF".
  - `Texto_longo_de_4000_caracteres_atravessa_a_pagina_e_sai_inteiro`: uma tabela `TextoLongo`, uma linha com 4.000
    caracteres (palavras de 9 letras e espaço) e retrato; `NumberOfPages >= 2` e o texto extraído contém a sequência
    inteira, com os espaços normalizados.
  - `Paisagem_tem_pagina_mais_larga_que_alta`: `page.Width > page.Height`.
  - `Geracoes_em_paralelo_nao_falham`: oito `Task.Run(() => new GeradorDePdf().Gerar(exemplo))` ao mesmo tempo,
    todas começando com "%PDF" (Foco 1).
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha (o `GeradorDePdf` não existe).
- [ ] **Passo 3:** Pacotes, recursos, `RecursosDeRelatorio`, `GeradorDePdf` e `docs/licencas-de-terceiros.md`.
- [ ] **Passo 4:** `dotnet build -m:1`. Esperado: sem avisos. Se vier NU1903 de algum pacote transitivo, fixe a
  versão corrigida em `Directory.Packages.props` com o comentário existente.
- [ ] **Passo 5:** `dotnet test --no-build --filter "FullyQualifiedName~GeradorDePdfTests"`. Esperado: passa.
- [ ] **Passo 6:** Abra um PDF de exemplo (grave no scratchpad dentro de um teste temporário, ou pelo depurador) e
  confira a olho a logo, as fontes e a faixa. Não deixe o teste temporário no código.
- [ ] **Passo 7:** Commit `feat(infra): gerador de PDF dos relatórios, com as fontes da marca e a logo embutidas; licenças de terceiros`.

### Tarefa 6: gerador de Excel (ClosedXML) e o gerador da porta

**Arquivos:**
- Modificar:
  - `Directory.Packages.props`: `ClosedXML` 0.105.1;
  - `src/AtividadesJuridicas.Infrastructure/AtividadesJuridicas.Infrastructure.csproj`;
  - `src/AtividadesJuridicas.Infrastructure/DependencyInjection.cs`.
- Criar `Infrastructure/Relatorios/GeradorDeExcel.cs` e `Infrastructure/Relatorios/GeradorDeRelatorio.cs`.
- Teste: criar `tests/AtividadesJuridicas.IntegrationTests/GeradorDeExcelTests.cs`.

**Interfaces:**
- Consome: Tarefas 4 e 5 (`RecursosDeRelatorio.Abrir`, `GeradorDePdf`, `RelatorioDeExemplo`).
- Produz:
  - `public sealed class GeradorDeExcel { public byte[] Gerar(Relatorio relatorio); }`, com o motor gráfico
    estático e idempotente: `DefaultGraphicEngine.CreateOnlyWithFonts(Hanken Regular)`, usado em
    `new XLWorkbook(new LoadOptions { GraphicEngine = ... })`;
  - `public sealed class GeradorDeRelatorio : IGeradorDeRelatorio`, que devolve
    `new ArquivoParaBaixar(relatorio.NomeDoArquivo + formato.Extensao(), bytes.Length, new MemoryStream(bytes), formato.TipoDeConteudo())`;
  - registro `servicos.AddSingleton<IGeradorDeRelatorio, GeradorDeRelatorio>()`.

O desenho está na spec §5.5. Largura das colunas pelo número de caracteres, sem `AdjustToContents`. Os nomes de aba
saem de uma função interna `NomeDeAba(string titulo, ISet<string> usados)`.

- [ ] **Passo 1: os testes de `GeradorDeExcelTests`.** Abra o arquivo com `new XLWorkbook(new MemoryStream(bytes))`.
  - `Resumo_e_a_primeira_aba_com_cabecalho_totais_e_emissao`: aba 1 "Resumo"; os totais são números; "Emitido em" é
    `DateTime`.
  - `Sem_emitido_por_a_linha_nao_existe`.
  - `Tabela_agrupada_vira_lista_unica_com_a_coluna_do_grupo`: a aba "Atividades concluídas" tem "Complexidade" em A1
    e as linhas dos grupos em sequência; existe uma tabela do Excel com filtro; o painel fica congelado.
  - `Datas_e_numeros_tem_tipo_e_formato`: a célula de data tem `DataType == XLDataType.DateTime` e
    `Style.NumberFormat.Format == "dd/mm/yyyy"`; a de data e hora, "dd/mm/yyyy hh:mm"; o número tem
    `XLDataType.Number`, e o zero continua 0.
  - `Texto_que_parece_formula_continua_texto`: "=1+1", "+5", "-3" e "@x" ficam com `HasFormula == false`,
    `DataType == Text` e `Style.IncludeQuotePrefix == true`.
  - `Nomes_de_aba_sao_saneados_unicos_e_resumo_e_reservado`: as tabelas "Resumo", "A/B:C*?", o mesmo título de 40
    caracteres duas vezes e "" viram "Resumo (2)", "ABC", o título cortado em 31, ele de novo com " (2)" dentro dos
    31, e "Tabela".
  - `Tabela_vazia_tem_so_cabecalho_e_texto_de_vazio`: a linha 2 tem o `TextoDeVazio` e a aba não tem nenhuma tabela
    do Excel.
  - `Aviso_na_primeira_linha_de_cada_aba`.
  - `Texto_longo_tem_quebra_de_linha`: `Style.Alignment.WrapText == true` e a coluna com largura 80.
  - `Arquivo_passa_no_validador_do_open_xml`:
    `new OpenXmlValidator().Validate(SpreadsheetDocument.Open(stream, false))` vazio.
  - `Geracoes_em_paralelo_nao_falham` (Foco 1).
  - `Gerador_da_porta_da_nome_tipo_e_tamanho`: para `Pdf`, "x.pdf", "application/pdf" e `TamanhoBytes` igual ao
    comprimento do fluxo; para `Excel`, ".xlsx" e o tipo da planilha.
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha (o `GeradorDeExcel` não existe).
- [ ] **Passo 3:** Implementar e registrar.
- [ ] **Passo 4:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~GeradorDeExcelTests"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `feat(infra): gerador de Excel dos relatórios e a implementação da porta`.

### Tarefa 7: os dados a mais de cada atividade realizada

**Arquivos:**
- Modificar:
  - `src/AtividadesJuridicas.Application/Atividades/PortasDeAtividades.cs:66` (`AtividadeRealizada`);
  - `src/AtividadesJuridicas.Infrastructure/Persistencia/Repositorios/AtividadeRepositorio.cs:91-110`;
  - `tests/AtividadesJuridicas.UnitTests/Application/Falsos.cs:405-413`.
- Teste: modificar `tests/AtividadesJuridicas.IntegrationTests/ProdutividadeTests.cs`.

**Interfaces (produz):**
```csharp
public sealed record AtividadeRealizada(Guid Id, string Titulo, int Complexidade, DateTime ConcluidaEm, string? ClienteNome,
    string? ProcessoNumero = null, string? ProcessoTitulo = null, string? AreaNome = null,
    DateOnly? DataEntrega = null, DateTime? ParteConcluidaEm = null);
```
`ParteConcluidaEm` é o `ConcluidoEm` da entrada de `Responsaveis` com `UsuarioId == responsavelId`. Processo e área
são lidos com `IgnoreQueryFilters()`, como o cliente. O número é `NumeroCnj?.Formatado`. O falso faz o mesmo em
memória.

- [ ] **Passo 1: os testes em `ProdutividadeTests` (integração).**
  - `Realizada_traz_processo_area_entrega_e_a_parte_do_proprio_produtor`: uma atividade com processo de número CNJ,
    área e entrega em 20/10. Dois responsáveis, Pedro e Paula, que concluem as partes em instantes diferentes (mude o
    relógio entre as conclusões). A lista do Pedro traz o número formatado, o título, a área, 20/10 e a conclusão
    **do Pedro**; a da Paula, a dela (Foco 2).
  - `Processo_e_area_excluidos_continuam_identificados`: exclua o processo e a área depois da aprovação, ou marque
    como excluídos pelo meio que os testes atuais usam; os nomes continuam vindo.
- [ ] **Passo 2:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~ProdutividadeTests"`.
  Esperado: os testes novos falham (campos nulos).
- [ ] **Passo 3:** Implementar no repositório e no falso.
- [ ] **Passo 4:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~Produtividade"`.
  Esperado: passa, inclusive os testes antigos.
- [ ] **Passo 5:** Commit `feat(infra): atividade realizada traz processo, área, entrega e a conclusão da parte do produtor`.

### Tarefa 8: o montador do relatório de produtividade

**Arquivos:**
- Criar `src/AtividadesJuridicas.Application/Atividades/MontadorDoRelatorioDeProdutividade.cs`.
- Teste: criar `tests/AtividadesJuridicas.UnitTests/Application/RelatorioDeProdutividadeTests.cs`.

**Interfaces:**
- Consome: Tarefas 1, 3, 4 e 7.
- Produz:
```csharp
public static class MontadorDoRelatorioDeProdutividade
{
    // produtividade.Ativo (campo do redesenho) decide o " (inativo)"; o record tem PerfilNome, NumeroOab e Ativo.
    public static Relatorio Montar(ProdutividadeDoProdutor produtividade, DateOnly mes,
        ICalendarioDoEscritorio calendario, DateTime emitidoEmUtc, string? emitidoPor);
    public static int? DiasDeAtraso(DateOnly? entrega, DateTime? parteConcluidaEmUtc, ICalendarioDoEscritorio calendario);
}
```
Os textos exatos (título, cabeçalho, totais, colunas, observação e nome do arquivo) estão na spec §7.4; copie-os de
lá. Os pesos das colunas: Título 3, Cliente 2, Processo 3, Área 1,5, as três datas 1,2, Dias de atraso 1.

- [ ] **Passo 1: os testes de `RelatorioDeProdutividadeTests`** (use `CalendarioFixo` da Tarefa 1).
  - `Tres_grupos_sempre_presentes_com_texto_de_vazio`.
  - `Totais_por_complexidade_total_e_entregues_com_atraso`: rótulos e valores na ordem da spec, com Total em
    destaque.
  - `Dias_de_atraso`:
    - entrega 20/10 e parte em 19/10 → 0;
    - em 20/10 23:30 local (21/10 02:30 UTC) → 0 (Foco 3);
    - em 23/10 → 3;
    - sem entrega → nulo;
    - sem parte → nulo.
  - `Celulas_de_data_sao_do_dia_no_fuso`: `ConcluidaEm` 2026-10-01 02:30 UTC sai como `CelulaDeData(2026-09-30)`
    (Foco 3).
  - `Processo_com_numero_e_titulo_so_titulo_ou_vazio`: "0001234-56.2026.8.26.0100 — Cobrança", "Cobrança" e célula
    vazia.
  - `Cabecalho_marca_inativo_e_periodo`: "Produtor: Iara (inativo)" e "Período: novembro/2026".
  - `Observacao_emissao_orientacao_e_nome_do_arquivo`: o texto exato da observação; `EmitidoPor` repassado;
    `EmitidoEm` em hora local; paisagem; `produtividade-rafael-tanaka-2026-11`.
  - `Nome_sem_letras_latinas_vira_so_produtividade_e_mes`: "🙂 李" → `produtividade-2026-11` (Foco 4).
  - `Valores_no_tamanho_maximo_do_dominio_montam_sem_erro`: título e cliente com 200 caracteres, título de processo
    com 200 e número CNJ, área com 100 (Foco 5).
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha (o montador não existe).
- [ ] **Passo 3:** Implementar.
- [ ] **Passo 4:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~RelatorioDeProdutividadeTests"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `feat(app): montador do relatório de produtividade, com o atraso pela parte do produtor`.

### Tarefa 9: o caso de uso `ExportarProdutividadeDoProdutor`

**Arquivos:**
- Criar:
  - `src/AtividadesJuridicas.Application/Atividades/AcessoAProdutividade.cs`;
  - `src/AtividadesJuridicas.Application/Atividades/ExportarProdutividadeDoProdutor.cs`.
- Modificar `src/AtividadesJuridicas.Application/Atividades/ObterProdutividadeDoProdutor.cs`, que passa a usar o
  ponto comum.
- Teste: modificar `tests/AtividadesJuridicas.UnitTests/Application/ProdutividadeTests.cs` e, se o cenário pedir, o
  falso do gerador em `Falsos.cs` (`GeradorDeRelatorioFalso`, que guarda o último `Relatorio` e o formato).

**Interfaces:**
- Consome: Tarefas 1, 4, 7 e 8.
- Produz:
```csharp
// Resultado do ponto comum: o produtor (Usuario) ou a falha pronta.
internal static class AcessoAProdutividade
{
    public static Task<(UsuarioAutenticado? Ator, Usuario? Produtor, TipoErro? Erro, string? Mensagem)> VerificarAsync(
        IContextoDeAcesso contexto, IUsuarioRepositorio usuarios, IPerfilRepositorio perfis, Guid produtorId,
        Func<string?>? validar, CancellationToken ct);   // validar roda entre o acesso e o produtor (spec §7.1)
}
public sealed record ExportarProdutividadeDoProdutor(Guid ProdutorId, string? Mes, string? Formato)
    : IRequisicao<Resultado<ArquivoParaBaixar>>, IConsultaAuditavel;
    // TipoRecurso "Produtividade"; Acao Baixou; RecursoId ProdutorId;
    // Detalhe DetalheDeConsulta.Serializar(new { mes = Corte(Mes), formato = Corte(Formato) }), com Corte em 20 caracteres
public sealed class ExportarProdutividadeDoProdutorManipulador(IContextoDeAcesso contexto, IUsuarioRepositorio usuarios,
    IPerfilRepositorio perfis, IAtividadeRepositorio atividades, ICalendarioDoEscritorio calendario, IRelogio relogio,
    IGeradorDeRelatorio gerador) : IManipulador<ExportarProdutividadeDoProdutor, Resultado<ArquivoParaBaixar>>;
```
A ordem e as mensagens estão na tabela da spec §7.1. O mês é lido com
`DateOnly.TryParseExact(mes, "yyyy-MM", InvariantCulture)`. "Posterior ao mês corrente" se compara ao primeiro dia
do mês de `calendario.Hoje`. Os grupos vêm de `ListarRealizadasAsync` agrupados como em `ObterProdutividadeDoProdutor`:
extraia esse agrupamento para um método estático usado pelos dois.

- [ ] **Passo 1: os testes em `ProdutividadeTests` (unitários).**
  - `Exportar_producao_recebe_acesso_negado_mesmo_com_mes_e_formato_invalidos`.
  - `Exportar_valida_mes_ausente_malformado_anterior_a_2000_e_futuro`: `null`, "2026-13", "11/2026", "2026-1", "1999-12" e o mês seguinte ao de `Hoje`,
    com as mensagens exatas.
  - `Exportar_valida_formato`: `null`, "xlsx" e "doc" dão "Formato inválido. Use pdf ou excel."; "PDF" é aceito.
  - `Exportar_produtor_inexistente_ou_de_diretoria_nao_e_encontrado`.
  - `Exportar_gera_com_o_formato_pedido_e_os_numeros_do_painel`: com o mesmo cenário de `ConcluidaAsync`, o
    `GeradorDeRelatorioFalso` recebe `Excel`, e os totais do relatório batem com `Obter` no mesmo mês.
  - `Exportar_e_consulta_auditavel_com_mes_e_formato_cortados`: `Detalhe` de um `Mes` de 50 caracteres tem 20.
  - `Painel_continua_respondendo_como_antes`: os testes atuais de `Obter` passam sem mudança.
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha (o caso de uso não existe).
- [ ] **Passo 3:** Implementar. `RegistroDeManipuladoresTests` confere o registro automático.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ProdutividadeTests|FullyQualifiedName~RegistroDeManipuladores"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `feat(app): exportar a produtividade do produtor em PDF ou Excel`.

### Tarefa 10: o endpoint `/relatorios/produtividade/{id}`

**Arquivos:**
- Criar `src/AtividadesJuridicas.Web/Infra/RelatoriosEndpoints.cs`.
- Modificar `src/AtividadesJuridicas.Web/Program.cs`:
  - `MapRelatorios()` depois de `MapDocumentos()`;
  - `opcoes.Events.OnRedirectToLogin` e `OnRedirectToAccessDenied` no `AddCookie`.
- Teste: criar `tests/AtividadesJuridicas.IntegrationTests/RelatoriosWebTests.cs`.

**Interfaces:**
- Consome: Tarefa 9.
- Produz:
  - `RelatoriosEndpoints.MapRelatorios(this IEndpointRouteBuilder)`, com `GET /relatorios/produtividade/{produtorId:guid}`;
  - `RelatoriosEndpoints.Prefixo = "/relatorios/"`;
  - `RelatoriosEndpoints.ResponderSemPaginaDeStatus(HttpContext, int status)`, que desliga o
    `IStatusCodePagesFeature` e grava o status.

Comportamento:
- **Parâmetros.** `[FromQuery] string? mes` e `[FromQuery] string? formato` vão como estão para a requisição.
- **Erros.** 400, 403 e 404 respondem sem corpo e sem a página de status.
- **Sucesso.** `Results.File(arquivo.Conteudo, arquivo.TipoDeConteudo, arquivo.NomeArquivo)`, com `nosniff` e
  `no-store`.
- **Cookie.** Nos dois eventos, se `context.Request.Path.StartsWithSegments("/relatorios")`, responda 401 sem
  página de status; senão, siga com o redirecionamento padrão (`context.Response.Redirect(context.RedirectUri)`).

- [ ] **Passo 1: os testes de `RelatoriosWebTests`.**
  - `Diretor_baixa_pdf_e_excel_como_anexo_com_nome_e_tipo`: os dois formatos dão 200; `Content-Type` "application/pdf"
    e o da planilha; `Content-Disposition` attachment com `produtividade-pedro-producao-<aaaa-MM>.pdf`; `nosniff`;
    `no-store`; o corpo começa com "%PDF", e o do Excel com "PK".
  - `Download_grava_registro_de_acesso_baixou_com_mes_e_formato`: recurso "Produtividade", `RecursoId` Pedro, e
    `Detalhe` contém `"mes":"<aaaa-MM>"` e `"formato":"pdf"`.
  - `Producao_recebe_403_sem_corpo_e_o_acesso_negado_fica_registrado`.
  - `Produtor_inexistente_da_404_sem_corpo`.
  - `Mes_ou_formato_invalidos_dao_400_sem_corpo`: o conteúdo é vazio e não contém "não encontrada".
  - `Sem_sessao_da_401_sem_redirecionar`: cliente sem cookie, `AllowAutoRedirect = false`: 401 e sem `Location`.
  - `Documentos_sem_sessao_continuam_redirecionando_ao_login`: `/documentos/{guid}/baixar` sem cookie dá 302 para
    `/conta/entrar`.
- [ ] **Passo 2:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~RelatoriosWebTests"`.
  Esperado: falha (404 em tudo).
- [ ] **Passo 3:** Implementar.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~RelatoriosWebTests|FullyQualifiedName~DocumentosWebTests|FullyQualifiedName~AutenticacaoWebTests|FullyQualifiedName~WebSoPeloDespachante"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `feat(web): download dos relatórios em /relatorios, com 401 em vez do login e erros sem página`.

### Tarefa 11: os links de exportar no painel

**Arquivos:**
- Modificar `src/AtividadesJuridicas.Web/Components/Produtores/PainelDeProdutividade.razor`.
- Modificar `src/AtividadesJuridicas.Web/Components/Produtores/RotulosDeProdutividade.cs`: o endereço (o `Titulo`
  não existe mais desde o redesenho).
- Teste: modificar `tests/AtividadesJuridicas.IntegrationTests/ProdutoresWebTests.cs` (página por HTTP) e
  `tests/AtividadesJuridicas.IntegrationTests/ProdutorFichaInterativaTests.cs` (bUnit, com o `DespachanteCombinado`
  respondendo a `ObterMeuAcesso` e a `ObterProdutividadeDoProdutor`).

**Interfaces:**
- Consome: Tarefa 10 (rota). O painel não consulta: recebe `Produtividade`, `Mes` e `Carregando` da
  `ProdutorFicha`. `ProdutorNome` e `OnAcessoEncerrado` não existem mais.
- Produz:
  `RotulosDeProdutividade.EnderecoDeExportacao(Guid produtorId, DateOnly mes, FormatoDeRelatorio formato) : string`,
  por exemplo `/relatorios/produtividade/{id}?mes=2026-11&formato=pdf` (o formato em minúsculas: `pdf` ou `excel`).
  O mês é escrito por `Chave(mes)`.

A marcação fica **dentro** do contêiner `aj-painel__botoes aj-painel__botoes--centralizados` do cabeçalho, **depois**
do `<div class="aj-desktop-tablet">` do Mês, fora dele. Só aparece quando `Produtividade is not null && !Carregando`:
```razor
<div class="aj-painel__botoes" role="group" aria-label="Exportar relatório">
    <a href="@…Pdf" download data-enhance-nav="false" aria-label="Exportar em PDF" class="aj-botao aj-botao--secundario aj-botao--compacto aj-botao--com-icone"><Icone Nome="baixar" />PDF</a>
    <a href="@…Excel" download data-enhance-nav="false" aria-label="Exportar em Excel" class="aj-botao aj-botao--secundario aj-botao--compacto aj-botao--com-icone"><Icone Nome="baixar" />Excel</a>
</div>
```
O seletor de Mês continua como o redesenho deixou: no cabeçalho no desktop e no tablet, e num campo acima do painel
no celular. Ponha um comentário Razor explicando o `download`, como em `DocumentosParaBaixar.razor`.

- [ ] **Passo 1: os testes.**
  - `ProdutoresWebTests.Painel_com_numeros_oferece_pdf_e_excel_do_mes_exibido`: o HTML de
    `/produtores/{_pedro}?mes={mês anterior}` contém o grupo com `aria-label="Exportar relatório"` dentro do
    contêiner centralizado, depois do Mês, e os dois links com
    `/relatorios/produtividade/{_pedro}?mes={mês anterior}&formato=pdf` (e `excel`), `download` e
    `data-enhance-nav="false"`. O teste atual `Tela_do_produtor_mostra_o_cabecalho_e_o_painel` continua passando.
  - `ProdutorFichaInterativaTests.Falha_na_consulta_nao_oferece_exportar`: com `Responder(Falha(...))`, o markup não
    contém "/relatorios/". Depois de `Responder(Ok(...))` e "Tentar de novo", contém.
  - `ProdutorFichaInterativaTests.Troca_de_mes_leva_o_mes_novo_nos_links`: depois de `#mes-desktop` mudar para o mês
    anterior, os links trazem `mes={MesAnterior}`.
  - `RotulosDeProdutividadeTests.Endereco_de_exportacao`: o texto exato para os dois formatos.
- [ ] **Passo 2:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~Produtores|FullyQualifiedName~RotulosDeProdutividade"`.
  Esperado: os testes novos falham.
- [ ] **Passo 3:** Implementar.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~Produtores|FullyQualifiedName~RotulosDeProdutividade|FullyQualifiedName~DesignSystem"`.
  Esperado: passa.
- [ ] **Passo 5:** Commit `feat(web): o painel de produtividade oferece o relatório em PDF e em Excel`.

### Tarefa 12: suíte inteira e emendas nas specs

**Arquivos:**
- `docs/superpowers/specs/2026-10-08-complexidade-e-produtividade-design.md` (seções 5, 6 e 9);
- `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md` (seções 5 e 10);
- `docs/superpowers/specs/2026-12-14-exportacao-da-produtividade-design.md` (o campo "Estado").

- [ ] **Passo 1:** `dotnet build -m:1`, depois
  `dotnet test --no-build --logger "trx;LogFileName=suite.trx" --results-directory <scratchpad>\trx`.
  Esperado: tudo passa. Uma falha em massa por `TaskCanceledException` em menos de 2 minutos é o Testcontainers:
  espere e rode de novo.
- [ ] **Passo 2:** Escrever as emendas da spec §14, a partir do texto já emendado pelo redesenho, com remissão à spec nova. O "Estado" da spec nova passa a ser
  "implementada".
- [ ] **Passo 3:** Commit `docs: emendas da exportação da produtividade`.

### Tarefa 13: aceite em contêiner e conferência visual

Nenhum arquivo do repositório muda, salvo achado. Tudo fica no scratchpad. Nomes e portas próprios:
- rede `relatorio8-rede`;
- banco `relatorio8-banco` (postgres:17-alpine, em `127.0.0.1:5599`, a porta reservada a esta frente);
- aplicação `relatorio8-app` em `127.0.0.1:5197` (a #10 usa 5194/5596).

Não use o compose `atividades-testes` nem a porta 5133.

- [ ] **Passo 1:** `dotnet publish src/AtividadesJuridicas.Web -c Release -o <scratchpad>\relatorio8\app`.
- [ ] **Passo 2:** Escrever `<scratchpad>\relatorio8\Dockerfile`:
  `FROM mcr.microsoft.com/dotnet/aspnet:10.0`, `COPY app/ /app/`, `WORKDIR /app`,
  `ENV ASPNETCORE_URLS=http://+:8080`, `ENTRYPOINT ["dotnet","AtividadesJuridicas.Web.dll"]`. Depois
  `docker build -t relatorio8-app <scratchpad>\relatorio8`.
- [ ] **Passo 3:** Subir o banco e a aplicação na rede própria, com:
  - `ASPNETCORE_ENVIRONMENT=Development`;
  - `ConnectionStrings__Padrao=Host=relatorio8-banco;...`;
  - `Armazenamento__Pasta=/tmp/arquivos`.

  Conferir `docker exec relatorio8-app cat /etc/os-release`: Ubuntu 24.04.
- [ ] **Passo 4:** Criar dados pelo SQL do banco descartável (receita em
  `verificacao-no-navegador-ambiente-descartavel` da memória): um produtor e duas atividades concluídas no mês, uma
  com atraso.
- [ ] **Passo 5:** Entrar como o admin de `appsettings.Development.json`, com `curl` e um arquivo de cookies (os
  campos do formulário estão em `AplicacaoDeTeste.EntrarAsync`). Baixar os dois relatórios para o scratchpad.
  Esperado: 200 nos dois.
- [ ] **Passo 6:** Abrir o PDF com a ferramenta de leitura e conferir: logo, as duas fontes, os grupos, "No prazo",
  o atraso e o rodapé. O Excel: conferir que é um ZIP com `xl/worksheets/sheet1.xml` e `sheet2.xml`, e abrir pelo
  teste de leitura da Tarefa 6 apontado para o arquivo, se for preciso.
- [ ] **Passo 7:** Se a aplicação falhar ao gerar o PDF por falta de biblioteca nativa ou de pacote do sistema,
  registre o erro exato, o pacote que resolve e onde ele deve entrar (Dockerfile de produção, fora do repositório).
  Acrescente isso à spec (§13, aceite) e informe na entrega. Não esconda a falha.
- [ ] **Passo 8:** Com a aplicação do contêiner no ar, conferir o painel no Chrome nas três larguras, com molduras de
  1440, 834 e 390 px (técnica da mesma memória). O cabeçalho do painel não transborda no celular, e os links "PDF" e
  "Excel" ficam visíveis e clicáveis.
- [ ] **Passo 9:** Derrubar tudo: `docker rm -f relatorio8-app relatorio8-banco`, `docker network rm relatorio8-rede`
  e `docker rmi relatorio8-app`.
- [ ] **Passo 10:** Se houve achado, commit `docs: aceite da exportação em contêiner aspnet:10.0`.
