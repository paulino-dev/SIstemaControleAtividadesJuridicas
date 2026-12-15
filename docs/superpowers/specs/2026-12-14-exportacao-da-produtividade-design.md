# Exportação do relatório de produtividade e base comum de relatórios

Data: 2026-12-14
Estado: implementada no branch `issue-8-exportar-produtividade` (aprovada com ajustes na revisão de 14/12; ajustada ao
redesenho da tela Produtores, `2026-12-14-redesenho-da-tela-produtores-design.md`, seção 9, já na `main` em `4e77f93`)
Origem: issue #8 (épico #5, "Melhorias de dezembro"); pedido do Jonas em 17/11/2026, item 4 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`
Emenda (detalhe na seção 14): `2026-10-08-complexidade-e-produtividade-design.md` (seções 5, 6 e 9) e
`2026-10-06-modelagem-dominio-design.md` (seções 5 e 10)

## 1. Objetivo

A Diretoria acompanha a produtividade de cada produtor no painel "Produtividade — <produtor>": as atividades que ele
concluiu no mês, separadas por complexidade. O pedido é poder **exportar esse relatório** para um arquivo.

Decisões do dono do produto:

| Tema | Decisão |
|---|---|
| Formato | PDF e Excel, os dois oferecidos no painel |
| Quem entra | Só o produtor aberto no painel |
| Período | O mês escolhido no painel |
| Conteúdo | Título, cliente, data de conclusão, processo (número CNJ e título), área e data de entrega combinada, para ver o que foi entregue com atraso; separado por complexidade, com os totais |
| Atraso | Compara a data de entrega **vigente** com o dia em que **o produtor concluiu a parte dele** (`AtividadeResponsavel.ConcluidoEm`), não com a aprovação do revisor. O rodapé avisa que a data pode ter sido repactuada. Sem migração |
| PDF | QuestPDF, licença Community: o escritório e quem desenvolve estão abaixo de US$ 1 milhão de receita bruta anual (seção 10) |
| Excel | ClosedXML |

O uso do relatório não foi informado. Valem as recomendações da rodada de perguntas: o PDF serve para guardar e
enviar; o Excel, para fazer contas e filtrar.

Esta entrega também constrói a **base comum de relatórios**: um modelo de relatório neutro, os geradores de PDF e de
Excel, a formatação de célula, o nome de arquivo e o molde do endereço de download. A issue #14 (relatório do cliente
por período) usa a mesma base. Por isso a base já nasce com o que a #14 pediu: várias tabelas, faixa de aviso,
texto longo, colunas tipadas, paisagem e "emitido por" opcional.

### Critérios de sucesso

- Um diretor, com o painel de um produtor aberto em um mês, baixa com um clique um PDF ou um Excel com a
  produtividade daquele produtor naquele mês.
- Os números do arquivo são os mesmos do painel no mesmo instante: a mesma regra de atividade realizada e a mesma
  virada de mês no fuso do escritório.
- Cada atividade mostra a entrega combinada, o dia em que o produtor concluiu a parte dele e os dias de atraso entre
  os dois.
- Quem não é da Diretoria não baixa o arquivo, nem digitando o endereço. A tentativa fica registrada como acesso negado.
- Todo download fica registrado na auditoria.
- **PDF e Excel são gerados dentro de um contêiner `mcr.microsoft.com/dotnet/aspnet:10.0`** (Ubuntu 24.04), não só
  no Windows. A conferência usa um contêiner descartável próprio, nunca o compose compartilhado `atividades-testes`.
- A #14 gera o relatório dela sem mexer nos geradores. Basta montar o modelo de relatório e chamar a mesma porta.

### Fora do escopo

- Exportar vários produtores num arquivo só.
- Período diferente de um mês.
- Gráficos, envio por e-mail, agendamento.
- Relatório guardado no servidor: cada download é gerado na hora.
- Exportação pela Produção da própria produtividade.
- Prévia do relatório na tela: a #14 cria o componente.
- Mudança no que o painel mostra, além das ações de exportar.
- Mudança no download de documentos: ele continua como está, inclusive no comportamento com sessão expirada.

## 2. Abordagens consideradas

| Abordagem | Vantagem | Por que não (ou por que sim) |
|---|---|---|
| **Modelo neutro na Application, porta `IGeradorDeRelatorio`, geradores QuestPDF e ClosedXML na Infrastructure, endpoint de download na Web** | Um caso de uso monta o relatório uma vez e os dois formatos saem dele. A #14 reaproveita tudo. Testável sem navegador | **Escolhida** |
| Gerar o arquivo no componente Blazor e entregar por JavaScript (`DotNetStreamReference`) | Dispensa o endpoint | Põe regra de relatório na Web; seria o primeiro download por JavaScript do sistema; foge do modelo de `/documentos/{id}/baixar` |
| Página de impressão do navegador (`@media print`) | Nenhuma biblioteca nova | Não gera Excel; o PDF depende do navegador e não sai como arquivo |
| Um gerador por relatório | Desenho livre em cada relatório | Duplica cabeçalho, rodapé e montagem em cada relatório novo; a #14 começaria do zero |

## 3. Contrato fixo da base

A #14 se alinha a estes pontos. Eles não mudam sem emenda nesta spec.

1. **O caso de uso gera o arquivo.** Ele monta o `Relatorio`, chama `IGeradorDeRelatorio` e devolve
   `Resultado<ArquivoParaBaixar>`. O endpoint só entrega o que recebeu.
2. **`ArquivoParaBaixar` muda para `Application/Comum`.** O tipo ganha `TipoDeConteudo`, com o padrão
   `application/octet-stream`, e continua com nome, tamanho e fluxo. Era de `Application/Documentos`. O download de
   documentos continua mandando sempre o tipo neutro (`DocumentosOpcoes.TipoDeConteudoPadrao`) e ignora o campo; o
   relatório manda o tipo do formato.
3. **Rotas sob `/relatorios/...`**, num único `Web/Infra/RelatoriosEndpoints.cs`.
4. **`formato=pdf|excel`** na consulta. Lido como texto e validado no caso de uso (seção 6.1).
5. **Uma função única de nome de arquivo**, `NomeDeArquivo.Limpo(texto)` em `Application/Relatorios`:
   - minúsculas;
   - sem acentos;
   - qualquer sequência de caracteres fora de `a-z` e `0-9` vira um hífen;
   - sem hífens nas pontas;
   - no máximo 80 caracteres;
   - texto que fica vazio vira `relatorio`.

   A extensão vem do formato (`.pdf`, `.xlsx`).

## 4. Modelo de relatório (Application, `Application/Relatorios`)

Um relatório é um documento só de dados, já em português e já no fuso do escritório. Os geradores não sabem de
atividades, de produtores nem de clientes: só desenham o que o modelo descreve.

| Elemento | Conteúdo |
|---|---|
| `Relatorio` | `Titulo`; `NomeDoArquivo` (já limpo, sem extensão); `Orientacao` (`Retrato` ou `Paisagem`, só para o PDF); `Aviso` (texto opcional, até 200 caracteres: a faixa "Uso interno" da #14); `Cabecalho` (pares rótulo–valor); `Totais`; `Tabelas`; `Observacao` (texto opcional do rodapé, até 600 caracteres); `EmitidoEm` (data e hora no fuso do escritório); `EmitidoPor` (nome de quem baixou, **anulável**: nulo omite o nome no PDF e no Excel) |
| `TotalDoRelatorio` | `Rotulo`, `Valor` (inteiro), `Destaque` (o quadro do total geral) |
| `TabelaDoRelatorio` | `Titulo` (o nome da seção; no Excel, o nome da aba); `Colunas`; `RotuloDoGrupo` (opcional, como "Complexidade"); `Grupos`; `TextoDeVazio` (como "Nenhuma atividade.") |
| `GrupoDaTabela` | `Titulo` (como "Complexidade 2", ou nulo); `Linhas`. Tabela sem agrupamento tem um único grupo, sem título |
| `ColunaDoRelatorio` | `Titulo`; `Tipo`; `Peso` (largura relativa no PDF); `TextoQuandoZero` (opcional, só para número, só no PDF e na prévia) |
| `TipoDeColuna` | `Texto` (até 500 caracteres), `TextoLongo` (até 4.000, com quebra de linha), `Data` (`DateOnly`), `DataHora` (data e hora local), `Numero` (inteiro) |
| Linha | Uma célula por coluna, do tipo da coluna. Célula vazia é permitida em qualquer tipo |

Validação, feita na construção do modelo (erro de programação, `ArgumentException`):

- quantidade de células igual à de colunas;
- célula do tipo da coluna;
- textos dentro do limite;
- títulos de coluna únicos dentro da tabela, e diferentes do `RotuloDoGrupo`;
- tabela com pelo menos uma coluna.

**Formatação de célula** (`FormatacaoDeRelatorio.Texto(celula, coluna)`, em `Application/Relatorios`): a única regra
de texto, usada pelo gerador de PDF e por uma futura prévia na tela.

| Tipo | Texto |
|---|---|
| Vazia | "—" |
| `Texto`, `TextoLongo` | O próprio texto |
| `Data` | dd/MM/aaaa |
| `DataHora` | dd/MM/aaaa HH:mm |
| `Numero` | Algarismos sem separador. Zero com `TextoQuandoZero` mostra o texto |

As datas seguem a cultura pt-BR com calendário gregoriano fixo, como em `FusoDoEscritorio`.

O PDF acrescenta ao título de cada grupo a quantidade de linhas: "Complexidade 2 (5)". Isso é do gerador, não do
modelo.

## 5. Geradores (Infrastructure, `Infrastructure/Relatorios`)

### 5.1 Porta e registro

- **A porta.** Na Application, `IGeradorDeRelatorio.Gerar(Relatorio, FormatoDeRelatorio)` devolve
  `ArquivoParaBaixar`, com o nome `NomeDoArquivo` + extensão e o tipo de conteúdo do formato:
  - `Pdf`: `application/pdf`;
  - `Excel`: `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`.

  Extensão e tipo moram junto do enum `FormatoDeRelatorio`.
- **A implementação.** Na Infrastructure, `GeradorDeRelatorio` escolhe entre `GeradorDePdf` e `GeradorDeExcel`. Ele
  é registrado como singleton no `DependencyInjection.cs` da Infrastructure.
- **Pacotes.** Ficam fixados em `Directory.Packages.props`: **QuestPDF 2026.9.2** e **ClosedXML 0.105.1**. Os pacotes
  que vêm com eles são conferidos com `TreatWarningsAsErrors` e a pinagem transitiva central: um aviso NU1903 de
  vulnerabilidade é resolvido fixando a versão corrigida, como já se faz com `System.Security.Cryptography.Xml`.
- **Arquitetura.** A Application não referencia QuestPDF nem ClosedXML. O teste de arquitetura passa a conferir isso.

### 5.2 Inicialização

Cada gerador tem um **inicializador estático idempotente**: um `Lazy` ou construtor estático da própria classe.
Assim os testes podem usar o gerador sem `AddInfrastructure`.

No PDF, o inicializador:
- declara `QuestPDF.Settings.License = LicenseType.Community`;
- desliga a verificação de glifos: um caractere sem glifo não pode derrubar o download
  (`Settings.ThrowOnMissingTextGlyphs = false`, o nome na 2026.9.2);
- desliga a leitura das fontes do sistema (`Settings.UseSystemFonts = false`);
- registra as fontes da seção 5.3 com `FontManager.RegisterFontFromStream` e lê o nome de família de cada uma em
  `FontManager.GetRegisteredFonts()`, pelo começo do `PostScriptName` ("HankenGrotesk", "Newsreader"). A 2026.9.2 não
  tem registro com nome próprio; assim o nome de família do arquivo (a Newsreader estática traz o tamanho óptico
  nele) não precisa ser conhecido de antemão.

A pilha de fontes do texto é Hanken Grotesk e depois **Lato**, a fonte que vem embutida na QuestPDF, como reserva.

No Excel, o inicializador monta um `DefaultGraphicEngine` só com a Hanken Grotesk Regular embutida
(`DefaultGraphicEngine.CreateOnlyWithFonts`). O workbook é aberto com `LoadOptions { GraphicEngine = ... }`. A
ClosedXML mede texto com SixLabors.Fonts e falha num contêiner sem fontes. Além disso, a largura das colunas é
calculada pelo número de caracteres, sem `AdjustToContents`.

### 5.3 Fontes e logo

Arquivos TTF **estáticos**, embutidos como recurso da Infrastructure em `Relatorios/Fontes/`, com o texto da licença
SIL OFL 1.1 de cada família ao lado:

| Arquivo | Família registrada | Peso | Uso |
|---|---|---|---|
| `HankenGrotesk-Regular.ttf` | Hanken Grotesk | 400 | Texto, células |
| `HankenGrotesk-SemiBold.ttf` | Hanken Grotesk | 600 | Cabeçalho das colunas, rótulos, números dos totais |
| `HankenGrotesk-Bold.ttf` | Hanken Grotesk | 700 | Faixa de aviso |
| `Newsreader-Medium.ttf` | Newsreader | 500 | Título do relatório e das tabelas |

- **Origem das fontes.** São os arquivos estáticos do subconjunto latino (que cobre o português) das famílias do
  Google Fonts, pelo CDN do Fontsource. A Newsreader estática traz o tamanho óptico no nome interno da
  família ("Newsreader 16pt 16pt"). Por isso o nome é lido do registro, e não escrito no código.
- **O PDF embute as duas famílias.** Não depende de fonte instalada no servidor; a imagem `aspnet:10.0` não tem
  nenhuma das duas.
- **Logo.** É a `wwwroot/img/logo-horizontal-compacta-claro.svg`, a variante de tinta escura, a certa para papel
  branco. Entra como recurso embutido da Infrastructure por `Link` no `.csproj`, sem cópia do arquivo. Só tem
  caminhos (`<path>`), sem texto, e não depende de fonte.

### 5.4 Desenho do PDF

- **Página:** A4 na orientação do modelo, margens de 15 mm.
- **Faixa de aviso**, quando houver: no topo e no pé de **todas** as páginas. Faixa de largura total, fundo âmbar
  claro, texto em negrito centralizado.
- **Primeira página:**
  - a logo à esquerda (altura de 12 mm) e o título à direita, em Newsreader, verde `#233026`;
  - abaixo, os pares do cabeçalho, com o rótulo em semibold.
- **Quadros de totais:** uma fila de caixas com o rótulo pequeno e o número grande. O quadro de destaque tem fundo
  verde claro.
- **Tabelas:**
  - o título da tabela;
  - em cada grupo, um subtítulo com a quantidade e a tabela das linhas;
  - o cabeçalho das colunas se repete quando a tabela atravessa a página;
  - linhas finas em `#C9A96E` claro;
  - grupo sem linhas mostra o `TextoDeVazio`;
  - célula vazia mostra "—";
  - o texto de toda célula quebra linha;
  - uma célula de `TextoLongo` pode atravessar a página (testado com 4.000 caracteres).
- **Rodapé de todas as páginas:**
  - a observação, quando houver;
  - à esquerda, "Emitido em dd/MM/aaaa HH:mm por <nome>" ("Emitido em dd/MM/aaaa HH:mm" quando `EmitidoPor` é nulo);
  - à direita, "Página X de Y".
- **Glifo ausente** (emoji, ideograma): a reserva Lato é tentada. Se nada tiver o glifo, o caractere sai em branco e
  o download não falha.

### 5.5 Desenho do Excel

- **Aviso:** quando houver, fica na linha 1 de **cada aba**, em negrito, com fundo âmbar claro, e o conteúdo começa
  duas linhas abaixo.
- **Aba "Resumo"** (a primeira):
  - o título;
  - os pares do cabeçalho;
  - os totais (rótulo numa coluna, valor numérico na outra);
  - "Emitido em" (data e hora do Excel);
  - "Emitido por", só quando não é nulo;
  - a observação.
- **Uma aba por tabela**, com o título da tabela como nome.
  - Nome da aba: tira `[ ] : * ? / \`, apóstrofo no início e no fim, e corta em 31 caracteres. Vazio vira
    "Tabela". "Resumo" é reservado. Um nome repetido ganha " (2)", " (3)", sempre dentro dos 31 caracteres.
  - Com `RotuloDoGrupo`, a primeira coluna é o grupo, com o título do grupo em cada linha. Os grupos viram uma lista
    única, que dá para filtrar.
  - Com linhas, a aba é uma tabela do Excel (filtro no cabeçalho), com o cabeçalho congelado.
  - **Sem nenhuma linha:** a aba tem só a linha de cabeçalho e, abaixo dela, o `TextoDeVazio`, sem tabela do Excel.
    Uma tabela do Excel precisa de ao menos uma linha de dados.
- **Células:**
  - datas como datas do Excel, com formato `dd/mm/yyyy` e `dd/mm/yyyy hh:mm`;
  - números como números; `TextoQuandoZero` não vale no Excel (zero fica zero, para somar e filtrar);
  - texto sempre como valor de texto, nunca como fórmula;
  - texto que começa com `=`, `+`, `-` ou `@` também leva o prefixo de texto (`QuotePrefix`), para continuar texto se
    alguém editar a célula;
  - `TextoLongo` tem quebra de linha ligada.
- **Largura das colunas:** pelo número de caracteres do maior valor, entre 8 e 60; `TextoLongo` fica fixo em 80.
- **Validação:** o arquivo gerado passa no `OpenXmlValidator` sem erros (teste).

## 6. Endereço de download (Web, `Web/Infra/RelatoriosEndpoints.cs`)

O endpoint segue o modelo de `DocumentosEndpoints`:
- `IdentidadeHttp.Definir(contexto)`;
- execução pelo `ExecutorDeRequisicoes`, que faz o portão do cliente, a auditoria e o registro de acesso negado;
- mapeado em `Program.cs` ao lado de `MapDocumentos()`.

| Situação | Resposta |
|---|---|
| Sucesso | 200 com o arquivo, `Content-Disposition: attachment` com o nome, o tipo do formato, `X-Content-Type-Options: nosniff` e `Cache-Control: no-store` |
| `Validacao` | 400 |
| `AcessoNegado` | 403 |
| `NaoEncontrado` | 404 |
| Sem sessão (nunca entrou ou sessão expirada) | 401 |

- **Respostas de erro sem corpo e sem reexecução.** O `UseStatusCodePagesWithReExecute("/nao-encontrada")` trocaria
  um 400, 403 ou 404 sem corpo pela página "não encontrada". O endpoint desliga o recurso de páginas de status
  (`IStatusCodePagesFeature.Enabled = false`) nas respostas de erro. O link usa `download`, então o navegador mostra
  "falha no download" em vez de salvar uma página HTML como se fosse o relatório.
- **Sem sessão: 401, e não o redirecionamento ao login.** O cookie redirecionaria com 302 para `/conta/entrar`, e o
  navegador, por causa do `download`, salvaria a página de login como arquivo. O evento `OnRedirectToLogin` do cookie
  passa a responder 401 sem corpo (e sem reexecução) quando o caminho começa com `/relatorios/`. Os demais caminhos
  continuam redirecionando. O `OnRedirectToAccessDenied` recebe o mesmo tratamento por coerência, com 403 (hoje
  inalcançável: a rota só exige sessão). Um middleware logo depois das páginas de status as desliga para todo o
  prefixo, então nem uma rota que não casa (um Id que não é Guid) devolve a página "não encontrada".
- **Parâmetros.** `mes` e `formato` são lidos como texto opcional e repassados ao caso de uso, que valida. Assim um
  usuário sem acesso recebe 403, nunca 400, e a tentativa fica registrada.

## 7. O relatório de produtividade

### 7.1 Caso de uso

`ExportarProdutividadeDoProdutor(Guid ProdutorId, string? Mes, string? Formato)`, na Application, ao lado de
`ObterProdutividadeDoProdutor`. `Mes` vem no formato `aaaa-MM`, o mesmo valor do seletor do painel.

Ordem das verificações:

| # | Situação | Resposta |
|---|---|---|
| 1 | Quem baixa não é da Diretoria | `AcessoNegado`, "Acesso negado." |
| 2 | `Mes` ausente, fora do formato `aaaa-MM` (sete caracteres) ou anterior a janeiro de 2000 (o piso de `RotulosDeProdutividade.TentarLerDoEndereco`) | `Validacao`, "Mês inválido." |
| 3 | Mês posterior ao mês corrente (fuso do escritório) | `Validacao`, "O mês não pode ser posterior ao mês corrente." |
| 4 | `Formato` ausente ou diferente de `pdf` e `excel` (sem diferenciar maiúsculas) | `Validacao`, "Formato inválido. Use pdf ou excel." |
| 5 | Produtor inexistente, ou usuário que não é de perfil `Producao` | `NaoEncontrado`, "Produtor não encontrado." |
| 6 | Sucesso | `ArquivoParaBaixar` gerado pela porta |

- **Intervalo.** É o mês inteiro no fuso do escritório: de `InicioDoDiaEmUtc(primeiro dia)` até
  `InicioDoDiaEmUtc(primeiro dia do mês seguinte)`, pela porta `ICalendarioDoEscritorio` (seção 8). É o mesmo
  intervalo da tela.
- **Atividade realizada.** A regra é a da consulta atual, sem mudança: concluída, não excluída, `ConcluidaEm` no
  intervalo e produtor entre os responsáveis.
- **Mesma resposta que o painel.** A verificação de acesso e a do produtor (passos 1 e 5) são extraídas de
  `ObterProdutividadeDoProdutor` (já alterado pelo redesenho, que devolve perfil, OAB e situação do produtor) para
  um ponto único, usado pelos dois. A montagem dos grupos por complexidade também.
- **Montagem.** O `Relatorio` é montado por uma classe pura, `MontadorDoRelatorioDeProdutividade`, testável sem
  repositório. O caso de uso só busca os dados, chama o montador e chama a porta.
- **Auditoria.** A requisição é `IConsultaAuditavel`:
  - recurso `Produtividade`, ação `Baixou`;
  - o produtor em `RecursoId`;
  - em `Detalhe`, `{ "mes": "2026-11", "formato": "pdf" }`, com os textos como chegaram, cortados em 20 caracteres.

### 7.2 Dados a mais por atividade

`AtividadeRealizada` ganha cinco campos, preenchidos por `ListarRealizadasAsync` (EF) e pelo repositório falso dos
testes:

| Campo | Origem |
|---|---|
| `ProcessoNumero` | Número CNJ formatado do processo, quando tem |
| `ProcessoTitulo` | Título do processo. Processo excluído logicamente continua identificado |
| `AreaNome` | Nome da área da atividade (`AreaAtuacaoId`). Área excluída logicamente continua identificada |
| `DataEntrega` | `DataEntrega` vigente da atividade. É obrigatória a partir de "Em andamento" (antes chamada "Direcionada"), mas o tipo continua anulável |
| `ParteConcluidaEm` | `ConcluidoEm` da parte do produtor (`AtividadeResponsavel` dele) nesta atividade. Numa atividade concluída toda parte está concluída; o tipo continua anulável |

O painel na tela continua mostrando só o que mostra hoje. Os campos novos ficam à disposição de uma mudança futura da
tela.

`ProdutividadeDoProdutor` já traz, desde o redesenho, `PerfilNome`, `NumeroOab` e `Ativo`. O montador usa `Ativo`
para o " (inativo)" e não precisa de consulta nova.

### 7.3 Atraso

- **Dias de atraso** = dia de `ParteConcluidaEm` no fuso do escritório menos `DataEntrega`, em dias, quando for
  positivo; caso contrário, zero. Concluir a parte no próprio dia da entrega é no prazo.
- Sem `DataEntrega` ou sem `ParteConcluidaEm`, a célula fica vazia e a atividade não conta como atrasada.
- **Vale a data de entrega vigente.** O sistema não guarda as datas anteriores, e não haverá migração para isso. O
  rodapé avisa que a data pode ter sido repactuada.
- Uma devolução para correção que reabre a parte do produtor faz a nova conclusão valer. Isso já é o que
  `ConcluidoEm` guarda.

### 7.4 Conteúdo

- **Título:** "Relatório de produtividade".
- **Orientação:** paisagem.
- **Aviso:** nenhum.
- **Cabeçalho:** "Produtor: <nome>" (com " (inativo)" quando inativo) e "Período: novembro/2026".
- **Totais:** Complexidade 1, Complexidade 2, Complexidade 3, Total (destaque) e "Entregues com atraso".
- **Tabela "Atividades concluídas"**, com `RotuloDoGrupo` "Complexidade":
  - um grupo por complexidade, sempre os três, mesmo vazios, com "Nenhuma atividade.";
  - linhas da conclusão mais antiga para a mais recente.

| Coluna | Tipo | Conteúdo |
|---|---|---|
| Título | Texto | Peso maior |
| Cliente | Texto | Vazio quando a atividade não tem cliente |
| Processo | Texto | "<número CNJ> — <título>"; só o título quando não há número; vazio sem processo |
| Área | Texto | |
| Entrega combinada | Data | `DataEntrega` |
| Parte concluída em | Data | `ParteConcluidaEm`, só o dia |
| Concluída em | Data | `ConcluidaEm` (a aprovação), só o dia; a tela continua com dia e hora |
| Dias de atraso | Número | No PDF, zero aparece como "No prazo" |

- **Observação do rodapé:** "Números calculados na emissão: uma atividade reaberta, excluída ou com a complexidade
  alterada muda meses já passados. Dias de atraso contam do dia da entrega combinada atual até o dia em que o
  produtor concluiu a parte dele; a data de entrega pode ter sido repactuada."
- **Emitido por:** o nome do diretor que baixou.
- **Nome do arquivo:** `NomeDeArquivo.Limpo("produtividade " + nome + " " + aaaa-MM)`, por exemplo
  `produtividade-rafael-tanaka-2026-11.pdf`. O nome do produtor é cortado antes do mês: um nome muito longo não leva o
  mês embora no limite de 80 caracteres.
- **Endereço:** `/relatorios/produtividade/{produtorId}?mes=2026-11&formato=pdf` (ou `excel`).

## 8. Fuso do escritório na Application

A #9 fez esta parte, e ela já está na `main`. Esta entrega só a usa; o que segue descreve o que existe.

- **A porta.** `ICalendarioDoEscritorio` ganha `ParaLocal(DateTime utc)` e `InicioDoDiaEmUtc(DateOnly dia)`.
- **A função comum** fica na Application, em `Comum/ConversaoDeFuso`, e é usada:
  - pela `CalendarioDoEscritorio` da Infrastructure;
  - pela `FusoDoEscritorio` da Web;
  - pelo `CalendarioFixo` dos testes (`tests/.../Application/Falsos.cs`).
- **`ParaLocal`** recebe um instante UTC. Um `Kind` `Unspecified`, como os valores lidos do banco, é tratado como
  UTC, como sempre fez a `FusoDoEscritorio`. Devolve `Kind` `Unspecified`.
- **`InicioDoDiaEmUtc`:**
  - meia-noite inexistente vai para o primeiro instante válido;
  - meia-noite repetida vale a primeira ocorrência.
- **`ParaUtc`** (data e hora do escritório para UTC, `FusoDoEscritorio.cs`) continua só na Web, com a política dela:
  - recusa `Kind` diferente de `Unspecified`;
  - despreza os segundos;
  - horário inexistente vai para o primeiro minuto válido;
  - horário ambíguo vale a primeira ocorrência.

  O relatório não precisa dela.
- **Testes.** A porta tem teste próprio, sem PostgreSQL (`CalendarioDoEscritorioTests`, da #9).

## 9. Textos compartilhados e a convenção de rótulos

**Convenção (vale daqui em diante):** o texto que a tela e um relatório precisam mostrar igual mora na Application,
numa classe estática `Textos<Assunto>` dentro da pasta do módulo (`Application/<Módulo>/`). A Web continua com as
classes `Rotulos<Assunto>`, que **delegam** esses textos à Application e guardam o que é só visual (classe CSS,
ícone). Nenhum texto muda na mudança de lugar.

Nesta entrega:

- `Application/Atividades/TextosDeSituacao`: `Status(StatusAtividade)` e `StatusNoPlural(StatusAtividade)`, vindos de
  `RotulosDeAtividade.Status` e `RotulosDeAtividade.SituacaoNoPlural`. A Web mantém esses dois métodos, delegando, e
  mantém `ClasseDaEtiqueta`. O relatório de produtividade não mostra situação; a mudança é para a #14.
- `Application/Atividades/TextosDeProdutividade`: `Coluna(int)` ("Complexidade 2") e `Mes(DateOnly)`
  ("novembro/2026"), vindos de `RotulosDeProdutividade`, que passa a delegar.

A #14 move do mesmo jeito os rótulos de processo, polo, urgência, solicitação, face do portal e tipo de evento.

**A #7 já está na `main`:** os textos que mudam de lugar são os nove de hoje, inclusive "Em andamento", "Suspensa" e
"Cancelada" e os plurais deles.

## 10. Licenças

Novo arquivo `docs/licencas-de-terceiros.md`, com a lista das dependências de terceiros que têm condição de uso:

- **QuestPDF:** licença Community, com a **autodeclaração**: o escritório (Araújo Advocacia) e quem desenvolve o
  sistema têm receita bruta anual abaixo de US$ 1 milhão. Data da declaração: 14/12/2026. Fonte:
  https://www.questpdf.com/license/community.html. Se um dos dois passar do limite, a licença precisa ser revista.
- **ClosedXML:** MIT.
- **Hanken Grotesk e Newsreader:** SIL Open Font License 1.1, com o texto da licença ao lado dos arquivos.
- **PdfPig:** Apache 2.0. Só nos testes.

## 11. Na tela

- **Onde fica.**
  - A produtividade agora é a tela do produtor, `/produtores/{id}?mes=` (`ProdutorFicha.razor`), com o
    `PainelDeProdutividade`. A lista fica em `/produtores`.
  - As ações de exportar ficam no cabeçalho do painel, **dentro** do contêiner
    `aj-painel__botoes aj-painel__botoes--centralizados`, **depois do Mês**.
  - Ficam fora do `aj-desktop-tablet`, à vista nas três visões. No celular, o grupo aparece sozinho no contêiner,
    porque lá o Mês fica acima do painel.
- **Como são.** Um grupo `aj-painel__botoes` com `role="group"` e `aria-label="Exportar relatório"`, com dois links:

| Texto visível | `aria-label` | Classes |
|---|---|---|
| "PDF" | "Exportar em PDF" | `aj-botao aj-botao--secundario aj-botao--compacto aj-botao--com-icone`, com o ícone `baixar` |
| "Excel" | "Exportar em Excel" | as mesmas |

  - **Só classes que já existem**, sem mudança no design system. Um botão único "Exportar" que abrisse um menu
    precisaria de uma classe nova para o gatilho com texto, feita antes no artifact do design system. Fica
    registrada como alternativa, não como pré-requisito. Esta entrega não mexe em `componentes.css`.
  - Cada link leva `download` e `data-enhance-nav="false"`, como os downloads de documentos
    (`DocumentosParaBaixar.razor`, `DocumentosDaFicha.razor`). O `download` impede que o roteador do Blazor
    intercepte o clique.
  - O endereço leva o produtor e o `Mes` em exibição.
    - O mês vem do endereço da página (`?mes=`), já validado pela tela (`RotulosDeProdutividade.MesDoEndereco`: piso
      em janeiro de 2000 e teto no mês corrente).
    - É escrito pelo mesmo `RotulosDeProdutividade.Chave`.
    - O endereço é montado por `RotulosDeProdutividade.EnderecoDeExportacao(produtorId, mes, formato)`.
- **Quando aparece.** Só quando o painel recebe `Produtividade` não nula e `Carregando` falso.
  - Enquanto carrega, depois de uma falha, ou depois de trocar o mês e antes da resposta, os links não aparecem.
    Assim o arquivo nunca é de um mês diferente do que está na tela.
  - O painel não consulta: recebe `Produtividade`, `Mes` e `Carregando` da página.
- **Seletor de Mês.** No desktop e no tablet, fica no cabeçalho do painel. No celular, fica num campo próprio acima do
  painel, emitido pelo painel. Não há mais linha de filtros com o produtor.
- **Sem modal.** Pelo princípio da aplicação (`docs/principios-da-aplicacao.md`), uma escolha simples vai num modal.
  Aqui não há escolha a fazer: o formato é o próprio link e o período é o mês da tela. Por isso o download sai
  direto do clique, sem modal.
- **Erro no download.** O navegador mostra a falha. Os casos são raros: sessão expirada, acesso retirado no meio,
  produtor que deixou de ser de Produção. Não há aviso próprio na tela.
- **Conferência visual.** Nas três larguras, no ambiente descartável: o cabeçalho não pode transbordar no celular.

## 12. Auditoria

- **Download:** grava `RegistroAcesso` com recurso `Produtividade`, ação `Baixou`, o produtor em `RecursoId` e
  `Detalhe` com `mes` e `formato`.
- **Acesso negado:** registrado pelo executor, como em qualquer requisição.
- **Consulta do painel:** continua registrada como hoje (`Visualizou`).

## 13. Testes

**Unitários, Application:**
- `ExportarProdutividadeDoProdutor`:
  - acesso negado para a Produção, inclusive com mês e formato inválidos;
  - cada validação da seção 7.1;
  - não encontrado para usuário de Diretoria e para usuário inexistente;
  - sucesso chama a porta com o formato pedido.
- Montador:
  - três grupos sempre presentes;
  - totais e total com atraso;
  - dias de atraso antes da entrega, no dia, depois, sem data de entrega e sem parte concluída;
  - virada do dia no fuso (parte concluída às 23:30 do dia da entrega é no prazo);
  - a coluna Processo com e sem número;
  - "(inativo)";
  - observação e nome do arquivo.
- Modelo: cada regra de validação da seção 4.
- `FormatacaoDeRelatorio`: cada tipo, a célula vazia e `TextoQuandoZero`.
- `NomeDeArquivo.Limpo`: acentos, símbolos, hífens repetidos, limite de 80 e vazio.
- Textos que mudaram de lugar continuam iguais.
- Arquitetura: a Application não referencia QuestPDF nem ClosedXML.

**Integração, geradores, sem banco** (no projeto de integração, que enxerga a Infrastructure). O PDF é lido com
PdfPig, versão fixada em `Directory.Packages.props`. A comparação é sempre pelo texto extraído e normalizado (espaços
colapsados) e pelo número de páginas, **nunca pelos bytes**.
- PDF:
  - título, cabeçalhos das colunas, subtítulos com quantidade, "No prazo", rodapé com "Emitido em … por …" e
    "Página 1 de N";
  - `EmitidoPor` nulo omite o "por";
  - faixa de aviso em todas as páginas;
  - as duas famílias embutidas (nome das fontes das letras contém "Hanken" e "Newsreader");
  - título com emoji e ideograma gera o arquivo sem exceção;
  - célula `TextoLongo` de 4.000 caracteres atravessa a página e sai inteira no texto extraído;
  - muitas linhas geram várias páginas.
- Excel:
  - abre com ClosedXML;
  - aba "Resumo" primeiro;
  - aba da tabela com a coluna do grupo;
  - datas gravadas como data com o formato pedido e números como número;
  - texto com `=` gravado como texto, sem fórmula e com prefixo;
  - nomes de aba saneados, sem repetição e com "Resumo" reservado;
  - tabela vazia com cabeçalho e `TextoDeVazio`;
  - aviso na linha 1 de cada aba;
  - `EmitidoPor` nulo omitido;
  - `OpenXmlValidator` sem erros.

**Integração, PostgreSQL real:**
- `ListarRealizadasAsync` devolve número e título do processo, área, data de entrega e a conclusão da parte do
  produtor (não a de outro responsável), inclusive com processo e área excluídos logicamente;
- o download grava o `RegistroAcesso` com `Baixou` e o `Detalhe`.

**Integração, endpoint:**
- 200 com o tipo certo, anexo e nome para a Diretoria, nos dois formatos;
- 403 para a Produção;
- 404 para produtor inexistente;
- 400 para formato ou mês inválidos;
- erros sem corpo e sem a página "não encontrada";
- sem cookie, 401 sem `Location`;
- `/documentos/...` sem cookie continua redirecionando.

**De tela (bUnit ou renderização do servidor, como os testes atuais do painel):**
- os links aparecem com números na tela e somem durante a carga e depois de falha;
- os dois links levam o produtor e o mês exibido, `download` e `data-enhance-nav="false"`;
- o grupo tem o `aria-label`.

**Aceite em contêiner:**
- publicar a aplicação;
- montar uma imagem descartável sobre `mcr.microsoft.com/dotnet/aspnet:10.0`, com banco descartável próprio, nomes
  e portas que não colidem com o compose `atividades-testes` (porta 5133) nem com o banco de desenvolvimento (5544);
- entrar como diretor, baixar o PDF e o Excel de um mês com atividades e abrir os dois;
- se a biblioteca nativa da QuestPDF pedir pacote de sistema que a imagem não tem, isso é um achado: vai para a
  spec e para o relatório de entrega, com o pacote exato.
- **Resultado (14/12/2026):** feito com `relatorio8-app` sobre `aspnet:10.0` (Ubuntu 24.04.5) e `relatorio8-banco`
  (postgres:17-alpine), nas portas 5197 e 5599. PDF e Excel responderam 200, com nome, tipo, `nosniff` e `no-store`;
  nenhum pacote de sistema foi preciso. O PDF saiu com a logo, as duas famílias, o atraso pelo dia local da parte
  (23:30 no dia 5 contou como dia 5) e "No prazo"; o Excel, com as duas abas, a tabela com filtro, o cabeçalho
  congelado e nenhuma fórmula. O painel foi conferido em 1440, 834 e 390 px, sem transbordo, com os links à vista.

## 14. Emendas em outras specs

Ao fim da implementação. As emendas partem do texto já emendado pelo redesenho (seção 10 da spec dele):

- **`2026-10-08-complexidade-e-produtividade-design.md`:**
  - seção 9 (fora do escopo): "exportação" sai, com remissão a esta spec;
  - seção 6 (auditoria): o registro `Baixou` do download;
  - seção 5 (telas): as ações de exportar no cabeçalho do painel.
- **`2026-10-06-modelagem-dominio-design.md`:**
  - seção 5 (matriz de acesso): "Relatório de produtividade — Diretoria: baixa; Produção: sem acesso";
  - seção 10 (`RegistroAcesso`): recurso `Produtividade` com ação `Baixou`.

## 15. Relação com outras frentes

- **#14, relatório do cliente.** Usa a base sem mudar os geradores e se alinha ao contrato da seção 3:
  - monta um `Relatorio` com o cabeçalho do cliente e do período, os totais e as tabelas de atividades e processos,
    com `Aviso` na versão interna e `TextoLongo` no andamento;
  - acrescenta a rota em `RelatoriosEndpoints` e o botão na ficha do cliente;
  - cria o componente de prévia, que usa `FormatacaoDeRelatorio`.

  Vem **depois** desta, porque as duas tocam `Directory.Packages.props`, `Program.cs` e o `DependencyInjection.cs`
  da Infrastructure. Se a #14 precisar de algo que o modelo não tem, acrescenta ao modelo e aos dois geradores, com
  teste.
- **#9, consultas do processo.** Fez a porta de fuso. Esta entrega reaproveita o mesmo commit (seção 8).
- **#7, situações da atividade.** Não muda a produtividade, que só conta Concluída. A coordenação dos textos está na
  seção 9.
- **Redesenho da tela Produtores** (`2026-12-14-redesenho-da-tela-produtores-design.md`, já na `main`).
  - A lista ocupa a largura toda em `/produtores`, e a produtividade tem rota própria, `/produtores/{id}?mes=`.
  - A seção 9 daquela spec lista os seis ajustes que esta incorporou (seções 7.1, 7.2, 9, 11 e 14).
  - O endereço `/relatorios/...` não depende da rota da tela.

## 16. Decisões que ficam com quem implementa

- Os nomes finais dos tipos internos dos geradores.
- Tamanhos de fonte e espaçamentos do PDF, dentro da linguagem visual do design system.
- A origem exata dos TTF estáticos, desde que sejam os oficiais das duas famílias, sob OFL, com o português coberto.
