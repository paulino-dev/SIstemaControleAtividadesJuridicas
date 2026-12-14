# Relatório do cliente por período

Data: 2026-12-14
Estado: desenho aprovado nas respostas do dono do produto; aguardando revisão
Origem: issue #14 (épico #5, "Melhorias de dezembro"); pedido de Jonas em 17/11/2026, item 10 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`
Depende de: #8 (base comum de relatórios), #7 (situações da atividade), #9 (consultas do processo)
Emenda: `2026-10-06-modelagem-dominio-design.md` (seções 5 e 10; texto na seção 10 deste documento)

## 1. Objetivo

Na ficha do cliente, a Diretoria quer exportar o histórico do cliente num período: as atividades, os processos e,
por decisão do dono do produto, também as audiências e reuniões, as solicitações que o cliente abriu e a última
consulta de cada processo. O arquivo sai em PDF ou em Excel, em duas versões: uma para enviar ao cliente, só com o
que ele já poderia ver, e uma interna, com os dados de trabalho do escritório.

> Adicionar campo de "relatório" para conseguirmos exportar um relatório com o histórico do cliente. Basicamente um
> histórico de atividades e processos vinculados a ele durante o período.
> — Jonas, 17/11/2026

### Critérios de sucesso

- A Diretoria escolhe o período e a versão, vê uma prévia na tela e baixa o PDF ou o Excel com um clique.
- A versão para o cliente nunca traz dado interno: nada de descrição da atividade, responsáveis, revisor,
  direcionamentos, situações internas (Para correção, Feita, Suspensa…), prazos internos, participantes de evento nem
  anotações de consulta.
- O relatório conta o período como ele foi: entra a atividade que esteve aberta em algum momento do período, e a
  situação mostrada é a do fim do período, lida no histórico.
- Toda geração e toda prévia ficam registradas na auditoria, com o período, a versão e o formato.

### Fora do escopo

Enviar o relatório por e-mail; o cliente gerar o próprio relatório no portal; relatório de vários clientes de uma
vez; linha do tempo das mudanças de situação de cada atividade; situação histórica do processo (o sistema só guarda a
atual); documentos e comentários; período que termina no futuro.

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| Versões | Duas: "Para o cliente" e "Interna", escolhidas na hora de gerar | Dono do produto |
| Atividades do período | As que estiveram abertas em algum momento do período ou foram concluídas nele | Dono do produto |
| Processos | Os do cliente hoje Ativos ou Suspensos, mais os que tiveram atividade do relatório | Dono do produto |
| Formatos | PDF (QuestPDF, licença Community aceita) e Excel (ClosedXML), pela base da #8 | Dono do produto |
| Extras | Audiências e reuniões, solicitações abertas no período e última consulta de cada processo | Dono do produto |
| Quem gera | Só a Diretoria | Proposta aceita |
| Período | De e Até, datas do fuso do escritório; começa no mês corrente (dia 1 até hoje); sem máximo | Proposta aceita |
| Tela | Rota própria com prévia; botão "Relatório" na ficha, também na barra fixa do tablet e do celular | Proposta aceita |
| Atividades | Lista com as datas principais, sem linha do tempo | Proposta aceita |
| Situação mostrada | A do fim do período, calculada pelo histórico da atividade | Proposta (seção 4) |
| Suspensa o período todo | Entra no relatório (seção 4) | Proposta, a confirmar na revisão |
| Até no futuro | Não vale: o relatório é histórico | Proposta |
| Consulta do processo | Só na versão interna | Proposta (seção 5) |
| Versão padrão | "Para o cliente" | Proposta |

### Abordagens consideradas

1. **Uma consulta que devolve o relatório pronto no modelo neutro da base (escolhida).** O caso de uso lê os dados
   do cliente por uma porta de leitura, aplica as regras do período e da versão num montador puro e devolve o
   `Relatorio` da base da #8. A prévia, o PDF e o Excel saem do mesmo modelo, e o que a versão para o cliente esconde
   é decidido num lugar só, testável sem banco.
2. **Montar o relatório na camada Web, a partir das consultas que já existem** (`ListarAtividades`,
   `ListarProcessos`, `ListarEventos`, `ListarSolicitacoes`). Descartada: as listagens são paginadas, não sabem do
   período nem da situação no fim dele, e a regra do que vai para o cliente ficaria espalhada pela tela.
3. **Gerar uma versão só e esconder colunas na hora de exportar.** Descartada: o risco de vazar dado interno fica num
   filtro de apresentação; com o montador, o dado interno nem entra no modelo da versão do cliente.

## 3. A base comum (#8) e o que a #14 pede dela

A #14 é implementada depois da #8 e usa a base de relatórios que ela cria: o modelo neutro `Relatorio` na
Application, a porta `IGeradorDeRelatorio(Relatorio, Formato)`, os geradores de PDF e Excel na Infrastructure com as
fontes embutidas, o molde do endpoint de download e os rótulos de situação fora da camada Web. Esta spec não redefine
nada disso. Se, ao implementar, a base já tiver o que segue, nada muda; se não tiver, a #14 acrescenta à base, sem
duplicá-la:

1. **Várias seções no mesmo relatório**, cada uma com título, tabela própria e um texto para quando está vazia
   ("Nenhuma audiência ou reunião no período."). Seção vazia aparece com o texto, não some. No Excel, cada seção é uma
   planilha, com o nome da seção.
2. **Bloco de cabeçalho com pares rótulo e valor** (cliente, documento, período, gerado em, gerado por) e **bloco de
   totais**. No Excel, ficam numa planilha "Resumo", a primeira.
3. **Faixa de aviso no cabeçalho e no rodapé de cada página do PDF**, usada pela versão interna:
   "Uso interno — não enviar ao cliente". No Excel, a mesma frase na primeira linha de cada planilha.
4. **Células de texto longo com quebra de linha**, para o andamento da consulta (até 4.000 caracteres) e o trecho da
   solicitação.
5. **Colunas tipadas** (texto, data, data e hora, número), para que o Excel grave datas e números como tais.
6. **PDF em A4 paisagem** para este relatório: as tabelas da versão interna são largas.
7. **Componente de prévia** que desenha qualquer `Relatorio` na tela com as classes `aj-` (seções como painéis,
   tabelas como `aj-tabela` no desktop e linhas `aj-linha` no tablet e no celular). Se a #8 não tiver prévia, a #14
   cria o componente genérico na pasta da base, para a #8 poder usá-lo depois.

## 4. O período e a situação da atividade

### Período

- A tela informa **De** e **Até**, datas no fuso do escritório. O período vai do início do dia De até o fim do dia
  Até, no fuso do escritório (em UTC: `[início de De, início de Até + 1)`).
- Validação, com `TipoErro.Validacao`: "Informe o início e o fim do período." (falta um dos dois); "O início do
  período não pode ser depois do fim."; "O fim do período não pode ser depois de hoje." (hoje no fuso do
  escritório); datas anteriores a 01/01/2000: "Informe um período a partir de 2000."
- Sem limite máximo: o volume de um cliente é pequeno.

### Quais atividades entram

Entram as atividades **vivas** (não excluídas) cujo `ClienteId` é o do relatório e que **estiveram em aberto em algum
momento do período**. Para esta regra, "em aberto" é qualquer situação que não seja `Concluida` nem `Cancelada`.

Em termos do histórico (`AtividadeHistoricoStatus`, ordenado por `Ordem`), a situação num instante é o `StatusNovo` da
última transição até aquele instante. A atividade entra quando:

- foi criada até o fim do período (a primeira transição é a criação); **e**
- a situação no início do período não era `Concluida` nem `Cancelada`, **ou** houve, dentro do período, uma
  transição para uma situação que não é `Concluida` nem `Cancelada`.

Consequências, que os testes cobrem:

- Criada dentro do período: entra.
- Concluída ou cancelada dentro do período: entra, porque estava aberta até ali.
- Concluída antes do período e reaberta dentro dele: entra.
- Concluída ou cancelada antes do período e assim até o fim dele: não entra.
- Suspensa durante todo o período: **entra**. A regra "em aberto" da #7 (que deixa a suspensa de fora) serve aos
  lembretes, aos atrasos e aos quadros; para o histórico do cliente, a atividade suspensa continua sendo trabalho
  dele. É uma proposta minha, a confirmar na revisão.
- Atividade que trocou de cliente: vale o cliente de hoje (não há histórico de cliente).

A regra é uma função pura na Application (`AtividadeNoPeriodo`), testada sem banco. Ela recebe as transições e o
período e devolve se entra, a situação no fim do período e a data da conclusão que vale no fim do período.

### Situação mostrada

- É a situação no **fim do período** (ou agora, quando o período termina hoje), calculada pelo histórico. A coluna se
  chama "Situação em dd/MM/aaaa", com a data Até.
- "Concluída em" é a data da última transição para `Concluida` até o fim do período, só quando a situação no fim do
  período é `Concluida`. Uma atividade concluída depois do fim do período aparece com a situação que tinha no fim, sem
  data de conclusão.
- Na versão para o cliente, a situação passa pela regra do portal definida na #7 (`Andamento.SituacaoDe`): `Concluida`
  vira "Concluída", `Cancelada` vira "Cancelada" e todas as outras, inclusive `Suspensa`, viram "Em andamento".
- Na versão interna, a situação usa os rótulos internos que a #7 define e a #8 tira da camada Web ("Criada", "Em
  andamento", "Suspensa", "Cancelada", "Para correção" etc.).

## 5. O conteúdo de cada versão

Os textos de vazio de cada seção aparecem nas duas versões. Datas em dd/MM/aaaa, datas e horas em dd/MM/aaaa HH:mm,
no fuso do escritório. Valor ausente: "—".

### Cabeçalho e totais

| Item | Para o cliente | Interna |
|---|---|---|
| Logo e título "Relatório do cliente" | Sim | Sim |
| Faixa "Uso interno — não enviar ao cliente" (cabeçalho e rodapé de cada página) | Não | Sim |
| Cliente (nome), CPF ou CNPJ | Sim | Sim |
| Período ("01/11/2026 a 30/11/2026") | Sim | Sim |
| Gerado em (data e hora) | Sim | Sim |
| Gerado por (nome de quem gerou) | Não | Sim |
| Totais: atividades no relatório; concluídas no período; processos; audiências e reuniões; solicitações | Sim | Sim |

"Concluídas no período" conta as atividades do relatório com transição para `Concluida` dentro do período e situação
`Concluida` no fim dele.

### Seção "Atividades"

Ordem: data de criação, da mais antiga para a mais recente.

| Coluna | Para o cliente | Interna |
|---|---|---|
| Título | Sim | Sim |
| Área | Sim | Sim |
| Processo (número CNJ ou, sem número, o título) | Sim | Sim |
| Situação no fim do período | Face do portal | Situação interna |
| Concluída em | Sim | Sim |
| Criada em | Não | Sim |
| Entrega (data de entrega) | Não | Sim |
| Responsáveis (nomes, separados por vírgula) | Não | Sim |
| Revisor | Não | Sim |
| Origem ("Solicitação de dd/MM/aaaa" quando nasceu de uma solicitação) | Não | Sim |

A versão para o cliente traz exatamente o que o Andamento do portal mostra (`AtividadeDoAndamento`: título, área,
processo, situação e conclusão). Vazio: "Nenhuma atividade no período."

### Seção "Processos"

Entram os processos vivos (não excluídos) que:

- têm o cliente entre os clientes hoje (vínculo vivo) **e** estão hoje `Ativo` ou `Suspenso`; **ou**
- são o processo de alguma atividade da seção "Atividades", qualquer que seja a situação ou o vínculo de hoje.

Ordem: título. A situação é sempre a atual: o sistema não guarda a situação do processo por data. Por isso a coluna
se chama "Situação atual".

| Coluna | Para o cliente | Interna |
|---|---|---|
| Título | Sim | Sim |
| Número (ou "Sem número") | Sim | Sim |
| Área | Sim | Sim |
| Situação atual | Sim | Sim |
| Atividades no período (quantas da seção "Atividades" são do processo) | Sim | Sim |
| Polo do cliente (do vínculo vivo; "—" sem vínculo) | Não | Sim |
| Parte contrária | Não | Sim |

Vazio: "Nenhum processo."

Título, número, área e situação do processo entram na versão para o cliente porque são dados do próprio processo
dele, e o portal já mostra o processo de cada atividade. Polo e parte contrária ficam na interna, por cautela: são
dados de cadastro que o portal não mostra.

### Seção "Última consulta dos processos" (só na versão interna)

Uma linha por processo da seção "Processos", com a consulta de `ConsultadaEm` mais recente até o fim do período (pode
ser anterior ao início dele; a data mostra a idade). Usa a versão vigente da consulta (#9).

| Coluna | Interna |
|---|---|
| Processo (número ou título) | Sim |
| Consultado em | Sim |
| Última movimentação no tribunal | Sim |
| Andamento encontrado (texto inteiro, com quebras de linha) | Sim |
| Registrada por | Sim |

Processo sem consulta até o fim do período: linha com "Nenhuma consulta registrada" no andamento.

Fica fora da versão para o cliente porque o andamento é anotação livre da equipe, e a #9 decidiu que as consultas não
chegam ao cliente.

### Seção "Audiências e reuniões"

Entram os eventos vivos de tipo `Audiencia` ou `Reuniao` com início dentro do período e que:

- têm `ClienteId` igual ao do relatório; **ou**
- não têm cliente, mas têm processo do qual o cliente é parte hoje (vínculo vivo).

Evento de outro cliente, mesmo no processo do cliente, não entra. Prazos e "Outro" não entram. Ordem: início.

| Coluna | Para o cliente | Interna |
|---|---|---|
| Data e hora | Sim | Sim |
| Tipo ("Audiência" ou "Reunião") | Sim | Sim |
| Título | Sim | Sim |
| Local | Sim | Sim |
| Processo (número ou título) | Sim | Sim |
| Participantes (nomes da equipe) | Não | Sim |
| Atividade vinculada (título) | Não | Sim |

Descrição e duração ficam fora das duas versões. Vazio: "Nenhuma audiência ou reunião no período."

### Seção "Solicitações"

Entram as solicitações do cliente abertas dentro do período (`CriadoEm`). Ordem: abertura.

| Coluna | Para o cliente | Interna |
|---|---|---|
| Aberta em | Sim | Sim |
| Solicitante (usuário do cliente) | Sim | Sim |
| Pedido (o trecho de 140 caracteres que o portal já usa) | Sim | Sim |
| Urgência | Sim | Sim |
| Situação como o cliente a lê (`SituacaoParaOCliente`, com a "Cancelada" da #7) | Sim | Não |
| Situação para a Diretoria ("Aguardando", "Cancelada", "Distribuída") | Não | Sim |
| Atividade (título da atividade viva vinculada) | Não | Sim |

A situação é a de hoje, como no portal e na lista da Diretoria. Vazio: "Nenhuma solicitação no período."

## 6. Casos de uso

| Requisição | Quem | O que faz |
|---|---|---|
| `ObterRelatorioDoCliente(ClienteId, De, Ate, Versao, Formato?)` | Diretoria | Monta o `Relatorio` da base para o cliente, o período e a versão |

- `VersaoDoRelatorioDoCliente`: `ParaOCliente = 1`, `Interna = 2`. Valor fora do enum: `Validacao`, "Versão
  inválida."
- `Formato` é o da base (#8). Nulo é a prévia na tela; preenchido, o download. O caso de uso não gera o arquivo: o
  endpoint entrega o modelo ao `IGeradorDeRelatorio`. O formato está na requisição só para a auditoria.
- Sem ator ou ator que não é da Diretoria: `AcessoNegado`, "Acesso negado." Usuário de cliente não alcança (não é
  aberta ao cliente).
- Cliente inexistente ou excluído: `NaoEncontrado`, "Cliente não encontrado." Cliente inativo gera normalmente.
- O caso de uso converte De e Até em instantes UTC pelo fuso do escritório (pela porta de calendário que a
  infraestrutura já oferece; o construtor escolhe como).
- **Porta de leitura** `IDadosDoRelatorioDoCliente` (Application), implementada na Infrastructure com EF, sem
  rastreamento. Devolve os dados crus do cliente: as atividades vivas dele com as transições, os responsáveis, o
  revisor, a área, o processo e a solicitação de origem; os processos candidatos (vínculo vivo hoje ou processo de
  alguma atividade); a última consulta de cada processo até o fim do período; os eventos candidatos do período; as
  solicitações abertas no período, com a situação para o cliente e a atividade vinculada. Nomes de usuários
  inativos continuam aparecendo; autor desconhecido aparece como "Autor não identificado", como nos comentários.
- **Montador** `MontadorDoRelatorioDoCliente` (Application, puro): aplica `AtividadeNoPeriodo`, escolhe os processos,
  conta as atividades por processo, aplica a versão e monta o `Relatorio`. Os dados que a versão do cliente não mostra
  não entram no modelo dela.
- O nome do arquivo: `Relatorio - <nome do cliente> - <De aaaa-MM-dd> a <Ate aaaa-MM-dd> - cliente.pdf` (ou
  `- interno`, ou `.xlsx`), com o nome do cliente limpo dos caracteres que não valem em nome de arquivo. Se a base da
  #8 tiver regra própria de nome, vale a dela com este conteúdo.

### Download

- Endpoint `GET /clientes/{id:guid}/relatorio/baixar?de=aaaa-MM-dd&ate=aaaa-MM-dd&versao=cliente|interna&formato=pdf|xlsx`,
  no molde do endpoint de download da base: identidade da requisição definida, caso de uso executado,
  `AcessoNegado` vira 403, `NaoEncontrado` vira 404, `Validacao` vira 400; sucesso entrega o arquivo da base como
  anexo, com `no-store` e `nosniff`.
- Parâmetro ausente ou mal escrito: 400.

## 7. Tela

### Ficha do cliente

- Desktop: botão "Relatório" (`aj-botao aj-botao--fantasma`, link para `/clientes/{id}/relatorio`) antes de
  "Inativar", no espaço marcado no print.
- Tablet e celular: "Relatório" entra na barra fixa, antes de "Inativar" e "Editar", como botão secundário.
- Só para a Diretoria, como os outros dois.

### Página `/clientes/{id}/relatorio`

```
< Clientes / Ana Beatriz Moura
Relatório do cliente
Ana Beatriz Moura · Pessoa física

  De [01/12/2026]   Até [14/12/2026]   Versão (•) Para o cliente  ( ) Interna   [Ver prévia]

  [Baixar PDF]  [Baixar Excel]

  Resumo: 6 atividades · 3 concluídas no período · 2 processos · 1 audiência ou reunião · 1 solicitação

  Atividades        (tabela)
  Processos         (tabela)
  Audiências e reuniões (tabela)
  Solicitações      (tabela)
```

- Cabeçalho de detalhe com volta para a ficha do cliente. Título "Relatório do cliente", subtítulo com o nome.
- Campos De e Até (tipo data), começando no dia 1 do mês corrente e hoje. Escolha da versão, começando em "Para o
  cliente".
- "Ver prévia" consulta e desenha o relatório com o componente de prévia (seção 3, item 7). A página abre já com a
  prévia do período padrão.
- Na versão interna, a prévia mostra no topo o aviso de atenção "Versão interna: contém dados que não vão para o
  cliente."
- "Baixar PDF" e "Baixar Excel" são links para o endpoint, com os valores da **última prévia** mostrada. Mudar um
  campo sem pedir nova prévia desliga os dois botões até a prévia ser refeita, para o arquivo nunca diferir do que se
  viu.
- Erro de validação aparece em `Aviso` de erro acima da prévia; erro de consulta usa `EstadoDaLista` com "Tentar de
  novo". Acesso negado encerra o acesso, como na ficha.
- Para a Produção, a página mostra "Página não encontrada" (como Documentos comuns) e não é montada. O cliente já
  não alcança páginas internas.

## 8. Auditoria

- `ObterRelatorioDoCliente` é `IConsultaAuditavel`: recurso `RelatorioDoCliente`, `RecursoId` = cliente, ação
  `Visualizou` na prévia e `Baixou` no download; `Detalhe` com `De`, `Ate`, `Versao` e `Formato`.
- Nenhuma entidade é gravada: não há registro na trilha de alterações.

## 9. Testes

- **Regra do período (unidade, sem banco)**, em `AtividadeNoPeriodo`:
  - criada antes e aberta; criada dentro; criada depois do fim (não entra);
  - concluída antes (não entra), dentro (entra, "Concluída" com a data), depois do fim (entra com a situação do fim,
    sem data de conclusão);
  - cancelada antes (não entra) e dentro (entra);
  - concluída antes e reaberta dentro (entra);
  - suspensa o período todo (entra);
  - transição exatamente no início e exatamente no fim do período (limites fechado e aberto).
- **Montador (unidade)**:
  - a versão para o cliente não traz nenhuma coluna interna, nem a seção de consultas, nem a faixa de uso interno,
    nem "Gerado por";
  - a face do portal: suspensa vira "Em andamento", cancelada vira "Cancelada";
  - seleção dos processos (ativo e suspenso com vínculo; arquivado só com atividade; processo de atividade sem
    vínculo vivo) e a contagem de atividades por processo;
  - eventos: do cliente; sem cliente no processo dele; de outro cliente no processo dele (não entra); prazo (não
    entra);
  - totais e textos de vazio.
- **Aplicação e integração (Postgres de teste)**:
  - Diretoria gera; Produção e cliente recebem `AcessoNegado`; cliente inexistente; validações do período e da
    versão;
  - atividades e eventos excluídos não entram; limites do dia no fuso do escritório;
  - última consulta até o fim do período e versão vigente da consulta corrigida;
  - registro de acesso com `Visualizou` e `Baixou` e o detalhe.
- **Endpoint**: 400, 403 e 404; o arquivo vem como anexo, com o nome esperado e `no-store`.
- **Tela (bUnit)**:
  - botão "Relatório" na ficha só para a Diretoria, no desktop e na barra fixa;
  - a página abre com o período padrão e a prévia;
  - os botões de baixar desligam quando um campo muda e religam depois de "Ver prévia";
  - aviso da versão interna;
  - Produção vê "Página não encontrada".

## 10. Emendas à `2026-10-06-modelagem-dominio-design.md`

A aplicar junto com a implementação.

**Seção 5, matriz de acesso**: linha nova, depois de "Clientes e processos":

| Recurso | Diretoria | Produção | Cliente |
|---|---|---|---|
| Relatório do cliente | Gera as duas versões | Sem acesso | Sem acesso |

**Seção 10, consultas registradas**: item novo:

> - Relatório do cliente: a prévia registra `Visualizou` e o download registra `Baixou`, no recurso
>   `RelatorioDoCliente`, com o cliente em `RecursoId` e o período, a versão e o formato em `Detalhe`.

## 11. Para o construtor

- Ordem de implementação: depois da #8 (base de relatórios), da #7 (situações `Suspensa` e `Cancelada`, rótulos e a
  face do portal) e da #9 (`ProcessoConsulta`). Se a #9 não estiver na `main` quando a #14 começar, avisar o
  coordenador antes de seguir: a seção de consultas depende dela.
- Sem migração: só leitura.
- Seguir os moldes: `ObterProdutividadeDoProdutor` (consulta só da Diretoria, com auditoria e período),
  `DocumentosEndpoints` (download), `ClienteFicha.razor` (ações da ficha) e o endpoint e a tela de exportação da #8.
- O que a base precisa ter (seção 3) entra como acréscimo à base, no mesmo lugar dela, nunca como cópia.
- Os rótulos e as mensagens desta spec valem como estão.
