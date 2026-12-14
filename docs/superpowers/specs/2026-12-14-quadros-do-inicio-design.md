# Tela inicial: quadros-resumo de atividades com atalhos

Data: 2026-12-14
Estado: rascunho, com as respostas do dono do produto às quatro perguntas do brainstorming; aguarda revisão
Origem: issue #12 ("Tela inicial: quadros-resumo de atividades com atalhos"), do épico #5; pedido do Jonas em 17/11/2026
(`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 8)
Depende de: issue #7 (`2026-12-14-situacoes-da-atividade-design.md`), que precisa estar na `main` antes desta

## 1. Objetivo

O pedido do Jonas:

> Adicionar a tela inicial, alguns quadros resumos com atalhos que direcionam direto para as atividades. Essa tela é só
> um exemplo, mas poderia ser:
>
> Solicitações Pendentes de Distribuição
> Atividades em Aberto
> Atividades em Aberto - Urgente
> Atividades com Prazo - Hoje
> Atividades com Prazo Vencido
> Atividades Pendentes de Conclusão

O print que veio com o pedido (`08-inicio-quadros-de-atividades.png`) é do sistema que o escritório usa hoje: uma
tabela "Tipo × Quantidade" em que cada número é um link. Ele serve só de referência.

Hoje a tela inicial da equipe tem só dois cartões-atalho, "Minhas atividades" e "Agenda da semana", e não mostra
nenhum número. A ideia é que quem entra no sistema veja logo quanto trabalho tem, por grupo, e chegue a ele com um
clique.

### Critérios de sucesso

- A Diretoria e a Produção veem, na tela inicial, a quantidade de atividades de cada grupo da seção 3. A Diretoria vê
  também as solicitações pendentes de distribuição.
- Cada quadro é um link que abre a lista já filtrada. **O total da lista aberta pelo link é igual ao número do
  quadro**, sem nenhum ajuste à mão.
- A Diretoria abre a tela com os seus números ("Minhas") e troca para o escritório inteiro ("Escritório") com um
  clique. A Produção vê só os seus números, sem a troca.
- A atividade tem a marca **Urgente**. A Diretoria a liga e a desliga, e a atividade criada de uma solicitação com
  urgência Alta já nasce com a marca.
- O cliente não vê nada disso: nem os quadros, nem a marca.

### Fora do escopo

- As notificações de prazo (#11) e o quadro de audiências e reuniões da semana (#13). As duas também ficam na tela
  inicial (seção 6).
- Níveis de urgência na atividade (Baixa, Média, Alta). A marca é só ligada ou desligada.
- Guardar a escolha "Minhas | Escritório" entre uma visita e outra.
- Mostrar a marca Urgente no calendário de atividades (#6) e no relatório do cliente (#14). Cada issue decide se a usa.
- Reescrever a URL da lista quando o usuário troca o filtro. Como na #7, o endereço é só uma porta de entrada.
- Atualizar os números sozinho enquanto a tela está aberta.

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| De quem são os números da Diretoria | Abre em **"Minhas"**, com a troca **"Minhas \| Escritório"** | Dono do produto |
| De quem são os números da Produção | Só os dela, sem troca | Dono do produto |
| "Minhas" da Diretoria | Atividades em que ela é **responsável ou revisora**. É o mesmo sentido do "Minhas" do calendário (#6) | Minha |
| Urgente | **Marca nova na atividade**, que a Diretoria liga e desliga. A criada de uma solicitação com urgência Alta já nasce urgente | Dono do produto |
| "Em aberto" | O conjunto "em aberto" da #7: Criada, Em andamento, Feita, Para correção, Corrigida, Reaberta. Atalho `?situacao=em-aberto` | Dono do produto |
| "Pendentes de conclusão" | O conjunto "não encerrada" da #7: o "em aberto" mais Suspensa (sem Concluída e sem Cancelada) | Dono do produto |
| "Prazo hoje" | Em aberto, com data de entrega igual a hoje (data do escritório) | Minha |
| "Prazo vencido" | O mesmo que "atrasada" na #7: em aberto e com data de entrega anterior a hoje | Minha |
| "Prazo" | É a data de entrega da atividade, e não os eventos do tipo Prazo da agenda | Minha |
| Solicitações pendentes de distribuição | As solicitações em "Aguardando", do escritório inteiro. Só a Diretoria vê | Minha |
| Forma | Uma grade de quadros com o nome e o número, cada quadro um link. Não copia a tabela do print | Minha |
| Layout da tela inicial | Notificações (#11) no topo, depois estes quadros, depois o quadro da semana (#13). Os dois cartões antigos saem | Coordenação do épico |

### Abordagens consideradas

1. **Só links para a lista, sem números na tela inicial.** Seria barato, mas o pedido é justamente ver as quantidades.
   Descartada.
2. **Calcular os números com várias chamadas a `ListarAtividades`**, uma por quadro, lendo o `Total` da página. Não
   exige consulta nova, mas faz seis consultas, seis registros de auditoria e seis páginas de 20 itens a cada visita
   à tela inicial. Descartada.
3. **Uma consulta nova, que conta os grupos de uma vez, e filtros novos na lista** (escolhida). Uma ida ao banco por
   grupo, sem trazer itens, e um registro de auditoria por visita. A igualdade entre o número e a lista é garantida
   por usar a mesma regra de cada grupo nos dois lugares (seção 4) e por teste (seção 10).

Sobre a urgência, o dono do produto escolheu a marca na atividade, e não deduzi-la da solicitação de origem. Deduzir
deixaria de fora todas as atividades criadas direto pela Diretoria.

## 3. Os quadros

Na ordem do pedido do Jonas:

| Quadro | Quem vê | Regra (no escopo da seção 3.1) | Link |
|---|---|---|---|
| Solicitações pendentes de distribuição | Diretoria | Solicitações em "Aguardando", do escritório inteiro, nos dois modos | `/solicitacoes` (a lista já abre em "Aguardando") |
| Atividades em aberto | Todos da equipe | Situação em aberto | `/atividades?situacao=em-aberto` |
| Atividades em aberto — urgentes | Todos da equipe | Situação em aberto **e** marca Urgente | `/atividades?situacao=em-aberto&urgentes=sim` |
| Atividades com prazo hoje | Todos da equipe | Situação em aberto **e** data de entrega = hoje | `/atividades?prazo=hoje` |
| Atividades com prazo vencido | Todos da equipe | Situação em aberto **e** data de entrega < hoje | `/atividades?prazo=vencido` |
| Atividades pendentes de conclusão | Todos da equipe | Situação não encerrada | `/atividades?situacao=pendentes-de-conclusao` |

No modo "Minhas" da Diretoria, os links das atividades levam também `&minhas=sim`. Para a Produção, os links não
levam `minhas`: o servidor já limita a lista às atividades em que ela é responsável.

"Hoje" é a data do escritório (`ICalendarioDoEscritorio.Hoje`), a mesma da lista e da regra de atrasada.

### 3.1 Escopo

| Quem | Modo | Atividades contadas |
|---|---|---|
| Diretoria | Minhas (padrão) | Aquelas em que ela é responsável **ou** revisora |
| Diretoria | Escritório | Todas |
| Produção | (sem troca) | Aquelas em que ela é responsável |

A atividade excluída logicamente nunca conta. A entrada de responsável excluída também não, como na lista.

### 3.2 Pontos a conferir com o dono do produto

- **"Pendentes de conclusão" e "Em aberto" quase coincidem.** Pela decisão, "pendentes de conclusão" é "não
  encerrada", isto é, o "em aberto" mais as suspensas. Os dois números só diferem pela quantidade de suspensas e, na
  maior parte do tempo, serão iguais. O nome também sugere outra coisa: as atividades feitas que esperam a aprovação
  do revisor. A decisão foi seguida, e fica registrado aqui para conferir com o escritório depois do uso.
- **Solicitações no modo "Minhas".** Solicitação não tem dono antes de ser distribuída, então o quadro mostra o mesmo
  número nos dois modos.

## 4. Domínio

### Marca Urgente

- `Atividade` ganha `Urgente` (`bool`), falsa por padrão.
- Ela entra pelos dados da atividade, na criação e na edição. Sugestão: `DadosDaAtividade` ganha `Urgente`. Nenhuma
  regra do fluxo depende dela: suspender, cancelar, concluir e reabrir não a mudam.
- A atividade concluída ou cancelada continua com a marca como estava. A marca só pesa nos quadros e nos filtros, que
  já olham só o que está em aberto.
- Não há regra de domínio ligando a marca à solicitação. Quem liga a marca na criação a partir da solicitação é o
  formulário (seção 7).

### Regras dos grupos

As regras "em aberto", "não encerrada" e "atrasada" são as da #7, cada uma num lugar só do domínio. Esta spec
acrescenta só "prazo hoje": em aberto e `DataEntrega == hoje`. Ela fica ao lado de "atrasada", no mesmo padrão
(método em memória e expressão traduzível pelo EF), para a #11 reaproveitar.

## 5. Aplicação e persistência

### Consulta nova: `ObterQuadrosDoInicio`

Fica em `Application/Atividades`.

| Campo | Tipo | Regra |
|---|---|---|
| `SoAsMinhas` | `bool` | Verdadeiro = "Minhas". Só vale para a Diretoria; para a Produção é ignorado |

Respostas:

| Situação | Resposta |
|---|---|
| Sem usuário, ou perfil Cliente | `AcessoNegado` ("Acesso negado."). A requisição não entra no portão do cliente, e o teste do portão, que percorre todas as requisições, a cobre |
| Sucesso | `QuadrosDoInicio` |

```
QuadrosDoInicio(
    int? SolicitacoesPendentes,   // nulo para a Produção
    int EmAberto, int EmAbertoUrgentes, int PrazoHoje, int PrazoVencido, int PendentesDeConclusao)
```

- **Auditoria.** `IConsultaAuditavel`, recurso `Atividade`, ação `Listou`, `Detalhe` com `SoAsMinhas`. Toda visita à
  tela inicial da equipe gera um registro, e a troca de modo, outro. É o mesmo que o início do cliente já faz com o
  andamento.
- **Contagem.** O repositório conta os grupos com as mesmas expressões que a lista usa para filtrar. Sugestão: um
  método `ContarQuadrosAsync` em `IAtividadeRepositorio`, que recebe o escopo e o "hoje", e um
  `ContarAguardandoAsync` em `ISolicitacaoRepositorio` (a mesma condição do filtro "Aguardando" da lista de
  solicitações). Quem implementa decide se faz uma consulta por grupo ou uma só com agregação condicional.

### Mudanças em `ListarAtividades` e `FiltroDeAtividades`

Somam-se ao que a #7 acrescenta (`SomenteEmAberto`):

| Campo novo | Sentido |
|---|---|
| `SomenteNaoEncerradas` | Só as não encerradas (o grupo "pendentes de conclusão") |
| `SomentePrazoHoje` | Só as em aberto com entrega hoje |
| `SomenteUrgentes` | Só as com a marca Urgente |
| `SomenteMinhas` | Para a Diretoria, só aquelas em que o ator é responsável ou revisor. Para a Produção é ignorado, porque o escopo dela já é esse |

- Todos combinam por E com os filtros que já existem: situação, responsável, revisor, só atrasadas, busca. A tela
  nunca manda `Status` junto com um grupo (`SomenteEmAberto` ou `SomenteNaoEncerradas`), nem `SomenteAtrasadas` junto
  com `SomentePrazoHoje`. Se vierem juntos, o resultado é a interseção, sem erro.
- O `Detalhe` da auditoria passa a incluir os quatro campos.
- Os contadores da página (`NoEscopo` e `Atrasadas`) **não mudam**: continuam contando o escopo de acesso, sem filtro.
  "Só as minhas" é filtro, não escopo.
- `AtividadeResumo` e `AtividadeDetalhe` ganham `Urgente`.

### Gravação

- `SalvarAtividade` e `CriarAtividadeDaSolicitacao` ganham `Urgente`. O campo é **obrigatório** nas duas requisições,
  sem valor padrão, para nenhuma gravação desligar a marca por omissão.
- `ObterAtividade` devolve a marca a quem vê a atividade, Produção inclusive.
- Nada muda no portal do cliente: `AtividadeDoAndamento` não leva a marca.

### Banco

- Migration nova: coluna `urgente boolean NOT NULL DEFAULT false` em `atividades`. As atividades que já existem ficam
  sem a marca.
- Sem índice novo. Os filtros por situação já usam o índice de `Status`, e a marca só restringe o que sobra.
- A troca da marca entra na auditoria de alterações da entidade sem nada a fazer, porque é uma propriedade gravada.
- Risco de merge: outras issues do épico (#9, por exemplo) também criam migrations. A desta issue é gerada sobre a
  `main` do momento, e o `AppDbContextModelSnapshot` é refeito se houver conflito.

## 6. Tela inicial

### Disposição

Para a equipe (Diretoria e Produção), de cima para baixo:

1. Cabeçalho com a saudação, como hoje.
2. Notificações (#11), quando existirem.
3. **Quadros desta issue.**
4. Quadro da semana (#13), quando existir.

Os cartões "Minhas atividades" e "Agenda da semana" saem. Esta issue tira "Minhas atividades", que os quadros
substituem. "Agenda da semana" sai com a #13, que põe o quadro da semana no lugar dele. Se a #13 entrar antes, ela já
o terá tirado.

O início do cliente não muda.

Para reduzir conflitos de merge com a #11 e a #13, os quadros ficam num componente próprio (sugestão:
`Components/Inicio/QuadrosDeAtividades.razor`). A `Home.razor` só o inclui para quem não é cliente.

### Os quadros

```
Resumo                                         [ Minhas | Escritório ]

┌───────────────────────┐ ┌───────────────────────┐ ┌───────────────────────┐
│ Solicitações pendentes│ │ Atividades em aberto  │ │ Atividades em aberto  │
│ de distribuição       │ │                       │ │ — urgentes            │
│ 3                     │ │ 12                    │ │ 2                     │
└───────────────────────┘ └───────────────────────┘ └───────────────────────┘
┌───────────────────────┐ ┌───────────────────────┐ ┌───────────────────────┐
│ Atividades com prazo  │ │ Atividades com prazo  │ │ Atividades pendentes  │
│ hoje                  │ │ vencido               │ │ de conclusão          │
│ 1                     │ │ 4  (cor de alerta)    │ │ 13                    │
└───────────────────────┘ └───────────────────────┘ └───────────────────────┘
```

- **Título da seção:** "Resumo".
- **Troca "Minhas | Escritório":** só para a Diretoria, à direita do título, com o controle segmentado do design
  system (`aj-segmentado`, botões com `aria-pressed`). Sempre abre em "Minhas". Trocar o modo consulta de novo e
  troca os números e os links. Durante a consulta, a troca não aceita outro clique.
- **Quadro:** um link (`<a>`) com o nome do grupo e o número em destaque. O nome acessível é o texto visível ("Atividades
  com prazo hoje, 1"). Um quadro com zero continua aparecendo, com o número 0.
- **Prazo vencido** com número maior que zero usa a cor de alerta da etiqueta "Atrasada".
- **Produção:** os cinco quadros de atividades, sem o de solicitações e sem a troca.
- **Visões:** três colunas no desktop, duas no tablet e duas no mobile. A grade se ajusta pela largura, sem
  JavaScript, como o resto do sistema.
- **Carregando:** "Carregando…" no lugar da grade.
- **Falha da consulta:** a mensagem do erro ocupa o lugar da grade, num `Aviso` de erro. O título e a troca continuam,
  e trocar o modo tenta de novo. Falha não é "zero", então nenhum número aparece.
- **Acesso negado:** a tela mostra "Seu acesso foi encerrado. Entre novamente.", como o início do cliente.

### Design system

As classes de hoje (`aj-totais`, `aj-total`) fazem uma grade de duas colunas de até 520px, sem estilo de link. Os
quadros pedem classes novas, por exemplo `aj-quadros` (a grade), `aj-quadro` (o link, com foco e passagem do mouse)
e `aj-quadro__numero--alerta`. A etiqueta "Urgente" (seção 7) pede `aj-etiqueta--urgente`.

`tokens.css` e `componentes.css` são cópias geradas do artifact do design system e não se editam à mão. As classes
entram primeiro no artifact e depois são copiadas, como na #7. Se o artifact não estiver acessível na implementação,
isso é pré-requisito do plano: as tarefas de tela esperam por ele. Para a etiqueta "Urgente", sugiro o dourado da
marca em tom escuro (texto `#6B5218` sobre fundo `#F3E9D2`, contraste de cerca de 6,1:1), para não se confundir com o
vermelho de "Atrasada". A cor final se confere no artifact.

## 7. Atividades

### Formulário (nova e edição)

- Entra a caixa **"Urgente"** (`aj-opcao`), depois da complexidade. Só a Diretoria abre o formulário, então só ela
  liga e desliga a marca.
- Na edição, a caixa vem com a marca que a atividade tem.
- **A partir de uma solicitação:** a caixa já vem marcada quando a urgência da solicitação é Alta. A Diretoria pode
  desmarcar antes de salvar. Se não mexer, a atividade nasce urgente.

### Ficha

- A etiqueta **"Urgente"** aparece ao lado da etiqueta de situação, para quem vê a atividade (Diretoria e Produção).

### Lista (`/atividades`)

- **Etiqueta "Urgente"** ao lado da situação: na coluna "Situação" da tabela do desktop e nas etiquetas do cartão do
  tablet e do mobile.
- **Seletor "Situação":** entra **"Pendentes de conclusão"** logo depois de "Em aberto". A ordem fica: Todas, Em
  aberto, Pendentes de conclusão, Criada, Em andamento, Suspensa, Cancelada, Reaberta, Para correção, Corrigida, Feita,
  Concluída. O valor de URL `pendentes-de-conclusao` entra no mapeamento único da #7, nos dois sentidos.
- **"Só atrasadas" vira o seletor "Prazo"**, com "Todos", "Vence hoje" e "Vencido". "Vencido" é o antigo "só
  atrasadas". Duas caixas que se excluem ("Só atrasadas" e "Vence hoje") confundiriam. O chip "Atrasadas · N"
  continua e passa a marcar "Vencido" no seletor.
- **Caixa "Só urgentes"**, para todos da equipe.
- **Caixa "Só as minhas"**, só para a Diretoria. Ela combina com os seletores de responsável e revisor (E).
- Os controles novos ficam na barra do desktop e no painel de filtros do tablet e do mobile, como os que já existem.
  No tablet, o rótulo do botão do painel da Diretoria ("Responsável, revisor") passa a "Mais filtros", porque o
  painel já não tem só pessoas.

### Parâmetros da URL da lista

| Parâmetro | Valores | Filtro |
|---|---|---|
| `situacao` | Os da #7 e `pendentes-de-conclusao` | Situação ou grupo |
| `prazo` | `hoje`, `vencido` | Seletor "Prazo" |
| `urgentes` | `sim` | "Só urgentes" |
| `minhas` | `sim` | "Só as minhas" (Diretoria). Para a Produção é ignorado, e a caixa não aparece |

- Seguem as regras de URL da #7, estendidas aos quatro parâmetros:
  - Valor desconhecido de qualquer parâmetro é tratado como ausente, sem erro.
  - A navegação que **muda** qualquer um dos quatro equivale a abrir a tela de novo: a busca e os filtros que não vêm
    na URL voltam a vazio, os da URL são aplicados, a lista volta à página 1, o painel fecha e o recado sai.
  - Navegar para o mesmo endereço não muda nada.
  - A carga na abertura é uma só.
- Os links dos quadros são montados a partir do mesmo mapeamento, sem repetir texto.

## 8. Auditoria

- `ObterQuadrosDoInicio` registra `Listou` (seção 5).
- `ListarAtividades` continua registrando `Listou`, com os campos novos no `Detalhe`.
- A marca Urgente entra na auditoria de alterações da atividade como qualquer propriedade.

## 9. Emendas às specs anteriores

- `2026-10-06-modelagem-dominio-design.md`, seção 8 (campos da atividade): acrescentar `Urgente` ("Marca da Diretoria
  para as atividades com pressa. Não muda nenhuma regra do fluxo. Vem ligada no formulário da atividade criada de uma
  solicitação com urgência Alta.").
- `2026-10-08-portal-do-cliente-design.md`, linha 227 (rota `/`): "Para os demais, os quadros-resumo de atividades da
  spec `2026-12-14-quadros-do-inicio-design.md`".
- `2026-10-10-migracao-para-o-design-system-design.md`, seção 7.1 (Início): registrar que os cartões-atalho da equipe
  deram lugar aos quadros, numa nota datada de 2026-12-14. O registro histórico não é reescrito.

## 10. Testes

### Domínio (unitários)

- A marca na criação e na edição, ligada e desligada. Suspender, cancelar, concluir e reabrir não a mudam.
- "Prazo hoje": verdadeiro só em aberto e com entrega hoje. Falso sem data, com outra data, na suspensa, na cancelada e
  na concluída.

### Aplicação (unitários)

- `ObterQuadrosDoInicio`: o cliente e o usuário sem acesso recebem `AcessoNegado`. A Produção recebe
  `SolicitacoesPendentes` nulo e `SoAsMinhas` não muda nada para ela. O `Detalhe` da auditoria.
- `ListarAtividades` repassa os quatro campos novos. `SomenteMinhas` é ignorado para a Produção, que continua presa ao
  seu escopo.
- `SalvarAtividade` e `CriarAtividadeDaSolicitacao` gravam a marca.

### Integração (PostgreSQL real)

- **Igualdade entre quadro e lista.** Para cada quadro e cada escopo (Diretoria "Minhas", Diretoria "Escritório",
  Produção), o número é igual ao `Total` de `ListarAtividades` com os filtros do link. A massa cobre as nove
  situações, com e sem marca, com entrega ontem, hoje, amanhã e sem data, e atividades em que a diretora é só
  responsável, só revisora, as duas coisas ou nenhuma.
- A atividade excluída e a entrada de responsável excluída não contam.
- Solicitações: só "Aguardando" conta, sem as canceladas e sem as distribuídas.
- Migration: a coluna existe, e as linhas antigas leem `Urgente` falso.

### Web (bUnit e testes de tela)

- Início da Diretoria: seis quadros, a troca abrindo em "Minhas", os links com `minhas=sim`. Ao trocar para
  "Escritório", números e links sem `minhas`.
- Início da Produção: cinco quadros, sem solicitações e sem troca.
- Estados: carregando, falha da consulta (sem números, com o título e a troca), acesso encerrado.
- "Prazo vencido" com a classe de alerta só quando o número é maior que zero.
- Os cartões "Minhas atividades" não aparecem mais. O início do cliente continua igual.
- Lista: cada parâmetro da URL aplica o filtro e marca o controle. A combinação `situacao=em-aberto&urgentes=sim`. A
  troca de parâmetro com a página aberta reabre a tela. Valor desconhecido é ignorado. `minhas=sim` ignorado para a
  Produção. Seletor "Prazo" com as três opções e o chip "Atrasadas" marcando "Vencido". "Pendentes de conclusão" na
  posição certa do seletor.
- Etiqueta "Urgente" na tabela, no cartão e na ficha. Caixa "Urgente" no formulário: vem marcada a partir de
  solicitação Alta e desmarcada a partir de Baixa e Média, e na edição reflete a marca.

### Testes existentes

- Os testes que usam a caixa "Só atrasadas" passam a usar o seletor "Prazo".
- Os testes do início da equipe que procuram os cartões "Minhas atividades" e "Agenda da semana" mudam. O de "Agenda
  da semana" fica até a #13.
- Construções posicionais de `DadosDaAtividade`, `SalvarAtividade`, `CriarAtividadeDaSolicitacao`, `AtividadeResumo`
  e `AtividadeDetalhe` nos testes ganham o campo novo.

## 11. Relação com outras issues do épico

- **#7 (situações).** Pré-requisito. Esta issue usa os conjuntos "em aberto" e "não encerrada", a regra de atrasada,
  o mapeamento de `?situacao=` e a carga da lista em `OnParametersSetAsync`. Acrescenta o grupo
  `pendentes-de-conclusao` ao mesmo mapeamento.
- **#11 (notificações).** Fica acima destes quadros na tela inicial. Usa as mesmas regras de prazo ("prazo hoje" e
  "atrasada"), que ficam no domínio para as duas.
- **#13 (quadro da semana).** Fica abaixo destes quadros e tira o cartão "Agenda da semana". As três issues mexem em
  `Home.razor`: cada uma põe o seu bloco num componente próprio, e a `Home` só os inclui, na ordem da seção 6.
- **#6 (calendário de atividades).** O "Minhas" daqui tem o mesmo sentido do de lá: responsável ou revisora. As duas
  mexem em `Atividades.razor`. A #6 acrescenta o controle "Lista | Calendário", e esta, os filtros novos. Convém não
  rodar as duas em paralelo.
- **#10 (responsáveis e revisor na ficha).** As duas mexem em `AtividadeFicha.razor`: a #10 na faixa de ações e no
  quadro de responsáveis, esta só na etiqueta do cabeçalho. O risco de conflito é baixo.
- **#14 (relatório do cliente).** Pode mostrar a marca Urgente, se quiser. Isso é decisão dela.
- **#8 e #9.** Sem relação, exceto o risco de conflito de migration com a #9 (seção 5).

## 12. Decisões minhas, para conferir

- **"Minhas" da Diretoria inclui as atividades em que ela é só revisora**, como no calendário da #6.
- **"Prazo hoje" e "prazo vencido" contam só as em aberto.** A feita que espera revisão conta; a suspensa, não.
- **Solicitações no modo "Minhas"** mostram o número do escritório (seção 3.2).
- **A marca Urgente vem marcada, mas pode ser desmarcada**, na criação a partir de solicitação Alta. A alternativa
  seria o servidor forçar a marca, sem dar escolha à Diretoria naquele momento.
- **A marca é ligada e desligada pelo formulário de edição**, sem um botão rápido na ficha.
- **A marca fica na atividade concluída ou cancelada.** Ela não aparece nos quadros, porque eles só contam as que
  estão em aberto.
- **"Só atrasadas" vira o seletor "Prazo"** na lista.
- **Grade de quadros**, e não a tabela do print. Título "Resumo".
- **O modo "Minhas | Escritório" não é guardado**: toda visita abre em "Minhas".
- **Cor da etiqueta "Urgente"**: o dourado escuro da marca.
