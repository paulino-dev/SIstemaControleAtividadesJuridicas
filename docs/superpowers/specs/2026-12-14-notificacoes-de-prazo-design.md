# Notificações de prazo das atividades

Data: 2026-12-14
Estado: spec para revisão (nada implementado)
Issue: #11, do épico #5 "Melhorias de dezembro"
Emenda: `2026-10-06-modelagem-dominio-design.md` (a seção de fora do escopo citava "notificações por e-mail ou
mensagem"; o lembrete dentro do sistema passa a existir, o e-mail continua fora)

## 1. Objetivo

O pedido do cliente (Jonas, 17/11/2026, 14:13, com o print da tela inicial):

> Aqui na tela inicial e no campo do menu localizado na lateral esquerda, adicionar um campo de notificações.
> Basicamente lembretes das atividades, um dia antes, no dia do vencimento e todos os dias após o prazo da atividade.

Cada pessoa da equipe passa a ver, na tela inicial e por um item do menu lateral com contador, os lembretes de prazo
das atividades em que ela tem algo a fazer: na véspera do prazo, no dia do prazo e em todos os dias depois dele,
enquanto a atividade não sair da mão dela. O lembrete que ela já abriu deixa de contar como novo naquele dia; se a
atividade continuar atrasada, ele volta como novo no dia seguinte.

### Critérios de sucesso

- Ninguém recebe lembrete de atividade que não pode ver (a Produção só das atividades em que é responsável).
- Um prazo nunca chega ao dia do vencimento sem ter gerado o lembrete de véspera, a quem tem algo a fazer, no último
  dia útil antes dele.
- Uma atividade atrasada aparece como novo todo dia, até ser resolvida.
- O contador do menu mostra só os lembretes ainda não vistos no dia.
- Nenhuma atividade com prazo perto ou vencido fica sem lembrete para alguém ativo.

### Fora do escopo

E-mail, mensagem ou qualquer aviso fora do sistema; lembretes para clientes do portal; lembretes de eventos da agenda
(inclusive os de tipo "Prazo"); aviso em tempo real (o contador se atualiza ao trocar de tela, não sozinho);
rotina em segundo plano; histórico de lembretes de dias passados; configurar a antecedência do lembrete; cadastro de
feriados pela tela.

## 2. Decisões

As seis primeiras foram tomadas pelo dono do produto, sobre as opções do brainstorming.

| Tema | Decisão |
|---|---|
| "Novo" e "visto" | O lembrete é marcado como visto ao ser aberto. Se a atividade continuar com lembrete no dia seguinte, ele volta como novo |
| Quem recebe | Quem tem algo a fazer: os responsáveis que ainda não concluíram a sua parte e, quando a atividade aguarda revisão, o revisor |
| Diretoria | Os lembretes dela, pela regra acima, e mais os das atividades ainda não distribuídas (situação Criada) com prazo perto ou vencido |
| Véspera de prazo depois de fim de semana ou feriado | O lembrete de "um dia antes" sai no dia útil anterior ao prazo, considerando os feriados do calendário do escritório |
| Canal | Só dentro do sistema, sem e-mail |
| Tela inicial | Notificações no topo; depois os quadros-resumo da #12; depois o quadro da semana da #13. Os dois cartões de atalho de hoje saem |
| Como os lembretes existem | Calculados na hora, a partir das atividades e da data de hoje no fuso do escritório. Não há rotina que os grave |
| O que fica gravado | Só o "visto": quem viu, qual atividade, em que dia e com que data de entrega |

Alternativas descartadas:

- **Lembrete sempre aceso, sem "visto":** o número no menu ficaria aceso o tempo todo para quem tem atrasadas, e
  perderia o sentido.
- **Rotina diária que grava as notificações:** exige um serviço em segundo plano, que hoje não existe no sistema. Se
  o servidor estiver desligado à meia-noite, os lembretes do dia não saem, a menos que a rotina recupere os dias
  perdidos. Também guardaria um histórico que ninguém pediu. A única vantagem seria preparar um e-mail futuro, que
  está fora do escopo.

## 3. A regra dos lembretes

### 3.1 Datas

- **Hoje:** `ICalendarioDoEscritorio.Hoje`, a data no fuso do escritório.
- **Dia útil:** de segunda a sexta, exceto os feriados da seção 3.4.
- **Próximo dia útil depois de hoje (`limite`):** o primeiro dia útil estritamente depois de hoje.
- **Tipo do lembrete** de uma atividade com `DataEntrega` (`prazo`):

| Tipo | Quando | Texto |
|---|---|---|
| `Vencida` | `prazo < hoje` | "Venceu há N dias" (N = dias corridos; "Venceu ontem" quando N = 1) |
| `VenceHoje` | `prazo == hoje` | "Vence hoje" |
| `Vespera` | `hoje < prazo <= limite` | "Vence amanhã" quando `prazo == hoje + 1`; senão "Vence na segunda-feira, 21/12" (o dia da semana e a data) |
| (nenhum) | `prazo > limite`, ou sem data de entrega | — |

`hoje < prazo <= limite` equivale a "não há dia útil entre hoje e o prazo", ou seja, hoje já é o último dia útil
antes do prazo, ou um dia não útil depois dele. Exemplos:

- O prazo é na segunda e não há feriado. Na sexta, no sábado e no domingo, o lembrete é `Vespera` ("Vence na
  segunda-feira, …"). Na segunda, `VenceHoje`. Da terça em diante, `Vencida`.
- O prazo cai num sábado. Na sexta, `Vespera` ("Vence amanhã"). No sábado, `VenceHoje`. No domingo, `Vencida`. O
  prazo em si não muda por cair em dia não útil.
- O prazo é na quinta e a quarta é feriado. Na terça e na quarta, `Vespera`.

O lembrete `Vencida` existe em todos os dias corridos, inclusive nos não úteis. Quem entra no sábado vê a atividade
atrasada como nova.

### 3.2 Quem recebe

Uma atividade gera no máximo um lembrete por pessoa por dia. Os papéis abaixo dizem a razão, mostrada no lembrete.

| Situação da atividade | Quem recebe | Razão mostrada |
|---|---|---|
| Criada (ainda sem responsáveis) | Todos os usuários ativos de Diretoria | "Ainda não distribuída" |
| Direcionada ("Em andamento", depois da #7), Para correção, Reaberta | Cada responsável com a parte pendente | "Sua parte está pendente" |
| Feita, Corrigida | O revisor | "Aguarda a sua revisão" |
| Concluída, e as novas Suspensa e Cancelada da #7 | Ninguém | — |

- **Lista fechada de situações:** as situações que geram lembrete estão numa lista explícita. Uma situação nova nasce
  sem lembrete, e é assim que Suspensa e Cancelada (#7) ficam de fora sem mudança aqui. Quem implementar por último,
  entre esta issue e a #7, confere a lista com o nome final das situações.
- **Responsável que já concluiu a parte:** não recebe, mesmo que a atividade continue atrasada esperando os outros.
- **Revisor que também é responsável com parte pendente:** recebe um lembrete só. A razão é a da situação: pendente
  em Direcionada, Para correção e Reaberta; revisão em Feita e Corrigida.
- **Ninguém ativo para agir (decisão minha):**
  - O caso: a atividade está em Direcionada, Para correção ou Reaberta e todos os responsáveis pendentes estão
    inativos; ou está em Feita ou Corrigida e o revisor está inativo.
  - O que acontece: o lembrete vai para todos os diretores ativos, com a razão "Sem ninguém ativo para agir". É a
    mesma lógica das não distribuídas, para cumprir o último critério de sucesso.
  - Por quê: o usuário inativo não entra no sistema, então o lembrete dele nunca seria visto.
- **Lembretes da Diretoria:** só os das linhas acima. Não há lembrete de todas as atividades do escritório, porque essa
  visão é a dos quadros-resumo da #12.
- **Clientes do portal:** nunca recebem lembretes. O item do menu e o quadro não aparecem para eles.

### 3.3 Visto e novo

- **Chave do "visto":** usuário, atividade, dia (hoje) e a data de entrega do momento em que foi visto.
  - Trocar o prazo no mesmo dia gera um lembrete novo, porque a data de entrega muda.
  - No dia seguinte, o mesmo lembrete volta como novo, porque o dia muda.
- **O que marca como visto:**
  - Abrir a ficha da atividade, por qualquer caminho (pelo lembrete, pela lista de atividades, por um link), marca
    como visto o lembrete daquele dia de quem abriu, se houver. Quem abriu a atividade já a viu.
  - O botão "Marcar todos como vistos", na página de notificações e no quadro da tela inicial, marca os lembretes
    mostrados naquele momento.
- **Abrir a página ou a tela inicial não marca nada.** Senão, o quadro no topo do Início apagaria o contador a cada
  entrada no sistema.
- **O lembrete visto continua na lista** até a atividade sair da mão da pessoa. Ele só deixa de ter a marca "Novo" e
  deixa de contar no contador.

### 3.4 Feriados

Não existe hoje um calendário de feriados no sistema. O dono do produto respondeu "considerando feriados do calendário
do escritório"; esta spec cria esse calendário, fixo no código:

- **Nacionais fixos:** 1º/1, 21/4, 1º/5, 7/9, 12/10, 2/11, 15/11, 20/11 e 25/12.
- **Móveis, calculados a partir da Páscoa:** segunda e terça de Carnaval, Sexta-feira Santa e Corpus Christi. Os
  três últimos são ponto facultativo nacional, mas o expediente forense para neles.
- **Estaduais e municipais:** ficam de fora por enquanto (ver a seção 8).

O cálculo fica numa classe pura do domínio (`DiasUteis`, em `Domain/Comum`), com `EhDiaUtil(DateOnly)` e
`ProximoDiaUtil(DateOnly)`. Ela não entra na interface `ICalendarioDoEscritorio`, que a #8 e a #9 também estendem
(`ParaLocal` e `InicioDoDiaEmUtc`); assim os três trabalhos não brigam pelo mesmo arquivo. Se mais tarde os feriados
passarem a ser cadastrados, a classe vira uma porta.

## 4. Dados

Tabela nova `lembretes_vistos`. Não é `Entidade`: não tem `Id` próprio, carimbos nem exclusão lógica, e por isso o
interceptor de auditoria não a registra, como acontece com `RegistroAcesso`. Marcar um lembrete como visto não é um
fato que a auditoria precise guardar.

| Coluna | Tipo | Regra |
|---|---|---|
| `usuario_id` | uuid | Obrigatório, FK para `usuarios` |
| `atividade_id` | uuid | Obrigatório, FK para `atividades` |
| `dia` | date | Obrigatório; o "hoje" do escritório quando foi visto |
| `data_entrega` | date | Obrigatório; a data de entrega da atividade quando foi vista |
| `visto_em` | timestamptz | Obrigatório |

- **Chave primária:** (`usuario_id`, `atividade_id`, `dia`, `data_entrega`).
- **Gravação idempotente:** se a linha já existe, nada acontece (`ON CONFLICT DO NOTHING`, ou o equivalente pelo EF).
  Duas abas marcando ao mesmo tempo não dão erro.
- **Limpeza:** na mesma gravação, as linhas do próprio usuário com `dia` anterior a hoje são apagadas. Elas não servem
  mais para nada, e assim a tabela fica com no máximo um dia de linhas por pessoa.

## 5. Casos de uso

Nenhum é aberto ao cliente: todos recusam o ator de perfil Cliente com `AcessoNegado`. Nenhum implementa
`IConsultaAuditavel`.

- **Por que as consultas não são auditadas:** mostram só atividades que o ator já pode ver, e rodam a cada troca de
  tela (o contador). É o mesmo tratamento do contador de pendências do usuário. Abrir a ficha continua auditado como
  hoje.

| Requisição | O que faz |
|---|---|
| `ListarMeusLembretes()` | Os lembretes de hoje do ator, cada um com: atividade (id, título), nome do cliente, data de entrega, tipo (`Vencida`, `VenceHoje`, `Vespera`), dias de atraso, razão e se é novo. Também devolve o total e o total de novos |
| `ContarMeusLembretesNovos()` | Só o número de lembretes novos, para o contador do menu. É uma consulta mais leve, que não traz os títulos |
| `MarcarLembretesVistos(IReadOnlyList<Guid> AtividadeIds)` | Marca como vistos os lembretes de hoje do ator para essas atividades, com a data de entrega atual de cada uma. Ignora, sem erro, as atividades que não estão nos lembretes dele hoje (prazo mudou, atividade concluída ou excluída) |

**Ordem da lista:**

1. As vencidas, da mais atrasada para a menos atrasada.
2. As que vencem hoje.
3. As de véspera, pela data de entrega.
4. Dentro de cada grupo, pelo título.

**Porta da Infrastructure:** `ILembretesDePrazo`. Ela faz a consulta e a gravação. A consulta busca as atividades
vivas das situações da seção 3.2 com `data_entrega <= limite`, junta os responsáveis pendentes, o revisor e a
atividade de cada usuário, e marca os vistos pela tabela da seção 4.

- **O que fica na Application:** calcular `hoje` e `limite` (pelo calendário e por `DiasUteis`) e passar os dois à
  porta, como `ListarAtividades` faz com `hoje`.
- **Índice:** `atividades.data_entrega` já tem índice.

## 6. Telas

### 6.1 Menu

- **Menu lateral (desktop, e o menu completo do "Mais" no tablet e no mobile):**
  - item novo "Notificações", com o ícone novo "sino", no grupo "Dia a dia", logo depois de "Início". Ele leva a
    `/notificacoes`;
  - com lembretes novos, o item mostra um contador em pílula ("3"; acima de 99, "99+");
  - o leitor de tela ouve "Notificações, 3 novas".
- **Trilho do tablet e barra inferior do mobile:**
  - não ganham item novo, porque já estão cheios;
  - o contador aparece sobre o ícone do "Início", que é onde fica o quadro de notificações;
  - o leitor de tela ouve "Início, 3 notificações novas".
- **Rotas:** `notificacoes` entra nas listas de destinos do menu da equipe (`MenuDaProducao` e `MenuDaDiretoria`) e
  fica fora dos trilhos e das barras, de modo que o "Mais" acende nessa tela, como já acontece com as demais telas
  que só estão no menu.
- **Atualização do contador:**
  - quando o layout carrega e a cada troca de tela;
  - logo depois de qualquer marcação de visto. Um serviço com escopo do circuito, na Web, guarda o número e avisa o
    layout quando ele muda; a página de notificações, o quadro do Início e a ficha da atividade chamam esse serviço
    depois de marcar;
  - não há atualização em tempo real.
- **Pré-renderização:** o contador pode ir junto do ator no estado persistido, como o layout já faz com o ator. A
  decisão fica com o construtor, desde que o número não pisque de errado para certo na primeira renderização
  interativa.
- **Conflito de arquivo:** a #6 vai pôr `@onclick` nos links "Atividades" do `MainLayout.razor` (no menu, no trilho e
  na barra inferior). As duas mudanças são vizinhas mas independentes; quem entrar por último resolve o merge sem
  mudar o comportamento da outra.

### 6.2 Página `/notificacoes`

- **Cabeçalho:** título "Notificações" e o subtítulo com a contagem ("5 lembretes, 2 novos").
- **Lista em três grupos com título:** "Vencidas", "Vencem hoje" e "Próximos prazos". O grupo vazio não aparece.
- **Cada lembrete:**
  - o título da atividade, que é o link para `/atividades/{id}`;
  - na segunda linha, o cliente (se houver), a data de entrega e a razão;
  - o texto do tipo ("Venceu há 3 dias"), com a cor de atrasada do design system quando vencida;
  - a marca "Novo" quando não foi visto.
- **Ação da tela:** "Marcar todos como vistos", que aparece só quando há novos.
- **Vazio:** "Nenhum prazo vencido, para hoje ou para o próximo dia útil."
- **Erro na consulta:** o aviso de erro no lugar da lista, como nas outras listas. Um erro não é "nenhum lembrete".
- **Tamanho:** sem paginação. A lista é de uma pessoa, e só tem prazos vencidos, de hoje e da véspera.
- **Layout:** a página segue o padrão das listas atuais: tabela no desktop, cartões no tablet e no mobile.

### 6.3 Tela inicial da equipe

A ordem, de cima para baixo:

1. **Quadro "Notificações":**
   - os até 5 primeiros lembretes, na ordem da seção 5, no mesmo formato da página, só que compacto;
   - no rodapé, "Ver todas (N)", que leva a `/notificacoes`, e "Marcar todos como vistos" quando há novos;
   - o vazio tem o mesmo texto da página.
2. **Quadros-resumo da #12.**
3. **Quadro da semana da #13** (audiências e reuniões).

- **Os dois cartões de atalho de hoje** ("Minhas atividades" e "Agenda da semana") saem.
- **Quem entra primeiro faz o esqueleto:** das três issues (#11, #12 e #13), a primeira a ser integrada monta a tela
  inicial em seções empilhadas, e as outras encaixam a sua seção no lugar combinado acima. Se esta for a primeira,
  ela tira os dois cartões; se não, ela só insere o quadro no topo.
- **Tela inicial do cliente:** não muda.

### 6.4 Ficha da atividade

Ao carregar com sucesso, a ficha manda `MarcarLembretesVistos([id])` e avisa o contador. Uma falha nessa marcação não
atrapalha a ficha: o lembrete continua novo, e nada aparece para o usuário.

## 7. Testes

- **Unidade, `DiasUteis`:**
  - os feriados fixos;
  - os móveis de alguns anos conhecidos (Páscoa de 2026: 5/4; de 2027: 28/3);
  - o próximo dia útil a partir de sexta, de sábado, de véspera de feriado e de feriado emendado no fim de semana.
- **Unidade, regra do tipo do lembrete (seção 3.1):** cada linha da tabela e os três exemplos.
- **Integração (banco real, como os testes atuais de repositório):**
  - **quem recebe**, cada linha da tabela da seção 3.2: responsável com parte concluída não recebe; revisor só em Feita
    ou Corrigida; Criada vai para todos os diretores ativos; ninguém ativo para agir vai para a Diretoria; revisor que
    também é responsável recebe um lembrete só; Produção nunca vê atividade em que não é responsável; atividade
    excluída e concluída não geram lembrete;
  - **visto:** marcar e depois listar; o mesmo lembrete volta como novo no dia seguinte, com o relógio de teste
    avançado; trocar o prazo no mesmo dia gera um novo; marcar duas vezes não dá erro; a limpeza apaga os dias
    anteriores só do próprio usuário;
  - **cliente:** as três requisições recusadas com `AcessoNegado`.
- **Web e interativos (no padrão dos `*WebTests` e `*InterativoTests`):**
  - o item do menu com contador, e o contador no Início do trilho e da barra inferior;
  - a página com os três grupos e o vazio;
  - "Marcar todos como vistos" zera o contador sem recarregar;
  - abrir a ficha baixa o contador;
  - a tela inicial com o quadro no topo e sem os cartões antigos;
  - a tela inicial do cliente sem nada disso.

## 8. Pontos para a revisão da spec

- **Feriados estaduais e municipais:** dependem da cidade do escritório, que o sistema não guarda. Opções: (a) ficam
  de fora, como está nesta spec; (b) uma lista fixa no código para a cidade e o estado do escritório; (c) um cadastro
  de feriados pela Diretoria, que seria uma tela nova. A recomendação é (a) agora e (c) se o cliente sentir falta.
- **Recesso forense (20/12 a 20/1):** não entra. O prazo da atividade é interno do escritório, não o prazo processual.
- **Leitura de "marcar como visto ao abrir":** esta spec entende que é ao abrir a atividade, não ao abrir a lista
  (seção 3.3). Se a intenção era abrir a lista, o quadro no topo do Início zeraria o contador a cada entrada.
