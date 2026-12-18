# Tela inicial: quadros-resumo de atividades com atalhos

Data: 2026-12-14
Estado: implementada em 2026-12-15 (branch `issue-12-quadros-do-inicio`); revisada ("aprovada com ajustes"); ajustes,
decisões do dono do produto e da coordenação do épico aplicados em 2026-12-14; conferida contra a `main` de 2026-12-15
(`4bb0099`, com a #6, a #7, a #8, a #9, a #10 e a #13) na seção 14; o que mudou na implementação está na seção 15
Origem: issue #12 ("Tela inicial: quadros-resumo de atividades com atalhos"), do épico #5; pedido do Jonas em 17/11/2026
(`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 8)
Depende de: #7 (`2026-12-14-situacoes-da-atividade-design.md`) e #6 (`2026-12-14-calendario-de-atividades-design.md`),
que entram na `main` antes desta
Emenda: `2026-10-06-modelagem-dominio-design.md`, `2026-10-08-portal-do-cliente-design.md`,
`2026-10-10-migracao-para-o-design-system-design.md`, `2026-11-13-solicitacoes-do-cliente-design.md`; pede ajustes à
spec da #7 (seção 12)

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
- Cada quadro é um link que abre a lista já filtrada. **Na mesma data do escritório e sem mudança de dados entre as
  duas consultas, o total da lista aberta pelo link é igual ao número do quadro.** Os dois saem da mesma regra de
  filtro (seção 5).
- A Diretoria abre a tela com os seus números ("Minhas") e troca para o escritório inteiro ("Escritório") com um
  clique. A Produção vê só os seus números, sem a troca.
- A atividade tem a marca **Urgente**. A Diretoria a liga e a desliga, e a atividade criada de uma solicitação com
  urgência Alta já nasce com a marca.
- O "← Atividades" da ficha volta à lista com o filtro de onde se veio.
- O cliente não vê nada disso: nem os quadros, nem a marca, nem no relatório que recebe (#14).

### Fora do escopo

- As notificações de prazo (#11) e o quadro de audiências e reuniões da semana (#13). As duas também ficam na tela
  inicial (seção 6).
- Níveis de urgência na atividade (Baixa, Média, Alta). A marca é só ligada ou desligada.
- Guardar a escolha "Minhas | Escritório" entre uma visita e outra.
- Mostrar a marca Urgente no calendário de atividades (#6). O relatório do cliente (#14) nunca a mostra.
- Reescrever a URL da lista quando o usuário troca o filtro. Como na #7, o endereço é só uma porta de entrada.
- Atualizar os números sozinho enquanto a tela está aberta.

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| De quem são os números da Diretoria | Abre em **"Minhas"**, com a troca **"Minhas \| Escritório"** | Dono do produto |
| De quem são os números da Produção | Só os dela, sem troca | Dono do produto |
| "Minhas" da Diretoria | Atividades em que ela é **responsável ou revisora**, como no calendário da #6, **mais as atividades sem nenhum responsável**, que contam no "Minhas" de todos os diretores, como nos lembretes da #11 | Minha e dono do produto (sem responsável) |
| Urgente | **Marca nova na atividade**, que a Diretoria liga e desliga. A criada de uma solicitação com urgência Alta já nasce urgente | Dono do produto |
| Urgente, na criação a partir da solicitação | A caixa vem marcada com a urgência Alta, e a Diretoria pode desmarcar. Se a solicitação for relida durante a criação, a caixa acompanha a urgência relida enquanto o diretor não mexeu nela | Dono do produto |
| Urgente, nas atividades que já existem | A migration marca as não encerradas nascidas de solicitação Alta | Dono do produto |
| Urgente na encerrada | A marca fica guardada ao concluir ou cancelar, mas a etiqueta só aparece em atividade não encerrada, como "Atrasada". Reaberta, retomada ou reativada, volta a aparecer | Dono do produto |
| "Em aberto" | O conjunto "em aberto" da #7: Criada, Em andamento, Feita, Para correção, Corrigida, Reaberta. Atalho `?situacao=em-aberto` | Dono do produto |
| "Pendentes de conclusão" | O conjunto "não encerrada" da #7: o "em aberto" mais Suspensa (sem Concluída e sem Cancelada), com a ajuda "Inclui as suspensas." | Dono do produto e coordenação |
| "Prazo hoje" | Em aberto, com data de entrega igual a hoje (data do escritório) | Minha |
| "Atrasadas" | O "prazo vencido" do pedido, com o nome que o sistema já usa: em aberto e com data de entrega anterior a hoje (a "atrasada" da #7). O mesmo nome no quadro, no chip, na etiqueta e no seletor | Coordenação |
| "Prazo" | É a data de entrega da atividade, e não os eventos do tipo Prazo da agenda | Minha |
| Solicitações pendentes de distribuição | As solicitações em "Aguardando", do escritório inteiro. Só a Diretoria vê | Minha |
| Auditoria dos quadros | **Não** registra acesso, como os contadores da #11 e o quadro da #13 (seção 8) | Dono do produto |
| Volta da ficha | O "← Atividades" volta à lista filtrada de onde se veio, pelo serviço guardado na conexão da #6 (seção 7.5) | Dono do produto (o quê) e minha (como) |
| Forma | Uma grade de quadros com o nome e o número, cada quadro um link. Não copia a tabela do print | Minha |
| Layout da tela inicial | Notificações (#11) no topo, depois estes quadros, depois o quadro da semana (#13). A #12 tira "Minhas atividades", a #13 tira "Agenda da semana", a #11 não tira nenhum | Coordenação do épico |

### Abordagens consideradas

1. **Só links para a lista, sem números na tela inicial.** Seria barato, mas o pedido é justamente ver as quantidades.
   Descartada.
2. **Calcular os números com várias chamadas a `ListarAtividades`**, uma por quadro, lendo o `Total` da página. Não
   exige consulta nova, mas faz seis consultas, seis registros de acesso e seis páginas de 20 itens a cada visita
   à tela inicial, e cada chamada pega o seu próprio "hoje". Descartada.
3. **Uma consulta nova, que conta os grupos sobre o mesmo escopo e com a mesma função de filtro da lista** (escolhida).
   Um "hoje" só, nenhum item trazido, e a igualdade entre o número e a lista garantida pela construção (seção 5) e por
   teste (seção 11).

Sobre a urgência, o dono do produto escolheu a marca na atividade, e não deduzi-la da solicitação de origem. Deduzir
deixaria de fora todas as atividades criadas direto pela Diretoria.

Sobre a volta da ficha, foram consideradas duas formas:

- **Filtro no endereço da ficha** (`/atividades/{id}?de=lista&situacao=…&prazo=…`). Todas as telas de ação teriam de
  repassar o filtro, e o filtro aplicado inclui a busca, o responsável, o revisor e a página, que não estão na URL.
  É o mesmo motivo por que a #6 a descartou. Descartada.
- **Serviço guardado na conexão** (escolhida). É o mecanismo que a #6 cria para o calendário, com as mesmas regras de
  quando guarda e quando apaga. A lista ganha um espaço nesse serviço.

## 3. Os quadros

Na ordem do pedido do Jonas:

| Quadro | Nome curto (mobile) | Quem vê | Regra (no escopo da seção 3.1) | Link |
|---|---|---|---|---|
| Solicitações pendentes de distribuição | Solicitações a distribuir | Diretoria | Solicitações em "Aguardando", do escritório inteiro, nos dois modos | `/solicitacoes` (a lista já abre em "Aguardando") |
| Atividades em aberto | Em aberto | Todos da equipe | Situação em aberto | `/atividades?situacao=em-aberto` |
| Atividades em aberto — urgentes | Urgentes | Todos da equipe | Situação em aberto **e** marca Urgente | `/atividades?situacao=em-aberto&urgentes=sim` |
| Atividades com prazo hoje | Prazo hoje | Todos da equipe | Situação em aberto **e** data de entrega = hoje | `/atividades?prazo=hoje` |
| Atividades atrasadas | Atrasadas | Todos da equipe | Situação em aberto **e** data de entrega < hoje | `/atividades?prazo=atrasadas` |
| Atividades pendentes de conclusão | Pendentes de conclusão | Todos da equipe | Situação não encerrada. Ajuda: "Inclui as suspensas." | `/atividades?situacao=pendentes-de-conclusao` |

- No modo "Minhas" da Diretoria, os links das atividades levam também `&minhas=sim`.
- Para a Produção, os links não levam `minhas`: o servidor já limita a lista às atividades em que ela é responsável.
- "Hoje" é a data do escritório (`ICalendarioDoEscritorio.Hoje`), lida uma vez por consulta e usada em todos os
  grupos.
- Os links não levam data: depois da virada do dia, a lista e os quadros recalculam com o hoje novo.

### 3.1 Escopo

| Quem | Modo | Atividades contadas |
|---|---|---|
| Diretoria | Minhas (padrão) | Aquelas em que ela é responsável **ou** revisora, **mais** as que não têm nenhum responsável |
| Diretoria | Escritório | Todas |
| Produção | (sem troca) | Aquelas em que ela é responsável |

- "Sem nenhum responsável" quer dizer sem nenhuma entrada de responsável viva. Pela regra do domínio, só a `Criada`
  fica assim, mas a regra é escrita sobre os responsáveis, como o "Sem responsável" da #6, e não sobre a situação.
- A atividade excluída logicamente nunca conta. A entrada de responsável excluída também não, como na lista.

### 3.2 Pontos registrados

- **"Pendentes de conclusão" e "Em aberto" quase coincidem.** Pela decisão, "pendentes de conclusão" é "não
  encerrada", isto é, o "em aberto" mais as suspensas. Os dois números só diferem pela quantidade de suspensas. O
  nome também poderia sugerir outra coisa: as atividades feitas que esperam a aprovação do revisor. A decisão foi
  seguida. A ajuda "Inclui as suspensas." no quadro e no seletor explica a diferença. Fica registrado para conferir
  com o escritório depois do uso.
- **Solicitações no modo "Minhas".** Solicitação não tem dono antes de ser distribuída, então o quadro mostra o mesmo
  número nos dois modos.
- **Diferença com as "Vencidas" da #11.** O quadro "Atividades atrasadas" conta as atividades atrasadas do escopo. O
  grupo "Vencidas" e o contador da #11 contam lembretes de uma pessoa: lá a atividade só entra para quem tem de agir
  (parte pendente, revisão ou repasse), e o contador do menu tira as já vistas. Na Produção, a atividade em que a
  pessoa já concluiu a parte, mas que espera os outros, conta aqui e não lá. Os números divergem por definição.

## 4. Domínio

### Marca Urgente

- `Atividade` ganha `Urgente` (`bool`), falsa por padrão.
- **Gravação:** `Atividade.Criar` ganha o parâmetro opcional `urgente` (padrão falso), e a edição usa um método novo,
  `Atividade.DefinirUrgencia(bool urgente)`. `DadosDaAtividade` **não muda**, para não mexer nas construções
  posicionais que a #7 e outras issues também tocam.
- `DefinirUrgencia` vale em qualquer situação, como editar. Quem chama é só a Diretoria (seção 5).
- Nenhuma regra do fluxo depende da marca. Suspender, retomar, cancelar, reativar, concluir e reabrir não a mudam: a
  marca fica guardada na atividade encerrada e volta a valer quando ela é reaberta ou reativada.
- **Visibilidade da etiqueta:** o domínio expõe a regra num lugar só, por exemplo `Atividade.MostraUrgente` =
  `Urgente` **e** não encerrada. As telas usam esse valor, que vai pronto em `AtividadeResumo` e `AtividadeDetalhe`.
- **O filtro "Só urgentes" não restringe a situação.** Ele olha só a marca. Com "Todas", traz também as concluídas e
  canceladas que têm a marca guardada; nelas a etiqueta não aparece, como a "Atrasada" não aparece numa concluída
  vencida. Os quadros restringem a situação por conta própria ("em aberto e urgente").
- Não há regra de domínio ligando a marca à solicitação. Quem a liga na criação a partir da solicitação é o
  formulário (seção 7.2), e a migration, para as que já existem (seção 5.4).

### Regras dos grupos

As regras "em aberto", "não encerrada" e "atrasada" são as da #7, cada uma num lugar só do domínio. Esta spec
acrescenta "prazo hoje": em aberto e `DataEntrega == hoje`. Ela fica ao lado de "atrasada", no mesmo padrão (método
em memória e expressão traduzível pelo EF). Entre a #11 e a #12, a que entrar primeiro cria a regra, e a outra a
reaproveita.

## 5. Aplicação e persistência

### 5.1 Filtro da lista: enums no lugar dos booleanos

Proposta para combinar com a #7 antes de ela fechar (seção 12). Em vez de um booleano por grupo e por prazo, dois
enums:

```
GrupoDeSituacao { EmAberto = 1, NaoEncerradas = 2 }
PrazoDoFiltro   { Hoje = 1, Atrasadas = 2 }
```

| Campo de `ListarAtividades` e `FiltroDeAtividades` | Sentido |
|---|---|
| `Status` (já existe) | Uma situação |
| `Grupo` (`GrupoDeSituacao?`) | Substitui o `SomenteEmAberto` da #7 e acrescenta `NaoEncerradas` |
| `Prazo` (`PrazoDoFiltro?`) | Substitui o `SomenteAtrasadas` de hoje e acrescenta `Hoje` |
| `SomenteUrgentes` (`bool`) | Só as com a marca, em qualquer situação |
| `SomenteMinhas` (`bool`) | Para a Diretoria, o "Minhas" da seção 3.1. Para a Produção é ignorado, porque o escopo dela já é esse |

- Se a #7 entrar com `SomenteEmAberto`, a #12 o troca por `Grupo` numa tarefa própria, logo no começo do plano.
- Todos combinam por E com os outros filtros: responsável, revisor, cliente, processo, busca. A tela nunca manda
  `Status` junto com `Grupo`. Se vierem juntos, o resultado é a interseção, sem erro.
- Valor de enum fora do definido responde `Validacao` ("Filtro inválido."), como as outras listagens fazem com a
  situação.
- O `Detalhe` da auditoria de `ListarAtividades` passa a incluir `Grupo`, `Prazo`, `SomenteUrgentes` e
  `SomenteMinhas`.
- `AtividadeResumo` ganha `MostraUrgente`. `AtividadeDetalhe` ganha `Urgente` (o valor guardado, para o formulário) e
  `MostraUrgente`. A #7 também acrescenta `SituacaoDeVolta` em `AtividadeDetalhe`: as duas mudanças são no mesmo
  record posicional, e a #12 entra depois.

### 5.2 Uma função de filtro, um escopo, um "hoje"

Para o número do quadro e o total da lista nunca divergirem por construção:

- **Escopo.** Uma função só monta a consulta do escopo a partir do ator e de `SomenteMinhas`: tudo (Diretoria,
  Escritório), "Minhas" da Diretoria (seção 3.1) ou "responsável = ator" (Produção). `ListarAsync`, `ContarAsync` e a
  contagem dos quadros partem dela.
- **Filtro.** A função que aplica `Status`, `Grupo`, `Prazo`, `SomenteUrgentes` e os demais filtros sobre uma
  consulta é a mesma em `ListarAsync` e na contagem dos quadros. Ela recebe o "hoje" como argumento.
- **Mapa único quadro → filtro.** Fica na Application (por exemplo, `QuadrosDoInicio.FiltroDe(QuadroDoInicio)`), e
  diz, para cada quadro de atividades, o `Grupo`, o `Prazo` e o `SomenteUrgentes`:

  | Quadro | `Grupo` | `Prazo` | `SomenteUrgentes` |
  |---|---|---|---|
  | Em aberto | `EmAberto` | — | não |
  | Em aberto — urgentes | `EmAberto` | — | sim |
  | Prazo hoje | — | `Hoje` | não |
  | Atrasadas | — | `Atrasadas` | não |
  | Pendentes de conclusão | `NaoEncerradas` | — | não |

  O contador usa esse mapa para contar; a tela inicial usa o mesmo mapa para montar os links, passando pelo
  mapeamento de URL da lista (seção 7.4). Nenhum dos dois repete a regra.
- **Um "hoje".** O manipulador lê `ICalendarioDoEscritorio.Hoje` uma vez e o passa a todas as contagens.

### 5.3 Consulta nova: `ObterQuadrosDoInicio`

Fica em `Application/Atividades`.

| Campo | Tipo | Regra |
|---|---|---|
| `SomenteMinhas` | `bool` | Verdadeiro = "Minhas". Mesmo nome e mesmo sentido do filtro da lista. Para a Produção é ignorado |

Respostas:

| Situação | Resposta |
|---|---|
| Sem usuário, ou perfil Cliente | `AcessoNegado` ("Acesso negado."). A requisição não entra no portão do cliente, e o teste do portão, que percorre todas as requisições, a cobre |
| Sucesso | `QuadrosDoInicio` |

```
QuadrosDoInicio(
    int? SolicitacoesPendentes,   // nulo para a Produção
    int EmAberto, int EmAbertoUrgentes, int PrazoHoje, int Atrasadas, int PendentesDeConclusao)
```

- **Sem `IConsultaAuditavel`** (seção 8).
- **Contagem.** O repositório ganha um método (por exemplo, `ContarPorFiltrosAsync(escopo, filtros, hoje)`) que
  aplica cada filtro do mapa à mesma consulta de escopo, pela função da seção 5.2, e devolve um número por filtro.
  Uma consulta `COUNT` por grupo; quem implementa pode juntar numa só com agregação condicional, desde que use a mesma
  função de filtro.
- **Solicitações.** `ISolicitacaoRepositorio` ganha `ContarAguardandoAsync`, com a mesma condição do filtro
  "Aguardando" de `ListarSolicitacoes`.

### 5.4 Gravação e banco

- `SalvarAtividade` e `CriarAtividadeDaSolicitacao` ganham `Urgente`. Nas duas requisições o campo é **obrigatório**,
  sem valor padrão, para nenhuma gravação desligar a marca por omissão. A mudança de assinatura vai num commit isolado,
  feito logo depois de a #7 entrar na `main`, para reduzir o tempo de conflito com as outras issues que constroem essas
  requisições.
- `SalvarAtividade` chama `DefinirUrgencia` na edição e passa `urgente` a `Criar` na criação.
  `CriarAtividadeDaSolicitacao` passa `urgente` a `Criar`.
- `ObterAtividade` devolve `Urgente` e `MostraUrgente` a quem vê a atividade, Produção inclusive.
- Nada muda no portal do cliente: `AtividadeDoAndamento` não leva a marca.
- **Migration nova:**
  - coluna `urgente boolean NOT NULL DEFAULT false` em `atividades`;
  - na mesma migration, um `UPDATE` marca como urgentes as atividades não excluídas e não encerradas (status fora de
    `Concluida` 6 e `Cancelada` 9) cuja solicitação de origem tem urgência Alta (3).
  - O `UPDATE` é SQL direto e não passa pelo interceptor: não gera registro de auditoria de alteração. É uma carga
    inicial, registrada aqui.
- Sem índice novo. Os filtros por situação já usam o índice de `Status`, e a marca só restringe o que sobra.
- A troca da marca entra na auditoria de alterações da entidade sem nada a fazer, porque é uma propriedade gravada.
  `PropriedadesAuditadasTests` ganha `Urgente` na lista de `Atividade`.
- **Risco de merge:** a #9 e a #11 também criam migrations. A desta issue é gerada sobre a `main` do momento, e o
  `AppDbContextModelSnapshot` é refeito se houver conflito.

## 6. Tela inicial

### 6.1 Disposição e contrato dos blocos

Para a equipe (Diretoria e Produção), de cima para baixo:

1. Cabeçalho com a saudação, como hoje.
2. Notificações (#11), quando existirem.
3. **Quadros desta issue.**
4. Quadro da semana (#13), quando existir.

Esta issue tira o cartão "Minhas atividades". "Agenda da semana" sai com a #13. A #11 não tira nenhum. O início do
cliente não muda.

**Contrato comum dos blocos da tela inicial** (combinado entre #11, #12 e #13):

- Cada bloco é um componente próprio em `Components/Inicio`. O desta issue é `Components/Inicio/QuadrosDeAtividades.razor`.
- Recebe o ator como parâmetro (`Ator`, `UsuarioAutenticado`) e não chama `ObterMeuAcesso` de novo.
- Tem `EventCallback AoPerderAcesso`. Quando uma consulta responde `AcessoNegado`, o bloco chama o callback, e a
  `Home` encerra a tela ("Seu acesso foi encerrado. Entre novamente."), como faz hoje.
- O título do bloco é um `h2`.
- A `Home` envolve cada bloco num `ErrorBoundary`, com uma mensagem de erro e "Tentar de novo" (`Recover`). Uma exceção
  num bloco não derruba os outros.
- O `@using` de `Components/Inicio` vai em `_Imports.razor`. As três issues acrescentam a mesma linha: conflito de
  merge trivial, resolvido por quem entrar depois.

### 6.2 Os quadros

```
Resumo das atividades                          [ Minhas | Escritório ]

┌───────────────────────┐ ┌───────────────────────┐ ┌───────────────────────┐
│ Solicitações pendentes│ │ Atividades em aberto  │ │ Atividades em aberto  │
│ de distribuição       │ │                       │ │ — urgentes            │
│                       │ │                       │ │                       │
│ 3                     │ │ 12                    │ │ 2                     │
└───────────────────────┘ └───────────────────────┘ └───────────────────────┘
┌───────────────────────┐ ┌───────────────────────┐ ┌───────────────────────┐
│ Atividades com prazo  │ │ Atividades atrasadas  │ │ Atividades pendentes  │
│ hoje                  │ │                       │ │ de conclusão          │
│                       │ │                       │ │ Inclui as suspensas.  │
│ 1                     │ │ 4  (cor de alerta)    │ │ 13                    │
└───────────────────────┘ └───────────────────────┘ └───────────────────────┘
```

- **Região:** `section` com `aria-labelledby` apontando para o `h2` "Resumo das atividades".
- **Troca "Minhas | Escritório":** só para a Diretoria, à direita do título.
  - Controle segmentado do design system (`aj-segmentado`), num grupo com `role="group"` e
    `aria-label="Quais atividades contar"`. Cada botão tem `aria-pressed`.
  - Sempre abre em "Minhas". Trocar o modo consulta de novo e troca os números e os links.
  - Durante a consulta, os botões ficam com `aria-disabled="true"` e ignoram o clique (não ficam `disabled`, para o
    foco não se perder).
- **Lista de quadros:** um `ul` de itens, cada um com um link (`<a>`) que contém o nome, a ajuda (só em "Pendentes de
  conclusão") e o número. O nome acessível é o texto do link: "Atividades com prazo hoje 1".
- **Número:** um quadro com zero continua aparecendo, com o número 0. "Atividades atrasadas" com número maior que zero
  usa a cor de alerta da etiqueta "Atrasada".
- **Produção:** os cinco quadros de atividades, sem o de solicitações e sem a troca.
- **Visões:**
  - desktop: três colunas;
  - tablet e mobile: duas colunas. Com número ímpar de quadros (os cinco da Produção), o último ocupa as duas colunas;
  - no mobile (até 390px), o quadro mostra o nome curto da seção 3, pelo padrão do sistema de marcação por visão (o
    nome inteiro em `aj-desktop-tablet`, o curto em `aj-so-mobile`). Só o texto do nome se repete; o link é um só;
  - os quadros de uma linha têm a mesma altura, com o número alinhado embaixo, mesmo quando um nome quebra em duas
    linhas e o vizinho não.
- **Primeira carga:** "Carregando…" no lugar da grade.
- **Troca de modo:** os números antigos ficam à vista enquanto a consulta roda, com `aria-busy="true"` na lista. Ao
  terminar, uma região `role="status"` anuncia "Mostrando as suas atividades." ou "Mostrando as atividades do
  escritório.".
- **Falha da consulta:** a mensagem do erro ocupa o lugar da grade, num `Aviso` de erro. O título e a troca continuam,
  e trocar o modo tenta de novo. Falha não é "zero", então nenhum número aparece.
- **Acesso negado:** o bloco chama `AoPerderAcesso` (seção 6.1).

### 6.3 Design system

As classes de hoje não servem:

- `aj-totais` e `aj-total` (os totais do início do cliente) formam uma grade fixa de duas colunas, de até 520px, sem
  estado de link nem ajuda;
- `aj-grade` com `CartaoAtalho` é para atalhos com ícone e descrição, sem número.

Os quadros pedem classes novas:

- `aj-quadros`: a grade de três colunas no desktop e duas no tablet e no mobile, com o último item ímpar ocupando a
  linha e as alturas alinhadas;
- `aj-quadro`: o link, com foco visível e passagem do mouse, o nome, a ajuda e o número embaixo;
- `aj-quadro__numero--alerta`: o número na cor de alerta.

A etiqueta "Urgente" pede `aj-etiqueta--urgente`. A cor da sugestão anterior (dourado escuro) se confunde com a de
"Para correção". A etiqueta se diferencia também pela **forma** (por exemplo, um ícone de alerta ou um contorno em vez
do fundo cheio), a decidir no artifact.

`tokens.css` e `componentes.css` são cópias geradas do artifact do design system e não se editam à mão. As classes
entram primeiro no artifact e depois são copiadas, como na #7. **É pré-requisito do plano:** as tarefas de tela que
usam as classes novas esperam pela cópia. Nada provisório entra no `app.css`.

## 7. Atividades

### 7.1 Etiqueta "Urgente"

- Aparece quando `MostraUrgente` é verdadeiro (marca ligada e atividade não encerrada), ao lado da etiqueta de
  situação:
  - na ficha, para quem vê a atividade (Diretoria e Produção);
  - na lista: na coluna "Situação" da tabela do desktop e nas etiquetas do cartão do tablet e do mobile;
  - nas telas de reabrir (`AtividadeReabrir`), retomar e reativar (#7), no cabeçalho, porque a atividade volta
    urgente. Essas telas mostram a etiqueta pela marca guardada (`Urgente`), já que a atividade ainda está encerrada
    ou suspensa.

### 7.2 Formulário (nova e edição)

- Entra a caixa **"Urgente"** (`aj-opcao`), depois da complexidade. Só a Diretoria abre o formulário, então só ela
  liga e desliga a marca.
- Na edição, a caixa vem com a marca guardada (`Urgente`), mesmo em atividade encerrada.
- **A partir de uma solicitação:**
  - a caixa vem marcada quando a urgência da solicitação é Alta e desmarcada nas outras;
  - a Diretoria pode mudar antes de salvar. Se não mexer, a atividade nasce com o que a caixa mostra;
  - **releitura:** quando o formulário relê a solicitação (o conflito de versão ou a confirmação de solicitação
    cancelada, que já existem), a caixa passa a seguir a urgência relida **enquanto o diretor não mexeu nela**. Depois
    que ele mexeu, a caixa fica como ele deixou.

### 7.3 Lista (`/atividades`): controles

- **Seletor "Situação":** entra **"Pendentes de conclusão (inclui as suspensas)"** logo depois de "Em aberto". São 12
  opções, nesta ordem: Todas, Em aberto, Pendentes de conclusão (inclui as suspensas), Criada, Em andamento, Suspensa,
  Cancelada, Reaberta, Para correção, Corrigida, Feita, Concluída. O valor de URL `pendentes-de-conclusao` entra no
  mapeamento único da #7, que passa a ter 11 valores.
- **"Só atrasadas" vira o seletor "Prazo"**, com "Todos", "Vence hoje" e "Atrasadas". Duas caixas que se excluem ("Só
  atrasadas" e "Vence hoje") confundiriam. O chip "Atrasadas · N" continua e passa a marcar "Atrasadas" no seletor.
- **Caixa "Só urgentes"**, para todos da equipe.
- **Caixa "Só as minhas"**, só para a Diretoria, com a ajuda "Em que você é responsável ou revisora, e as sem
  responsável." Ela combina com os seletores de responsável e revisor (E).
- Os controles novos ficam na barra do desktop e no painel de filtros do tablet e do mobile, como os que já existem.
  No tablet, o rótulo do botão do painel da Diretoria ("Responsável, revisor") passa a "Mais filtros", porque o painel
  já não tem só pessoas.

**O que cada ação faz com cada campo** (o "aplicado" é o filtro que a lista mostra):

| Ação | Situação ou grupo | Prazo | Só urgentes | Só as minhas | Responsável e revisor | Busca | Página |
|---|---|---|---|---|---|---|---|
| Chip "Todas" | Limpa | Limpa | Mantém | Mantém | Mantém | Mantém | 1 |
| Chip "Atrasadas" | Limpa | Atrasadas | Mantém | Mantém | Mantém | Mantém | 1 |
| Chip de situação | A do chip | Limpa | Mantém | Mantém | Mantém | Mantém | 1 |
| "Buscar" (desktop, tablet, mobile) e "Filtrar" do painel | Aplica o campo | Aplica o campo | Aplica o campo | Aplica o campo | Aplica os campos | Aplica o campo | 1 |
| "Limpar" do painel | Esvazia o campo | Esvazia | Desmarca | Desmarca | Esvazia | Não mexe | — (só vale ao filtrar) |
| Fechar o painel (botão ou Esc) | O campo volta ao aplicado | Volta | Volta | Volta | Voltam | Não mexe | — |

Os chips mantêm "Só urgentes" e "Só as minhas" pelo mesmo motivo por que já mantêm responsável e revisor: são filtros
de outro eixo, que o chip não mostra.

**Estado dos chips:**

- **"Todas"** fica pressionado só quando nenhum filtro do painel está aplicado: nem situação ou grupo, nem prazo, nem
  "Só urgentes", nem "Só as minhas", nem responsável, nem revisor. A busca não conta: ela tem campo próprio à vista.
- **"Atrasadas"** fica pressionado quando o prazo aplicado é "Atrasadas".
- **Chip de situação** fica pressionado quando a situação aplicada é a dele.
- Clicar em "Todas" com "Só urgentes" aplicado limpa situação e prazo, mas "Todas" não fica pressionado: a linha de
  filtros mostra o que continua valendo.

**Linha de filtros aplicados** (padrão do resumo da #6):

- Nas três visões, logo acima da lista, uma linha `aj-ajuda` com o total da lista filtrada e o que está aplicado. Ela
  só aparece com algum filtro aplicado, busca inclusive.
- Exemplos: "12 atividades · Em aberto · Só urgentes · Só as minhas"; "3 atividades · Prazo: Atrasadas · Responsável:
  Jonas Silva"; "1 atividade · Busca: “contrato”".
- Assim o mobile, cuja paginação esconde o total, também mostra quantas atividades o filtro trouxe.

**Contadores com "Só as minhas":** o subtítulo ("N atividades · M atrasadas") e os chips "Todas · N" e "Atrasadas · N"
contam o mesmo escopo da lista. Com "Só as minhas" aplicado, contam só as "Minhas". Sem ele, contam como hoje (a
Diretoria, o escritório; a Produção, as suas). Os outros filtros continuam fora dos contadores, como hoje.

### 7.4 Lista: parâmetros da URL

| Parâmetro | Valores | Filtro |
|---|---|---|
| `situacao` | Os 10 da #7 e `pendentes-de-conclusao` | Situação ou grupo |
| `prazo` | `hoje`, `atrasadas` | Seletor "Prazo" |
| `urgentes` | `sim` | "Só urgentes" |
| `minhas` | `sim` | "Só as minhas" (Diretoria). Para a Produção é ignorado, e a caixa não aparece |

- O mapeamento entre a URL e o filtro fica num lugar só, nos dois sentidos, ao lado do mapeamento de `situacao` da #7.
  A tela inicial monta os links por ele, a partir do mapa da seção 5.2.
- Seguem as regras de URL da #7, estendidas aos quatro parâmetros:
  - valor desconhecido de qualquer parâmetro é tratado como ausente, sem erro;
  - a navegação que **muda** qualquer um dos quatro equivale a abrir a tela de novo: a busca e os filtros que não vêm
    na URL voltam a vazio, os da URL são aplicados, a lista volta à página 1, o painel fecha e o recado sai;
  - navegar para o mesmo endereço não muda nada;
  - a carga na abertura é uma só.
- A abertura com filtro guardado segue a seção 7.5.

### 7.5 Volta da ficha para a lista filtrada

O "← Atividades" da ficha (e das telas de ação, que voltam à ficha) leva à lista com o filtro de onde se veio.

- **Mecanismo:** o serviço guardado na conexão que a #6 cria (`CalendarioDeAtividadesGuardado`, em `Web/Infra`,
  `Scoped`) ganha um espaço para a lista. A #6 entra antes; a #12 acrescenta o espaço e, se a coordenação preferir,
  renomeia o serviço para um nome que cubra os dois (por exemplo, `AtividadesGuardadas`).
- **O que guarda:** o filtro aplicado da lista (busca, situação ou grupo, prazo, urgentes, minhas, responsável,
  revisor), a página e a chave da URL com que a lista foi aberta (os quatro parâmetros da seção 7.4).
- **Quando grava:** a cada consulta da lista.
- **Quando apaga:** pelas regras da #6. A navegação que sai da seção Atividades apaga, e o clique no "Atividades" do
  menu, do trilho ou da barra inferior também. Por isso, entrar pela tela inicial (de fora da seção) nunca restaura.
- **Ao abrir a lista** (uma instância nova da página):
  1. com filtro guardado **e** a URL sem nenhum dos quatro parâmetros: restaura o guardado. É o caso do "←
     Atividades", que leva a `/atividades`;
  2. com filtro guardado **e** os parâmetros da URL iguais aos da chave guardada: restaura o guardado. É o caso do
     botão "Voltar" do navegador, que volta ao endereço do atalho, e mantém o que o usuário mudou depois;
  3. nos outros casos, aplica a URL como na seção 7.4.
- A origem `produtores` e a origem `calendario` (#6) não mudam: o "Voltar" delas continua indo para Produtores e para
  o calendário.
- O F5 ou uma aba nova começam vazios, como na #6.

## 8. Auditoria

- **`ObterQuadrosDoInicio` não implementa `IConsultaAuditavel`.** Os quadros mostram só contagens do que o ator já pode
  listar, sem nenhum título, e rodam a cada visita à tela inicial e a cada troca de modo. É o mesmo tratamento dos
  contadores da #11 e do quadro da #13 e do contador de pendências do usuário. Abrir a lista pelo atalho continua
  auditado: `ListarAtividades` registra `Listou`, com os filtros no `Detalhe`.
- `ListarAtividades` continua registrando `Listou`, com `Grupo`, `Prazo`, `SomenteUrgentes` e `SomenteMinhas` no
  `Detalhe`.
- A marca Urgente entra na auditoria de alterações da atividade como qualquer propriedade. A carga da migration não
  entra (seção 5.4).

## 9. Emendas às specs anteriores

### `2026-10-06-modelagem-dominio-design.md`

- **Princípio (linha 17, "toda consulta feita no sistema pode ser rastreada"):** acrescentar a exceção: "Contagens que
  só resumem o que o usuário já pode listar, sem mostrar registros (os quadros e os contadores da tela inicial e do
  menu), não registram acesso; abrir a lista ou o registro continua registrando."
- **`RegistroAcesso`, regras de atividades (linha 609):** acrescentar "Os quadros da tela inicial
  (`ObterQuadrosDoInicio`) não registram acesso (spec `2026-12-14-quadros-do-inicio-design.md`, seção 8)."
- **Campos da atividade:** acrescentar `Urgente`: "Marca da Diretoria para as atividades com pressa. Não muda nenhuma
  regra do fluxo e fica guardada ao encerrar; a etiqueta só aparece em atividade não encerrada. Vem ligada no
  formulário da atividade criada de uma solicitação com urgência Alta."
- **Permissões:** "Marcar e desmarcar Urgente | Diretoria (pelo formulário da atividade)".
- **Listagem de atividades:** acrescentar os filtros novos: grupo (em aberto, pendentes de conclusão), prazo (vence
  hoje, atrasadas), só urgentes e, para a Diretoria, só as minhas (responsável, revisora ou sem responsável). O escopo
  de acesso não muda: a Produção continua vendo só as suas.

### `2026-11-13-solicitacoes-do-cliente-design.md`

- Onde a urgência é descrita como informação que não muda regra: acrescentar "Desde a issue #12, a urgência Alta
  deixa marcada a caixa 'Urgente' do formulário da atividade criada a partir da solicitação."
- O comentário de `UrgenciaDaSolicitacao` no código ("É informação para a equipe: não muda nenhuma regra.") passa a
  dizer: "É informação para a equipe. A Alta só sugere a marca Urgente na atividade criada a partir da solicitação."

### `2026-10-08-portal-do-cliente-design.md`

- Linha 227 (rota `/`): "Para os demais, os blocos da tela inicial da equipe: notificações (#11), quadros-resumo de
  atividades (#12) e quadro da semana (#13)."

### `2026-10-10-migracao-para-o-design-system-design.md`

- Seção 7.1 (Início): uma nota datada de 2026-12-14 registra que os cartões-atalho da equipe deram lugar aos blocos da
  tela inicial. O registro histórico não é reescrito.

## 10. Ordem e dependências

1. A #7 e a #6 entram na `main` antes desta.
2. Primeira tarefa do plano: trazer a `main` e conferir o que a #7 e a #6 deixaram (nomes dos conjuntos, do mapeamento
   de URL e do serviço guardado).
3. Logo depois, o commit isolado da mudança de assinatura de `SalvarAtividade` e `CriarAtividadeDaSolicitacao`
   (seção 5.4).
4. As classes novas do design system são pré-requisito das tarefas de tela.

## 11. Testes

### Domínio (unitários)

- `Criar` com e sem `urgente`; `DefinirUrgencia` liga e desliga em qualquer situação.
- Suspender, retomar, cancelar, reativar, concluir e reabrir não mudam a marca.
- `MostraUrgente`: verdadeiro com a marca em cada situação não encerrada (inclusive Suspensa); falso em Concluída e
  Cancelada; volta a verdadeiro depois de reabrir e de reativar.
- "Prazo hoje": verdadeiro só em aberto e com entrega hoje. Falso sem data, com outra data, na suspensa que vence hoje,
  na cancelada e na concluída.

### Aplicação (unitários)

- `ObterQuadrosDoInicio`:
  - o cliente e o usuário sem acesso recebem `AcessoNegado`;
  - a Produção recebe `SolicitacoesPendentes` nulo, e `SomenteMinhas` não muda nada para ela;
  - não é `IConsultaAuditavel`;
  - um "hoje" só: o calendário falso é lido uma vez por consulta.
- `ListarAtividades` repassa `Grupo`, `Prazo`, `SomenteUrgentes` e `SomenteMinhas`; enum fora do definido dá
  `Validacao`; `SomenteMinhas` é ignorado para a Produção, que continua presa ao seu escopo.
- `SalvarAtividade` e `CriarAtividadeDaSolicitacao` gravam a marca, na criação e na edição.

### Integração (PostgreSQL real)

- **Igualdade entre quadro e lista.** Para cada quadro e cada escopo (Diretoria "Minhas", Diretoria "Escritório",
  Produção), com o mesmo "hoje" e sem mudar os dados, o número é igual ao `Total` de `ListarAtividades` com o filtro do
  mapa. A massa cobre:
  - as nove situações, com e sem marca;
  - entrega ontem, hoje, amanhã e sem data;
  - a suspensa que vence hoje (fora de "prazo hoje", dentro de "pendentes de conclusão");
  - a concluída e a cancelada urgentes (fora de "urgentes em aberto", dentro de "Só urgentes" com "Todas");
  - a diretora só responsável, só revisora (em cada situação), as duas coisas, nenhuma;
  - a Criada sem responsável, que conta no "Minhas" de dois diretores diferentes.
- **Virada do dia:** com o calendário falso passando de um dia para o outro, "prazo hoje" e "atrasadas" mudam nos
  quadros e na lista, igual nos dois.
- Os contadores da lista (`NoEscopo` e `Atrasadas`) com e sem `SomenteMinhas`.
- A atividade excluída e a entrada de responsável excluída não contam.
- Solicitações: só "Aguardando" conta, sem as canceladas e sem as distribuídas.
- Migration: a coluna existe; as linhas antigas ficam falsas, exceto as não encerradas de solicitação Alta, que ficam
  verdadeiras; a concluída e a cancelada de solicitação Alta ficam falsas.
- `PropriedadesAuditadasTests`: `Urgente` na lista de `Atividade`.

### Web (bUnit e testes de tela)

- **Ida e volta do link:** para cada quadro, o link gerado, lido pelo leitor de URL da lista, dá exatamente o filtro do
  mapa (com e sem `minhas=sim`).
- `InicioWebTests` (os `href` mudam):
  - Diretoria: seis quadros, a troca abrindo em "Minhas" com `aria-pressed`, os links com `minhas=sim`; ao trocar para
    "Escritório", números e links sem `minhas`;
  - Produção: cinco quadros, sem solicitações e sem troca, o último ocupando a linha no tablet e no mobile;
  - estados: carregando, falha da consulta (sem números, com o título e a troca), acesso negado chamando
    `AoPerderAcesso`, exceção contida pelo `ErrorBoundary` com "Tentar de novo";
  - troca de modo: `aria-disabled` durante a consulta, números antigos com `aria-busy`, anúncio no `role="status"`;
  - "Atividades atrasadas" com a classe de alerta só quando o número é maior que zero;
  - ajuda "Inclui as suspensas." no quadro;
  - nome curto no mobile;
  - "Minhas atividades" não aparece mais; o início do cliente continua igual.
- Lista:
  - cada parâmetro da URL aplica o filtro e marca o controle; a combinação `situacao=em-aberto&urgentes=sim`; a troca de
    parâmetro com a página aberta reabre a tela; valor desconhecido é ignorado; `minhas=sim` ignorado para a Produção;
  - seletor "Situação" com as 12 opções na ordem; seletor "Prazo" com as três opções;
  - a tabela de ações da seção 7.3, linha por linha;
  - estados dos chips: "Todas" pressionado só sem filtro do painel; "Atrasadas" e o chip de situação;
  - linha de filtros aplicados nas três visões, com o total;
  - subtítulo e chips com "Só as minhas";
  - volta da ficha: os três casos da seção 7.5, o apagamento ao sair da seção e pelo menu.
- Etiqueta "Urgente" na tabela, no cartão e na ficha, só em não encerrada; nas telas de reabrir, retomar e reativar.
- Formulário: a caixa marcada a partir de solicitação Alta e desmarcada a partir de Baixa e Média; na edição, reflete
  a marca; **releitura** com a urgência mudada: a caixa segue a relida se o diretor não mexeu, e fica como ele deixou
  se mexeu.

### Testes existentes

- Os testes que usam a caixa "Só atrasadas" passam a usar o seletor "Prazo".
- Os testes do início da equipe que procuram o cartão "Minhas atividades" mudam. O de "Agenda da semana" fica até a
  #13.
- As construções de `SalvarAtividade`, `CriarAtividadeDaSolicitacao`, `ListarAtividades`, `FiltroDeAtividades`,
  `AtividadeResumo` e `AtividadeDetalhe` nos testes ganham os campos novos.

## 12. Relação com outras issues do épico

- **#7 (situações).** Pré-requisito. Esta issue usa os conjuntos "em aberto" e "não encerrada", a regra de atrasada,
  o mapeamento de `?situacao=` e a carga da lista em `OnParametersSetAsync`. **Pedidos de ajuste à spec e ao plano da
  #7, para combinar antes de ela fechar:**
  - o filtro da tela (`FiltroDeSituacao`, "todas, em aberto ou uma situação") precisa de um enum de grupo, para caber
    "Pendentes de conclusão" sem outro booleano;
  - no lugar de `SomenteEmAberto`, o enum `GrupoDeSituacao` da seção 5.1. Se a #7 já tiver fechado, a #12 faz a troca;
  - a regra de "navegar para outro valor reabre a tela" passa a valer para os quatro parâmetros da seção 7.4 e
    convive com o filtro guardado da seção 7.5;
  - o seletor passa de 11 para 12 opções, e o mapeamento de 10 para 11 valores.
- **#6 (calendário de atividades).** Entra antes. O "Minhas" daqui tem o mesmo sentido do de lá (responsável ou
  revisora), mais as sem responsável. A #12 acrescenta o espaço da lista ao serviço guardado da #6 (seção 7.5). As duas
  mexem em `Atividades.razor`: a #6 com o controle "Lista | Calendário", a #12 com os filtros novos.
- **#11 (notificações).** Fica acima destes quadros na tela inicial e segue o mesmo contrato de bloco (seção 6.1).
  Compartilha "prazo hoje", e os números divergem por definição (seção 3.2). Também cria migration.
- **#13 (quadro da semana).** Fica abaixo destes quadros, tira o cartão "Agenda da semana" e segue o mesmo contrato.
  As três mexem em `Home.razor`, `_Imports.razor` e `InicioWebTests.cs`.
- **#10 (responsáveis e revisor na ficha).** As duas mexem em `AtividadeFicha.razor`: a #10 na faixa de ações e no
  quadro de responsáveis, esta só na etiqueta do cabeçalho. Risco de conflito baixo.
- **#14 (relatório do cliente).** A marca Urgente **nunca** aparece no relatório entregue ao cliente.
- **#9 (consultas do processo).** Sem relação, exceto o risco de conflito de migration.
- **#8.** Sem relação.

## 13. Decisões minhas, para conferir

- **"Minhas" da Diretoria inclui as atividades em que ela é só revisora**, como no calendário da #6.
- **"Prazo hoje" e "Atrasadas" contam só as em aberto.** A feita que espera revisão conta; a suspensa, não.
- **Solicitações no modo "Minhas"** mostram o número do escritório (seção 3.2).
- **A marca só se troca pelo formulário de edição**, sem um botão rápido na ficha.
- **"Só atrasadas" vira o seletor "Prazo"** na lista.
- **"Todas" deixa de ficar pressionado** com "Só urgentes", "Só as minhas", responsável ou revisor aplicados. Hoje ele
  fica pressionado com responsável ou revisor.
- **Grade de quadros**, e não a tabela do print, com os nomes curtos do mobile da seção 3.
- **O modo "Minhas | Escritório" não é guardado**: toda visita abre em "Minhas".
- **Volta da ficha pelo serviço da #6**, com as três regras de abertura da seção 7.5.

## 14. Conferência contra a `main` de 2026-12-15 (`4bb0099`)

A #6, a #7, a #8, a #9, a #10 e a #13 entraram antes desta. O que mudou nesta spec por causa delas, sem mudar
nenhuma decisão de produto:

- **Grupo (seção 5.1).** A #7 já criou `GrupoDeSituacao { EmAberto = 1, NaoEncerradas = 2 }` no domínio
  (`Domain/Atividades/SituacoesDaAtividade.cs`), com `SituacoesDaAtividade.Do(grupo)`, e `ListarAtividades` e
  `FiltroDeAtividades` já têm `Grupo`. A #12 não cria outro enum de grupo nem mexe nesse: usa `NaoEncerradas` para
  "pendentes de conclusão". O pedido de ajuste à #7 da seção 12 está atendido.
- **Prazo (seção 5.1).** `SomenteAtrasadas` continua booleano na `main`. A #12 o troca por `PrazoDoFiltro`, como
  decidido, em `Application/Atividades`.
- **Seletor e URL (seção 7.3).** O mapeamento único da #7 é o `FiltroDeSituacao` (`Web/Components/Atividades`). A #12
  acrescenta a ele a opção `(null, NaoEncerradas)` com o valor `pendentes-de-conclusao`, logo depois de "Em aberto", e
  troca o rótulo do grupo de "Não encerradas" para "Pendentes de conclusão (inclui as suspensas)". Os parâmetros
  `prazo`, `urgentes` e `minhas` ficam num irmão dele, com a mesma forma (valor da URL nos dois sentidos).
- **Tela inicial (seção 6.1).** A #13 já deixou a `Home` em blocos empilhados, cada um num `ErrorBoundary` com "Tentar
  de novo", com o `@using` de `Components/Inicio` em `_Imports.razor` e o cartão "Minhas atividades" esperando esta
  issue. O bloco `QuadrosDeAtividades` entra entre o lugar das notificações (#11, ainda fora da `main`) e
  `AudienciasDaSemana`, e o cartão sai. O componente entra em `Migradas` de `TelasNoDesignSystemTests`.
- **Retomar e reativar (seção 7.1).** Na `main`, retomar e reativar não são telas: abrem um diálogo sobre a ficha
  (`MudancaDeSituacao`), com a linha "Volta para: <situação>". A etiqueta "Urgente" entra nesse diálogo, ao lado da
  linha "Volta para", quando a marca está guardada. Reabrir continua uma tela (`AtividadeReabrir`), e o cabeçalho dela
  mostra a etiqueta pela marca guardada.
- **Volta da ficha (seção 7.5).** O serviço da #6 é `CalendarioDeAtividadesGuardado` (`Web/Infra`). A #12 acrescenta o
  espaço da lista sem renomeá-lo, para não mexer nos arquivos da #6; o comentário do serviço passa a dizer que ele
  guarda a lista também.
- **Ficha (#10).** O quadro de responsáveis mudou, mas a etiqueta fica no cabeçalho (`CabecalhoDaAtividade`), que a
  #10 não alterou.
- **Ação simples em modal.** Esta issue não cria ação nova: a marca se troca no formulário da atividade, que é
  cadastro amplo.

## 15. O que mudou na implementação

- **Reabrir.** Com a #15 (`main` 12e3b07), devolver e reabrir viraram diálogo sobre a ficha (`MotivoComResponsaveis`),
  e `/atividades/{id}/reabrir` só leva à ficha. A etiqueta vai numa linha no topo do formulário do diálogo: "Volta com
  a marca [Urgente]", só ao reabrir e só com a marca guardada. Devolver não mostra a marca.
- **Retomar e reativar.** A etiqueta vai na mesma linha do "Volta para: …", depois da situação.
- **Etiqueta.** A marcação da etiqueta ficou num componente próprio, `EtiquetaUrgente`, usado pela
  `EtiquetaDeSituacao` e pelas telas de volta.
- **Volta da ficha.** A lista guardada volta quando o endereço não traz filtro ou traz o mesmo com que ela foi aberta;
  a página também volta. Entrar de fora da seção ou pelo item "Atividades" do menu começa do zero.
- **Falha nos quadros.** Depois de uma falha, clicar no modo já pressionado também tenta de novo (não só trocar).
