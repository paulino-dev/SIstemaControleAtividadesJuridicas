# Relatório do cliente por período

Data: 2026-12-14
Estado: em implementação (revista na liberação: diálogo no lugar da tela própria, limite de tamanho, base da #8 como entregue)
Origem: issue #14 (épico #5, "Melhorias de dezembro"); pedido de Jonas em 17/11/2026, item 10 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`
Depende de (todas na `main` antes de começar): #8 (base comum de relatórios e `ICalendarioDoEscritorio` com
`InicioDoDiaEmUtc` e `ParaLocal`), #7 (situações `Suspensa` e `Cancelada`, conjunto "não encerrada", face do portal) e
#9 (`ProcessoConsulta`)
Emenda: `2026-10-06-modelagem-dominio-design.md` (seções 5 e 10; texto na seção 11 deste documento)

## 1. Objetivo

Na ficha do cliente, a Diretoria quer exportar o histórico do cliente num período. O arquivo sai em PDF ou em Excel,
em duas versões:

- **Para o cliente:** só o que o portal já mostra a ele, ao pé da letra. São as atividades (como no Andamento, com o
  número do processo na linha) e as solicitações.
- **Interna:** tudo o que interessa ao escritório. Inclui as atividades com os dados de trabalho, os processos, as
  audiências e reuniões do período, os próximos compromissos e a última consulta de cada processo.

> Adicionar campo de "relatório" para conseguirmos exportar um relatório com o histórico do cliente. Basicamente um
> histórico de atividades e processos vinculados a ele durante o período.
> — Jonas, 17/11/2026

### Critérios de sucesso

- A Diretoria abre o relatório pela ficha do cliente, num diálogo: escolhe o período, a versão e o formato, vê o
  resumo do que vai no arquivo e baixa o PDF ou o Excel com um clique.
- A versão para o cliente nunca traz nada que o portal não mostre. Isso vale para o modelo, para o PDF, para o Excel,
  para o resumo do diálogo e para os metadados dos arquivos. Os testes conferem por uma lista positiva de colunas e por
  sentinelas (seção 10).
- O relatório conta o período como ele foi: entra a atividade que esteve não encerrada em algum momento do período.
  A situação mostrada, da atividade e da solicitação, é a do fim do período, lida no histórico.
- Todo resumo e todo download ficam registrados na auditoria, com o período, a versão e o formato.

### Fora do escopo

- Enviar o relatório por e-mail.
- O cliente gerar o próprio relatório no portal.
- Relatório de vários clientes de uma vez.
- Linha do tempo das mudanças de situação de cada atividade.
- Situação do processo por data: o sistema só guarda a atual.
- Documentos e comentários.
- Período que termina depois de hoje (os compromissos futuros têm seção própria).

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| Versões | "Para o cliente" (só o que o portal mostra) e "Interna", escolhidas na hora de gerar | Dono do produto |
| Versão para o cliente | Atividades (como o Andamento, com o número do processo na linha) e solicitações. Nada mais | Dono do produto |
| Atividades do período | As que estiveram **não encerradas** (nem Concluída nem Cancelada) em algum momento do período; a suspensa o período todo entra | Dono do produto |
| Processos (interna) | Hoje Ativos ou Suspensos, mais os que tiveram atividade do relatório; o vínculo com o cliente tem de ter sido criado antes do fim do período | Dono do produto |
| Formatos | PDF (QuestPDF, licença Community) e Excel (ClosedXML), pela base da #8 | Dono do produto |
| Extras (interna) | Audiências e reuniões do período, próximos compromissos e última consulta de cada processo | Dono do produto |
| Solicitações | Nas duas versões; situação no fim do período | Dono do produto |
| CPF/CNPJ na versão para o cliente | Mascarado | Dono do produto |
| Evento sem cliente em processo de vários clientes | Entra na versão interna de cada cliente do processo | Coordenador |
| Base de relatórios | O contrato fixado na #8; a #14 só acrescenta o que falta (seção 3) | Coordenador |
| Quem gera | Só a Diretoria | Proposta aceita |
| Período | De e Até, datas do fuso do escritório; começa no mês corrente (dia 1 até hoje); sem máximo | Proposta aceita |
| Atividades | Lista com as datas principais, sem linha do tempo | Proposta aceita |
| Acesso | No desktop, botão "Relatório" no cabeçalho da ficha; no tablet e no celular, cartão-atalho no painel "Dados" (seção 8) | Proposta revista, aprovada pelo dono do produto |
| Escolhas | Num diálogo sobre a ficha, com o resumo do que vai no arquivo, e não numa tela própria com prévia (princípio 1 de `docs/principios-da-aplicacao.md`, declarado depois da primeira versão desta spec) | Princípio da aplicação, na liberação pelo coordenador |
| Tamanho | Até 5.000 linhas somando as tabelas; acima disso, pede um período menor (seção 6) | Proposta, na implementação |
| Até no futuro | Não vale | Proposta |
| Versão padrão | "Para o cliente" | Proposta |

### Abordagens consideradas

1. **Um montador único que devolve o relatório pronto no modelo da base (escolhida).** Os casos de uso leem os dados
   do cliente por uma porta de leitura e entregam tudo a um montador puro, que aplica as regras do período e da
   versão e devolve o `Relatorio` da #8. Duas requisições usam o mesmo montador: a do resumo do diálogo e a do
   download. O resumo, o PDF e o Excel saem do mesmo modelo. O que a versão para o cliente esconde é decidido num lugar só e
   testado sem banco.
2. **Montar o relatório na camada Web, a partir das consultas que já existem** (`ListarAtividades`,
   `ListarProcessos`, `ListarEventos`, `ListarSolicitacoes`). Descartada: as listagens são paginadas e não sabem do
   período nem da situação no fim dele. Além disso, a regra do que vai para o cliente ficaria espalhada pela tela.
3. **Gerar uma versão só e esconder colunas na hora de exportar.** Descartada: o risco de vazar dado interno ficaria
   num filtro de apresentação. Com o montador, o dado interno nem entra no modelo da versão do cliente.

## 3. A base comum (#8): o que a #14 usa e o que acrescenta

A #14 é implementada depois da #8 e segue o contrato fixado na spec dela
(`2026-12-14-exportacao-da-produtividade-design.md`, seções 3 a 6):

- **O caso de uso gera o arquivo** e devolve `Resultado<ArquivoParaBaixar>`. O tipo `ArquivoParaBaixar` passa a
  morar em `Application/Comum` e leva `TipoDeConteudo`.
- **Modelo neutro** em `Application/Relatorios`. O `Relatorio` tem:
  - `Titulo`, `NomeDoArquivo` e `Orientacao`;
  - `Aviso` (até 200 caracteres) e `Cabecalho` de pares;
  - `Totais`, `Tabelas` (com grupos e `TextoDeVazio`) e `Observacao` (até 600 caracteres);
  - `EmitidoEm` e `EmitidoPor`, que é anulável: nulo omite o nome.

  O `TipoDeColuna` é `Texto` (até 500 caracteres), `TextoLongo` (até 4.000, com quebra de linha), `Data`, `DataHora`
  ou `Numero`.
- **Formatação comum de célula** `FormatacaoDeRelatorio.Texto(celula, coluna)`: "—" para vazio, datas "dd/MM/aaaa",
  datas e horas "dd/MM/aaaa HH:mm".
- **Nome de arquivo** pela função única `NomeDeArquivo.Limpo(texto)`: minúsculas, sem acentos, hífens, no máximo 80
  caracteres.
- **Porta `IGeradorDeRelatorio.Gerar(Relatorio, FormatoDeRelatorio)`.** Os geradores de PDF (QuestPDF) e Excel
  (ClosedXML) ficam na Infrastructure, com as fontes embutidas. A faixa de aviso sai em todas as páginas e em todas as
  abas. O `TextoLongo` atravessa páginas. No Excel, todo texto é gravado como texto, nunca como fórmula.
- **`RelatoriosEndpoints`** (Web):
  - respostas 200, 400, 403, 404 e 401 (sem sessão), sem corpo e sem reexecução nos erros;
  - anexo com `no-store` e `nosniff`;
  - os parâmetros lidos como texto e validados pelo caso de uso, depois do acesso.
- **Calendário:** `ICalendarioDoEscritorio.InicioDoDiaEmUtc(DateOnly)` e `ParaLocal(DateTime)`.
- **Textos:** os das situações da atividade ficam na Application (`TextosDeSituacao`).

Esta spec não redefine nada disso. A #14 acrescenta, cada item com teste:

1. **Rótulos na Application.** Seguindo a convenção da #8, saem da Web para a Application, e a Web passa a delegar:
   - situação do processo e polo (`RotulosDeProcesso.Situacao`, `Polo`, `Numero`);
   - urgência e situações da solicitação (`RotulosDeSolicitacao.Urgencia`, `ParaOCliente`, `ParaADiretoria`);
   - face do portal (`RotulosDoAndamento.Da`, já com a "Cancelada" da #7);
   - tipo de evento (`RotulosDeAgenda.Tipo`).

   As classes CSS continuam na Web. Nenhum texto muda.
2. **Metadados dos arquivos.** O autor do PDF (`Author`) e do Excel (`Author`, `LastModifiedBy`) é "Araújo
   Advocacia". O nome de quem emitiu nunca vai para os metadados, em nenhuma versão: ele só aparece no rodapé, quando
   `EmitidoPor` não é nulo. A #8 não preenche os metadados; a #14 os preenche nos dois geradores, com teste.
3. **Andamento da consulta, de até 4.000 caracteres, sem nenhuma quebra de linha.** A #8 testa o `TextoLongo` de
   4.000 caracteres atravessando a página. A #14 acrescenta o caso de uma palavra só, sem espaços nem quebras, nos
   dois formatos. Se a QuestPDF não conseguir partir essa linha, a seção "Última consulta dos processos" deixa de ser
   tabela e passa a blocos: um bloco por processo, com os campos empilhados. Nesse caso, a base ganha um tipo de seção
   em blocos, nos dois geradores.

A proteção contra fórmula no Excel e o texto longo já são da base; a #14 só os usa. Não há componente de prévia: o
diálogo mostra só os totais do modelo (seção 8).

## 4. O período e as regras de tempo

### Período

- A tela informa **De** e **Até**, datas no fuso do escritório.
- `inicio = InicioDoDiaEmUtc(De)` e `fim = InicioDoDiaEmUtc(Até + 1 dia)`. O período é `[inicio, fim)`.
- Validação, com `TipoErro.Validacao`:

  | Caso | Mensagem |
  |---|---|
  | Falta De ou Até | "Informe o início e o fim do período." |
  | De depois de Até | "O início do período não pode ser depois do fim." |
  | Até depois de hoje (fuso do escritório) | "O fim do período não pode ser depois de hoje." |
  | Data anterior a 01/01/2000 | "Informe um período a partir de 2000." |
  | Versão fora do enum | "Versão inválida." |
- Sem limite máximo.

### A situação de uma atividade num instante

As transições (`AtividadeHistoricoStatus`) são ordenadas por `DataHora` e, no empate, por `Ordem`. O empate existe:
`AvancarSeTodosConcluiram` grava Feita e Concluída no mesmo instante. Valem estas definições:

- **Situação no início** = `StatusNovo` da última transição com `DataHora < inicio`. Sem nenhuma, a atividade ainda
  não existia.
- **Situação no fim** = `StatusNovo` da última transição com `DataHora < fim`.
- **Transição dentro do período** = `inicio <= DataHora < fim`.
- **Não encerrada** = nem `Concluida` nem `Cancelada`. É o conjunto da #7: inclui `Suspensa`. Não confundir com a
  regra "em aberto" da #7, que exclui a suspensa e serve aos lembretes e atrasos.

### Quais atividades entram

Entram as atividades **vivas** (não excluídas) cujo `ClienteId` é o do relatório e que cumprem as duas condições:

- têm alguma transição com `DataHora < fim` (já existiam antes do fim);
- a situação no início existe e é não encerrada, **ou** há uma transição dentro do período para uma situação não
  encerrada.

Consequências, cobertas pelos testes:

| Caso | Entra? |
|---|---|
| Criada dentro do período | Sim (a criação é uma transição para `Criada`) |
| Concluída ou cancelada dentro do período | Sim (estava não encerrada no início ou foi criada dentro) |
| Concluída antes do período e reaberta dentro | Sim |
| Suspensa durante todo o período | Sim |
| Concluída ou cancelada antes do período e assim até o fim | Não |
| Criada no instante `fim` ou depois | Não |

Atividade sem nenhuma transição é erro de programação: o montador lança `InvalidOperationException`, sem excluí-la
em silêncio.

Esta regra fica numa função pura na Application, `AtividadeNoPeriodo`. Ela recebe as transições, `inicio` e `fim`, e
devolve:

- se a atividade entra;
- a situação no fim;
- a data da criação (a primeira transição);
- a data de conclusão que vale no fim: a da última transição para `Concluida` com `DataHora < fim`, só quando a
  situação no fim é `Concluida`;
- se foi concluída dentro do período: situação no fim `Concluida` e essa transição dentro do período.

### A situação de uma solicitação no fim do período

A solicitação nasce sem atividade. A atividade é criada já com `SolicitacaoId`, e a primeira transição dela marca o
vínculo. A situação no fim do período é calculada assim:

- **Atividade no fim:** a atividade viva ligada à solicitação (`AtividadeId`) conta se a primeira transição dela tem
  `DataHora < fim`. Nesse caso vale a situação dela no fim.
- **Cancelada pelo cliente no fim:** `CanceladaEm < fim`.
- **Para o cliente:** a precedência da #7, aplicada aos valores no fim:
  1. atividade `Concluida`: "Concluída";
  2. atividade `Cancelada`: "Cancelada";
  3. outra atividade: "Em andamento";
  4. sem atividade e cancelada pelo cliente: "Cancelada";
  5. senão: "Aguardando análise".
- **Para a Diretoria:** com atividade no fim, "Distribuída"; sem atividade e cancelada pelo cliente, "Cancelada";
  senão, "Aguardando".

A precedência do cliente vira uma função pura na Application, `SituacaoDaSolicitacaoParaOCliente.De(StatusAtividade?
statusDaAtividade, bool canceladaPeloCliente)`. Hoje ela aparece em dois lugares:

- `ObterMinhaSolicitacao` passa a chamar a função;
- a expressão de banco de `SolicitacaoRepositorio.ListarDoClienteAsync` precisa continuar em SQL, por causa do
  filtro. Ela fica, com um teste que confere as duas nos mesmos casos.

## 5. O conteúdo de cada versão

Convenções:

- O valor ausente é célula vazia no modelo; a formatação comum o escreve "—".
- Os tipos de coluna são os da base: texto, data, data e hora, número.
- O desempate final de toda ordenação é o `Id`.

### Cabeçalho, totais e rodapé

| Item | Para o cliente | Interna |
|---|---|---|
| Título | "Relatório do cliente" | "Relatório do cliente" |
| Aviso de faixa | Nenhum | "Uso interno — não enviar ao cliente" |
| Cabeçalho "Cliente" | Nome | Nome |
| Cabeçalho "CPF" ou "CNPJ" | Mascarado | Completo |
| Cabeçalho "Período" | "01/11/2026 a 30/11/2026" | O mesmo |
| Totais | Atividades; Concluídas no período; Solicitações | Atividades; Concluídas no período; Processos; Audiências e reuniões; Próximos compromissos; Solicitações |
| `EmitidoEm` | Sim | Sim |
| `EmitidoPor` | Nulo | Nome de quem emitiu |
| Observação do rodapé | Texto A | Texto B |

**Máscara.** Cliente sem documento: o cabeçalho mostra "—".

| Documento | Completo | Mascarado (vale o que está oculto) |
|---|---|---|
| CPF | `285.741.963-55` | `***.741.963-**` (os 3 primeiros e os 2 verificadores) |
| CNPJ | `12.345.678/0001-90` | `**.345.678/0001-**` (os 2 primeiros e os 2 verificadores) |

A máscara é uma função pura na Application, com teste.

**Texto A** (versão para o cliente): "Situações e datas referentes ao fim do período. Os demais dados são os do
momento da emissão."

**Texto B** (interna): "Situações no fim do período, pelo histórico. Os demais dados (títulos, responsáveis,
processos, eventos) são os do momento da emissão. Excluir uma atividade ou trocar o cliente dela muda relatórios de
períodos passados. A situação do processo é sempre a atual."

### Seção "Atividades" (as duas versões)

Ordem: data da criação (primeira transição), da mais antiga para a mais recente; depois `Id`.

| Coluna | Tipo | Para o cliente | Interna |
|---|---|---|---|
| Título | texto | Sim | Sim |
| Área | texto | Sim | Sim |
| Processo (número CNJ ou, sem número, o título) | texto | Sim | Sim |
| Situação em dd/MM/aaaa (a data Até) | texto | Face do portal | Situação interna |
| Concluída em | data | Sim | Sim |
| Criada em | data e hora | Não | Sim |
| Entrega | data | Não | Sim |
| Responsáveis (nomes por ordem alfabética, separados por vírgula) | texto | Não | Sim |
| Revisor | texto | Não | Sim |
| Origem ("Solicitação de dd/MM/aaaa") | texto | Não | Sim |

- A versão para o cliente tem exatamente as cinco colunas de `AtividadeDoAndamento`. "Concluída em" só vem com a
  situação "Concluída", como no portal.
- A face do portal é a da #7: `Concluida` vira "Concluída", `Cancelada` vira "Cancelada", e as outras (inclusive
  `Suspensa`) viram "Em andamento".
- Vazio: "Nenhuma atividade no período."

### Seção "Solicitações" (as duas versões)

Entram as solicitações do cliente com `CriadoEm` dentro do período. Ordem: `CriadoEm`, depois `Id`.

| Coluna | Tipo | Para o cliente | Interna |
|---|---|---|---|
| Aberta em | data e hora | Sim | Sim |
| Solicitante | texto | Sim | Sim |
| Pedido (o trecho de 140 caracteres do portal) | texto | Sim | Sim |
| Urgência | texto | Sim | Sim |
| Situação em dd/MM/aaaa (no fim, como o cliente a lê) | texto | Sim | Não |
| Situação em dd/MM/aaaa (no fim, como a Diretoria a lê) | texto | Não | Sim |
| Atividade (título da atividade viva ligada, se existia no fim) | texto | Não | Sim |

As colunas da versão para o cliente são as que a lista "Minhas solicitações" mostra. Vazio: "Nenhuma solicitação no
período."

### Seção "Processos" (só interna)

**Vínculo no período.** O cliente tem vínculo no período com um processo quando:

- tem um vínculo vivo hoje com o processo; **e**
- o mais antigo de todos os vínculos do par cliente–processo, vivos ou removidos, foi criado antes de `fim`.

O "mais antigo" cobre quem saiu e voltou. Entram os processos vivos que cumprem um destes dois critérios:

- vínculo no período **e** situação hoje `Ativo` ou `Suspenso`;
- são o processo de alguma atividade da seção "Atividades", e o mais antigo vínculo do par foi criado antes de `fim`.

Processo vinculado ao cliente só depois do fim do período nunca entra.

Ordem: título, depois `Id`.

| Coluna | Tipo |
|---|---|
| Título | texto |
| Número (ou "Sem número") | texto |
| Área | texto |
| Situação atual | texto |
| Polo do cliente (do vínculo vivo; vazio sem vínculo vivo) | texto |
| Parte contrária | texto |
| Atividades no período (quantas da seção "Atividades" são do processo) | número |

Vazio: "Nenhum processo."

### Seção "Última consulta dos processos" (só interna)

Uma linha por processo da seção "Processos". Vale a consulta com o maior `ConsultadaEm < fim`; no empate, o maior
`RegistradaEm`, depois `Id`. Ela pode ser anterior ao início do período: a data mostra a idade. Mostra a versão
vigente da consulta (#9), que pode ter sido corrigida depois do período. A coluna "Texto escrito por" deixa isso
visível.

| Coluna | Tipo |
|---|---|
| Processo (número ou título) | texto |
| Consultado em | data e hora |
| Última movimentação no tribunal | data |
| Andamento encontrado (texto inteiro, com quebras de linha) | texto longo |
| Texto escrito por (`VersaoEscritaPor`) | texto |
| Texto escrito em (`VersaoEscritaEm`) | data e hora |

Processo sem consulta antes do fim: a linha mostra "Nenhuma consulta registrada" no andamento e deixa as outras
colunas vazias. Se o teste de gerador do item 4 da seção 3 falhar, a seção sai em blocos.

### Seção "Audiências e reuniões" (só interna)

**Evento do cliente.** Um evento vivo de tipo `Audiencia` ou `Reuniao` é do cliente quando cumpre um destes casos:

- `ClienteId` é o do relatório;
- não tem cliente, e o processo dele é um processo com que o cliente tem vínculo no período. Num processo de vários
  clientes, o evento entra no relatório de cada um;
- não tem cliente nem processo, e a atividade ligada é uma atividade viva do cliente.

Evento com `ClienteId` de outro cliente não entra, mesmo no processo do cliente. Prazos e "Outro" não entram.

Entram os eventos do cliente com `inicio <= InicioEm < fim`, ordenados por `InicioEm`, depois `Id`.

| Coluna | Tipo |
|---|---|
| Data e hora | data e hora |
| Tipo ("Audiência" ou "Reunião") | texto |
| Título | texto |
| Local | texto |
| Processo (número ou título) | texto |
| Participantes (nomes por ordem alfabética) | texto |
| Atividade (título) | texto |

Vazio: "Nenhuma audiência ou reunião no período."

### Seção "Próximos compromissos" (só interna)

Os eventos do cliente (mesma regra acima, com o vínculo vivo hoje no lugar de "vínculo no período") com
`InicioEm > agora`, o instante da emissão. Um evento de hoje que ainda não aconteceu entra aqui. Como Até nunca passa
de hoje, um evento de hoje pode aparecer nas duas seções: na do período e nesta. Mesmas colunas e mesma ordem da
seção anterior, sem limite de data. Vazio: "Nenhum compromisso marcado."

## 6. Casos de uso

| Requisição | Quem | O que faz | Auditoria |
|---|---|---|---|
| `ObterRelatorioDoCliente(ClienteId, De, Ate, Versao)` (datas `DateOnly?` e o enum, vindos do diálogo) | Diretoria | Devolve o `Relatorio` montado; o diálogo mostra os totais dele como resumo | `Visualizou` |
| `BaixarRelatorioDoCliente(ClienteId, De, Ate, Versao, Formato)` (os quatro como texto opcional, vindos da consulta da URL) | Diretoria | Confere o acesso; depois lê os textos (`aaaa-MM-dd`, `cliente`/`interna`, `pdf`/`excel`), monta o mesmo `Relatorio`, gera o arquivo pela porta da base e devolve `ArquivoParaBaixar` | `Baixou` |

O download recebe texto para seguir o contrato da #8: quem não tem acesso recebe 403, nunca 400. Texto que não se
lê dá `Validacao`, com "Informe o início e o fim do período." (data ausente ou mal escrita), "Versão inválida." ou
"Formato inválido.".

- As duas são `IConsultaAuditavel`, com recurso `RelatorioDoCliente`, `RecursoId` igual ao cliente e `Detalhe` com
  `De`, `Ate`, `Versao` (e `Formato` no download).
- As duas passam pelo mesmo ponto: validação, acesso, leitura e montador. Assim, o resumo e o arquivo nunca respondem
  diferente ao mesmo pedido.
- **Tamanho.** A geração da base é síncrona e não tem limite de linhas. O volume de um cliente costuma ser pequeno,
  mas um período de anos de um cliente grande pode não ser. Por isso, quando as tabelas do relatório somam mais de
  5.000 linhas, o preparo responde `Validacao`: "O relatório passou de 5.000 linhas. Escolha um período menor." Isso
  vale para o resumo e para o download, então o diálogo avisa antes de alguém baixar.
- `VersaoDoRelatorioDoCliente`: `ParaOCliente = 1`, `Interna = 2`.
- Respostas:
  - sem ator, ou ator fora da Diretoria: `AcessoNegado`, "Acesso negado." Inclui o usuário de cliente: as
    requisições não são abertas ao cliente;
  - cliente inexistente ou excluído: `NaoEncontrado`, "Cliente não encontrado." Cliente inativo gera normalmente.
- **Porta de leitura `IDadosDoRelatorioDoCliente`** (Application), implementada na Infrastructure com EF, sem
  rastreamento. Faz o filtro prévio no banco (achado de desempenho):
  - **Atividades:** vivas, do cliente, com alguma transição de `DataHora < fim` e, além disso, com situação atual não
    encerrada ou alguma transição de `DataHora >= inicio`. As transições e os responsáveis dessas atividades vêm em
    consultas separadas, por lista de Ids. Também traz área, processo, revisor e solicitação de origem.
  - **Processos candidatos:** pares com vínculo vivo hoje, mais os processos das atividades lidas. Para cada par,
    traz a data do vínculo mais antigo (ignorando a exclusão lógica) e o polo do vínculo vivo.
  - **Consultas:** a última consulta de cada processo candidato antes de `fim`.
  - **Eventos:** os candidatos `Audiencia` e `Reuniao` com `InicioEm >= inicio`, com os participantes.
  - **Solicitações:** as abertas no período, com a atividade ligada (viva), as transições dela, a primeira
    transição, `CanceladaEm` e o nome do solicitante.
  - **Nomes:** usuários inativos continuam com o nome; autor desconhecido aparece como "Autor não identificado", como
    nos comentários.
- **Montador `MontadorDoRelatorioDoCliente`** (Application, puro). Recebe os dados crus, a versão, `inicio`, `fim`,
  `agora`, as datas De e Até e quem emite. Aplica as regras das seções 4 e 5 e monta o `Relatorio`. Os dados que a
  versão do cliente não mostra não entram no modelo dela. Recebe também a conversão para o fuso do escritório
  (`ParaLocal`), para entregar datas locais ao modelo.
- **Defesa sem teste obrigatório:** o montador tolera casos que o sistema hoje não produz e não lança erro neles. Por
  exemplo, processo de atividade sem vínculo nenhum com o cliente (não entra na seção "Processos") e cliente ou
  processo excluído no meio da leitura.
- **Nome do arquivo:** `NomeDeArquivo.Limpo("relatorio cliente " + De + " a " + Até + " " + versão + " " + nome)`,
  com a versão escrita "para o cliente" ou "interno" e as datas em `aaaa-MM-dd`. O nome do cliente vai por último
  porque a função corta em 80 caracteres: um nome longo perde o fim, e as datas e a versão ficam. Exemplo:
  `relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-ana-beatriz-moura.pdf`.

## 7. Download

Rota nova em `RelatoriosEndpoints`, no molde da #8:

`GET /relatorios/clientes/{id:guid}?de=aaaa-MM-dd&ate=aaaa-MM-dd&versao=cliente|interna&formato=pdf|excel`

- Executa `BaixarRelatorioDoCliente`, repassando os quatro parâmetros como texto.
- As respostas são as da base: o anexo, 400 (parâmetro ausente ou mal escrito, período inválido), 403, 404 e 401
  sem sessão, sempre sem corpo nos erros.
- O link do diálogo usa o atributo `download` e `data-enhance-nav="false"`, como na #8.

Os dados podem mudar entre o resumo e o download, porque cada um lê o banco na hora. O arquivo é sempre o retrato do
momento do download. O diálogo diz isso numa linha de ajuda (seção 8).

## 8. Tela

### Ficha do cliente

- **Desktop:** botão "Relatório" (`aj-botao aj-botao--fantasma`, id `relatorio-desktop`) antes de "Inativar", no
  espaço marcado no print. Abre o diálogo.
- **Tablet e celular:** a barra fixa continua com "Inativar" e "Editar". No celular ela é uma grade de duas colunas,
  e um terceiro botão quebraria a linha. O relatório entra como `CartaoAtalho` no topo do painel "Dados", com:
  - ícone `documento`;
  - título "Relatório do cliente";
  - descrição "Atividades e solicitações de um período, em PDF ou Excel.";
  - id `relatorio-cartao`.

  Como abre o diálogo, e não outra tela, o cartão é um `<button type="button">` com as classes do cartão-atalho:
  - `CartaoAtalho` ganha os parâmetros opcionais `AoClicar` e `Id`; sem `AoClicar`, continua sendo o link de hoje;
  - o botão precisa de uma regra nova (largura total, texto à esquerda, cursor), que entra primeiro no artefato do
    design system, numa seção própria "Cartão-atalho como botão (dez/2026)", e depois é copiada para
    `componentes.css`.
- Só para a Diretoria, como os outros botões.
- Ao fechar o diálogo, o foco volta ao botão que o abriu (o de cima ou o cartão, o que estiver à vista), como no
  "Inativar".

### Diálogo "Gerar relatório"

Princípio 1 da aplicação: a escolha do período, da versão e do formato é ação simples e abre um diálogo
(`Dialogo.razor`) sobre a ficha. Componente `Components/Clientes/RelatorioDoCliente.razor`.

```
Gerar relatório                                                   [x]
Atividades e solicitações de Ana Beatriz Moura num período.

De [01/12/2026]        Até [14/12/2026]
Versão   (•) Para o cliente   ( ) Interna
Formato  (•) PDF              ( ) Excel

[!] Versão interna: contém dados que não vão para o cliente.   (só na interna)

No arquivo: Atividades 6 · Concluídas no período 3 · Solicitações 1
O arquivo é gerado na hora do download, com os dados desse momento.
--------------------------------------------------------------------
                                              [Voltar]  [Baixar]
```

- Título "Gerar relatório". A ajuda com o nome do cliente é o `aria-describedby`.
- **Campos:**
  - De e Até (`InputDate`), começando no dia 1 do mês corrente e em hoje;
  - Versão, por dois botões de opção ("Para o cliente" e "Interna"), começando em "Para o cliente";
  - Formato, por dois botões de opção ("PDF" e "Excel"), começando em "PDF".
- **Resumo.** Ao abrir, e a cada mudança de De, Até ou Versão, o diálogo executa `ObterRelatorioDoCliente` e mostra
  os totais do modelo na linha "No arquivo: …", como "Rótulo valor", separados por " · ". O formato não muda o
  resumo e não refaz a consulta.
  - Enquanto consulta, a linha diz "Calculando…".
  - Uma resposta que chega depois de outra mais nova é descartada.
- **Baixar** é o botão primário do rodapé: um link `<a download data-enhance-nav="false">` para a rota do download,
  com os valores do último resumo mostrado e o formato escolhido.
  - Enquanto o resumo não corresponde aos campos (consultando, ou depois de erro), o link fica sem `href`, com
    `aria-disabled="true"`.
  - Baixar não fecha o diálogo: a pessoa pode baixar o outro formato em seguida.
- **Voltar** (secundário), Esc e o botão de fechar fecham o diálogo.
- **Erros:**
  - a validação do período e o limite de tamanho aparecem num `Aviso` de erro dentro do diálogo, sem apagar os
    campos;
  - uma falha de consulta mostra "Não foi possível calcular o resumo." com o botão "Tentar de novo";
  - acesso negado encerra o acesso, como na ficha.
- O diálogo só existe para a Diretoria: a Produção nem vê os botões, e as requisições a recusam (seção 6).
- O componente entra em `Migradas` de `TelasNoDesignSystemTests`.

## 9. Auditoria

- Resumo do diálogo: `Visualizou`. Download: `Baixou`. Os dois no recurso `RelatorioDoCliente`, com o cliente em `RecursoId` e
  `{ De, Ate, Versao, Formato? }` em `Detalhe`.
- Tentativa sem permissão: o executor registra o acesso negado, como em qualquer requisição.
- Nada é gravado em entidade, então não há registro na trilha de alterações.

## 10. Testes

### Unidade, sem banco

**`AtividadeNoPeriodo`:**

- Criada antes e não encerrada; criada dentro; criada exatamente em `inicio` (dentro); criada exatamente em `fim`
  (não entra).
- Concluída antes (não entra); concluída dentro (entra, "Concluída", com data); concluída depois do fim (entra com a
  situação do fim, sem data).
- Cancelada antes (não entra); cancelada dentro (entra).
- Concluída antes e reaberta dentro (entra).
- Suspensa o período todo (entra).
- Feita e Concluída no mesmo instante, desempatadas por `Ordem`, nos dois lados dos limites.
- Atividade sem transição: lança `InvalidOperationException`.

**Situação da solicitação:**

- A função pura nos cinco casos da precedência.
- No fim do período:
  - atividade criada depois do fim: "Aguardando análise", ou "Cancelada" se `CanceladaEm < fim`;
  - atividade concluída dentro;
  - atividade concluída depois do fim: "Em andamento";
  - atividade cancelada;
  - versão da Diretoria.

**Máscara:** CPF, CNPJ e documento ausente.

**Montador:**

- **Lista positiva por seção na versão para o cliente.** As seções são exatamente "Atividades" e "Solicitações". As
  colunas, na ordem, são exatamente:
  - Atividades: Título, Área, Processo, Situação em…, Concluída em;
  - Solicitações: Aberta em, Solicitante, Pedido, Urgência, Situação em….

  Também confere: sem aviso de faixa, `EmitidoPor` nulo, documento mascarado, totais só de atividades, concluídas e
  solicitações.
- **Sentinelas.** Os dados de teste levam textos marcados (por exemplo `SENTINELA-DESCRICAO`) em:
  - a descrição da atividade, o direcionamento, o motivo do histórico, os responsáveis e o revisor;
  - os participantes do evento e o andamento da consulta;
  - a parte contrária, o polo e a atividade ligada à solicitação;
  - o nome de quem emite e o CPF completo.

  Nenhum aparece em nenhuma célula, par de cabeçalho, total, observação ou aviso do modelo da versão para o cliente.
- Face do portal: suspensa vira "Em andamento"; cancelada vira "Cancelada", sem data.
- Processos:
  - ativo e suspenso com vínculo;
  - arquivado, só com atividade;
  - vínculo criado depois do fim (não entra);
  - quem saiu e voltou (vale o vínculo mais antigo);
  - contagem de atividades por processo.
- Atividade de outro cliente no mesmo processo não entra nem conta.
- Eventos:
  - do cliente;
  - sem cliente, no processo dele;
  - sem cliente, em processo de dois clientes (entra no relatório dos dois);
  - de outro cliente, no processo dele (não entra);
  - só com atividade do cliente (entra);
  - prazo (não entra);
  - evento de hoje depois de agora (entra também em "Próximos compromissos").
- Solicitações:
  - abertas exatamente em `inicio` (entra) e em `fim` (não entra);
  - de outro cliente (não entra);
  - concluída;
  - cancelada pelo cliente;
  - de atividade cancelada.
- Consultas:
  - desempate por `RegistradaEm`;
  - consulta depois do fim ignorada;
  - processo sem consulta;
  - versão vigente com quem escreveu.
- Ordenações, totais, textos de vazio e as duas observações.

### Base (acréscimos da seção 3)

- Rótulos movidos: os textos continuam os mesmos. Os testes atuais da Web passam a mirar a Application ou continuam
  valendo pela delegação.
- Metadados do PDF e do Excel sem o nome de quem emitiu.
- PDF e Excel com uma célula `TextoLongo` de 4.000 caracteres sem espaços nem quebras: o PDF abre, o texto inteiro
  está no texto extraído (PdfPig, como nos testes da #8) e o Excel guarda a célula inteira.
- Usuário de cliente que pede `ObterRelatorioDoCliente` ou o download recebe `AcessoNegado` (403 no endpoint).

### Vazamento nos arquivos e no diálogo

Com os mesmos dados sentinela, para a versão para o cliente:

- o texto extraído do PDF não contém nenhuma sentinela;
- nenhuma célula de nenhuma aba do Excel a contém;
- os metadados dos dois arquivos não a contêm;
- o resumo do diálogo só mostra totais, que vêm do modelo já conferido no montador.

Para a versão interna, as sentinelas esperadas aparecem.

### Integração (Postgres de teste)

- A Diretoria gera.
- Produção e usuário de cliente recebem `AcessoNegado`, e o endpoint responde 403 aos dois.
- Cliente inexistente.
- Validações do período e da versão.
- Limite de 5.000 linhas, com a mensagem.
- Atividades, eventos e solicitações excluídos não entram.
- Limites do dia no fuso do escritório.
- O filtro prévio no banco não perde caso nenhum da tabela da seção 4: o mesmo conjunto passado pelo banco e pela
  função pura.
- Registros de acesso com `Visualizou` e `Baixou` e o detalhe.

### Endpoint

- 400 para parâmetro ausente ou inválido, 403 e 404.
- Anexo com o nome esperado, `no-store`, e o tipo de conteúdo de cada formato.

### Tela (bUnit)

- **Ficha:** botão "Relatório" no desktop e cartão-atalho (botão) no tablet e no celular, só para a Diretoria. Os
  dois abrem o diálogo.
- **Diálogo:**
  - abre com o período padrão, "Para o cliente", "PDF" e o resumo;
  - o link "Baixar" leva o período, a versão e o formato do último resumo;
  - mudar De, Até ou Versão tira o `href` (com `aria-disabled`) até o resumo novo chegar;
  - mudar o formato troca só o `formato=` do link, sem nova consulta;
  - resposta atrasada é descartada;
  - aviso da versão interna;
  - mensagens de validação e do limite dentro do diálogo, com os campos preservados;
  - falha de consulta com "Tentar de novo".

### Conferência visual

- No navegador, em 1440, 834 e 390 de largura: o botão, o cartão, o diálogo e o download.
- O PDF e o Excel das duas versões são abertos e conferidos a olho, gerados no contêiner `aspnet:10.0`, como a #8.

## 11. Emendas à `2026-10-06-modelagem-dominio-design.md`

A aplicar junto com a implementação.

**Seção 5, matriz de acesso:** linha nova, depois de "Clientes e processos".

| Recurso | Diretoria | Produção | Cliente |
|---|---|---|---|
| Relatório do cliente | Gera as duas versões, em PDF ou Excel | Sem acesso | Sem acesso |

**Seção 10, consultas registradas:** item novo.

> - Relatório do cliente: o resumo do diálogo registra `Visualizou` e o download registra `Baixou`, no recurso
>   `RelatorioDoCliente`, com o cliente em `RecursoId` e o período e a versão em `Detalhe`; o download leva também
>   o formato.

## 12. Para o construtor

- **Ordem:** começar só com a #8, a #7 e a #9 na `main`. Ao começar, ler o código da base na `main` e ajustar os
  nomes desta spec aos que a #8 de fato usou. Esta spec segue a versão da spec da #8 do commit `983cb66`.
- **Sem migração:** só leitura.
- **Moldes a seguir:**
  - `ExportarProdutividadeDoProdutor` e `ObterProdutividadeDoProdutor` (validação comum a duas requisições);
  - `RelatoriosEndpoints` (download);
  - `ClienteFicha.razor` (ações da ficha);
  - `MudancaDeSituacao.razor` (diálogo sobre a ficha) e `PainelDeProdutividade.razor` (links de download).
- **Acréscimos à base** (seção 3) ficam no mesmo lugar dela, nunca como cópia.
- **Textos:** os rótulos e as mensagens desta spec valem como estão.
