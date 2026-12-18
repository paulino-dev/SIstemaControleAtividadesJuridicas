# Notificações de prazo das atividades

Data: 2026-12-14
Estado: revisada ("aprovada com ajustes"); ajustes e decisões do dono do produto de 14/12 e de 18/12 aplicados;
conferida em 18/12 contra a `main` em `a8a6410` (com #6, #7, #10, #12, #13, #14 e #15)
Origem: issue #11 ("Notificações de prazo das atividades"), do épico #5; pedido do Jonas em 17/11/2026
(`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 7)
Depende de: issue #7 (`2026-12-14-situacoes-da-atividade-design.md`), já na `main`
Emenda: `2026-10-06-modelagem-dominio-design.md` (fora do escopo) e `2026-10-10-migracao-para-o-design-system-design.md`
(seção 7.1 e o menu). O texto das emendas está na seção 11 e é aplicado durante a implementação.

## 1. Objetivo

O pedido do cliente (Jonas, 17/11/2026, 14:13, com o print da tela inicial):

> Aqui na tela inicial e no campo do menu localizado na lateral esquerda, adicionar um campo de notificações.
> Basicamente lembretes das atividades, um dia antes, no dia do vencimento e todos os dias após o prazo da atividade.

Cada pessoa da equipe passa a ver, na tela inicial e por um item do menu lateral com contador, os lembretes de prazo
das atividades em que ela tem algo a fazer: no último dia útil antes do prazo, no dia do prazo e em todos os dias depois
dele, enquanto a atividade estiver com ela. O lembrete deixa de ser novo quando ela abre a ficha da atividade; se a
atividade continuar com lembrete no dia seguinte, ele volta como novo.

### Critérios de sucesso

- Ninguém recebe lembrete de atividade que não pode ver (a Produção só das atividades em que é responsável).
- Um prazo nunca chega ao dia do vencimento sem ter gerado o lembrete de véspera, a quem tem algo a fazer, no último
  dia útil antes dele.
- Uma atividade vencida aparece como nova todo dia, até sair da mão de quem a recebe.
- O contador do menu é igual ao número de lembretes novos da lista.
- Toda atividade em aberto e com data de entrega, com prazo perto ou vencido, gera lembrete para ao menos um usuário
  ativo.

### Fora do escopo

E-mail, mensagem ou qualquer aviso fora do sistema; lembretes para clientes do portal; lembretes de eventos da agenda
(inclusive os de tipo "Prazo"); aviso em tempo real (o contador se atualiza ao trocar de tela); rotina em segundo
plano; histórico de lembretes de dias passados; configurar a antecedência do lembrete; tela de cadastro de feriados.

## 2. Decisões

| Tema | Decisão | Quem decidiu |
|---|---|---|
| Novo e visto | Abrir a ficha da atividade, por qualquer caminho, marca o lembrete do dia como visto. Abrir a lista ou o Início não marca. Há também "Marcar todos como vistos" | Dono do produto |
| Volta como novo | No dia seguinte, se o lembrete continuar valendo; e na hora, se a atividade mudar de situação (devolvida para correção, reaberta) ou de prazo depois de vista | Dono do produto |
| Vencidas | Voltam como novas todo dia, sem limite | Dono do produto |
| Quem recebe | Quem tem algo a fazer: os responsáveis com a parte pendente e, quando a atividade aguarda revisão, o revisor (se for Diretoria ativa) | Dono do produto |
| Diretoria | Os lembretes dela, pela regra acima, mais as atividades Criadas com data de entrega e as que não têm ninguém ativo para agir | Dono do produto |
| Criada sem data de entrega | Não gera lembrete | Dono do produto |
| Véspera depois de fim de semana ou feriado | O lembrete de "um dia antes" sai no último dia útil antes do prazo | Dono do produto |
| Feriados | Por enquanto, só os nacionais, calculados no código (inclusive os móveis). A lista configurável de dias sem expediente existe e funciona, mas vai vazia: cidade, estado e recesso do escritório entram depois, só por configuração (decisão de 18/12). Sem tela | Dono do produto |
| Canal | Só dentro do sistema | Dono do produto |
| Tela inicial | Notificações no topo, depois os quadros da #12, depois o quadro da semana da #13 | Dono do produto |
| Voltar da ficha aberta por um lembrete | Volta a quem abriu: `?de=notificacoes` volta à página de notificações, `?de=inicio` ao Início, no padrão de `OrigemDaAtividade` | Minha |
| "Marcar todos" no Início | Só aparece quando todos os novos estão à vista no quadro; senão, só "Ver todas (N)" | Dono do produto |
| Como os lembretes existem | Calculados na hora, a partir das atividades e da data de hoje no fuso do escritório. Só o "visto" é gravado | Brainstorming |

### Abordagens consideradas

- **Lembrete sempre aceso, sem "visto".** Descartada: o contador ficaria aceso o tempo todo para quem tem atrasadas.
- **Rotina diária que grava as notificações.** Descartada: exige um serviço em segundo plano que o sistema não tem;
  com o servidor desligado à meia-noite, os lembretes do dia não saem sem recuperação dos dias perdidos; e guarda um
  histórico que ninguém pediu.
- **Calculados na hora, com "visto" gravado (escolhida).** Uma consulta sobre as atividades e uma tabela pequena.

## 3. A regra dos lembretes

### 3.1 Conjuntos e regras de prazo reaproveitados

Esta issue não cria lista própria de situações. Usa as regras que ficam no domínio, cada uma num lugar só:

| Regra | De onde vem | Uso aqui |
|---|---|---|
| "Em aberto" (`Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida`, `Reaberta`) | #7: `SituacoesDaAtividade.EmAberto` e `EstaEmAberto()` | Só atividade em aberto gera lembrete. Suspensa (que pausa o prazo), Cancelada e Concluída não geram |
| "Atrasada" (em aberto e `DataEntrega < hoje`) | #7: `Atividade.EstaAtrasada(hoje)` | O tipo `Vencida` |
| "Prazo hoje" (em aberto e `DataEntrega == hoje`) | #12: `Atividade.VenceHoje(hoje)` | O tipo `VenceHoje` |
| "Aguarda partes" (`EmAndamento`, `ParaCorrecao`, `Reaberta`) | Esta issue expõe | Quem recebe como responsável |
| "Aguarda revisão" (`Feita`, `Corrigida`) | Esta issue expõe | Quem recebe como revisor |

**Aguarda partes e aguarda revisão.** Hoje são propriedades privadas de `Atividade` e estão repetidas em
`ObterAtividade` (nas ações). Esta issue as expõe em `SituacoesDaAtividade`, no mesmo padrão dos conjuntos da #7
(lista estática que o EF traduz em `IN` e extensão sobre `StatusAtividade`), e os dois lugares passam a usá-las. Na
consulta dos lembretes, "em aberto e com a data no intervalo" é escrito sobre as mesmas listas, como o repositório de
atividades já faz com "atrasada" e "prazo hoje".

### 3.2 Datas e tipos

- **Hoje:** `ICalendarioDoEscritorio.Hoje`, a data no fuso do escritório.
- **Dia útil:** segunda a sexta, exceto os feriados e os dias sem expediente da seção 3.5.
- **Limite:** o primeiro dia útil estritamente depois de hoje (`DiasUteis.ProximoDiaUtil(hoje)`).

| Tipo | Quando (atividade em aberto, com `DataEntrega` = `prazo`) | Texto |
|---|---|---|
| `Vencida` | Atrasada: `prazo < hoje` | "Venceu ontem" (1 dia); "Venceu há N dias" (N em dias corridos) |
| `VenceHoje` | Prazo hoje: `prazo == hoje` | "Vence hoje" |
| `Vespera` | `hoje < prazo <= limite` | "Vence amanhã" quando `prazo == hoje + 1`; senão "Vence" + o dia da semana com o artigo certo + a data: "Vence no domingo, 20/12", "Vence na segunda-feira, 21/12" |
| (nenhum) | `prazo > limite`, ou sem data de entrega | — |

`hoje < prazo <= limite` quer dizer "não há dia útil entre hoje e o prazo". Exemplos, sem feriado:

- **Prazo na segunda:** sexta, sábado e domingo mostram `Vespera`; segunda mostra `VenceHoje`; da terça em diante,
  `Vencida`.
- **Prazo no sábado:** sexta mostra `Vespera` ("Vence amanhã"); sábado mostra `VenceHoje`; domingo já é `Vencida`. O
  prazo não muda por cair em dia não útil.
- **Prazo na quinta, com a quarta sem expediente:** terça e quarta mostram `Vespera`.

`Vencida` vale em todos os dias corridos, inclusive nos não úteis.

### 3.3 Quem recebe

Uma atividade gera no máximo um lembrete por pessoa por dia. A razão aparece no lembrete.

| Situação da atividade | Quem recebe | Razão |
|---|---|---|
| `Criada`, com data de entrega | Todos os usuários ativos de Diretoria | "Ainda não distribuída" |
| Aguarda partes (`EmAndamento`, `ParaCorrecao`, `Reaberta`) | Cada responsável ativo com a parte pendente | "Sua parte está pendente" |
| Aguarda revisão (`Feita`, `Corrigida`) | O revisor, se for usuário ativo de perfil Diretoria | "Aguarda a sua revisão" |
| Aguarda partes, e nenhum responsável pendente está ativo | Todos os usuários ativos de Diretoria | "Sem ninguém ativo para agir" |
| Aguarda revisão, e o revisor está inativo ou deixou de ser Diretoria | Todos os usuários ativos de Diretoria | "Sem ninguém ativo para agir" |
| Fora de "em aberto" (`Concluida`, `Suspensa`, `Cancelada`) | Ninguém | — |

- **Responsável que já concluiu a parte:** não recebe, mesmo com a atividade vencida esperando os outros.
- **Um responsável pendente ativo e outro inativo:** o ativo recebe; não há repasse à Diretoria.
- **A mesma pessoa por dois caminhos** (diretor que é responsável pendente e também recebe pelo repasse, por exemplo):
  recebe um lembrete só. A razão é a do papel direto (parte pendente ou revisão), que vem antes do repasse.
- **Revisor rebaixado:** se o revisor perdeu o perfil Diretoria ou foi inativado, ele não recebe, e vale o repasse.
- **Diretoria não recebe lembrete de todas as atividades do escritório.** Essa visão é a dos quadros da #12.
- **Clientes do portal nunca recebem.** O item do menu, o contador e o quadro não aparecem para eles.

### 3.4 Visto e novo

- **Chave do "visto":** usuário, dia, atividade, data de entrega e a ordem da última mudança de situação da atividade
  (`AtividadeHistoricoStatus.Ordem` da linha mais recente).
  - No dia seguinte, o lembrete volta como novo, porque o dia muda.
  - Prazo trocado depois de visto: volta como novo na hora, porque a data de entrega muda.
  - Devolvida para correção, reaberta, ou qualquer outra mudança de situação depois de vista: volta como nova na hora,
    porque a ordem muda. Isso cobre o caso de quem viu, concluiu a parte e recebeu a atividade de volta no mesmo dia.
- **O que marca como visto:**
  - Abrir a ficha da atividade, por qualquer caminho, marca o lembrete de hoje de quem abriu, se houver. Só na fase
    interativa da ficha (seção 6.5).
  - "Marcar todos como vistos", na página e no quadro do Início, marca os lembretes mostrados naquele momento.
- **Abrir a página de notificações ou o Início não marca nada.**
- **O lembrete visto continua na lista** enquanto valer, sem a marca "Novo" e fora do contador.

### 3.5 Dias úteis, feriados e dias sem expediente

Classe `DiasUteis`, em `Domain/Comum`, instância imutável que recebe a lista de dias sem expediente e expõe
`EhDiaUtil(DateOnly)` e `ProximoDiaUtil(DateOnly)`. É registrada como singleton a partir da configuração. Ela não entra
em `ICalendarioDoEscritorio`, que a #8 e a #9 também estendem (`ParaLocal`, `InicioDoDiaEmUtc`); assim os três
trabalhos não disputam a mesma interface.

**No código, todo ano:**

- **Feriados nacionais fixos:** 1º/1, 21/4, 1º/5, 7/9, 12/10, 2/11, 15/11, 20/11 e 25/12.
- **Sexta-feira Santa:** feriado. Calculada a partir da Páscoa.
- **Carnaval (segunda e terça) e Corpus Christi:** ponto facultativo nacional, em que o expediente forense para.
  Calculados a partir da Páscoa e tratados como dias sem expediente.

**Na configuração**, `Escritorio:DiasSemExpediente`, ao lado de `Escritorio:FusoHorario`: uma lista de textos, cada um
num destes formatos:

| Formato | Significado | Exemplo |
|---|---|---|
| `MM-DD` | O mesmo dia todo ano | `12-24`, `12-31` |
| `AAAA-MM-DD` | Um dia | `2027-01-25` (feriado municipal de um ano) |
| `AAAA-MM-DD/AAAA-MM-DD` | Os dias do intervalo, com as duas pontas | `2026-12-20/2027-01-06` (recesso) |

- **Entrada inválida** (formato errado, data impossível, intervalo invertido): a aplicação não sobe, com uma mensagem
  que cita a entrada. Um erro de digitação nunca vira dia útil em silêncio.
- **Lista vazia ou ausente:** valem só os do código.
- **Hoje (decisão de 18/12):** o `appsettings.json` traz a chave com a lista vazia. Cidade, estado e recesso do
  escritório ainda não foram informados; quando forem, entram só por configuração, sem mudar código.

**Como preencher.** No `appsettings.json` (ou num `appsettings.Production.json`), dentro de `"Escritorio"`:

```json
"Escritorio": {
  "FusoHorario": "America/Sao_Paulo",
  "DiasSemExpediente": [ "12-24", "12-31", "2027-01-25", "2026-12-20/2027-01-06" ]
}
```

Ou por variáveis de ambiente, uma por entrada, numeradas a partir de zero (o padrão do ASP.NET para listas):
`Escritorio__DiasSemExpediente__0=12-24`, `Escritorio__DiasSemExpediente__1=12-31`, e assim por diante. A lista é lida
na subida: mudou, reinicia a aplicação. Uma entrada que repete um feriado do código ou outra entrada não faz mal.

## 4. Dados

Tabela nova `lembretes_vistos`. Não é `Entidade`: não tem `Id`, carimbos nem exclusão lógica, e por isso o interceptor
de auditoria não a registra, como `RegistroAcesso`. Marcar como visto não é fato que a auditoria precise guardar.

| Coluna | Tipo | Regra |
|---|---|---|
| `usuario_id` | uuid | Obrigatório; FK para `usuarios`, `ON DELETE RESTRICT` |
| `dia` | date | Obrigatório; o "hoje" do escritório quando foi visto |
| `atividade_id` | uuid | Obrigatório; FK para `atividades`, `ON DELETE RESTRICT` |
| `data_entrega` | date | Obrigatório; a data de entrega quando foi visto |
| `ordem_situacao` | integer | Obrigatório; a ordem da última mudança de situação quando foi visto |
| `visto_em` | timestamptz | Obrigatório |

- **Chave primária:** (`usuario_id`, `dia`, `atividade_id`, `data_entrega`, `ordem_situacao`). Ela também serve à
  consulta, que filtra por usuário e dia.
- **Gravação:** SQL direto com `ExecuteSqlAsync`, como `AcessoInicialDePerfil`: `INSERT … ON CONFLICT DO NOTHING`. Duas
  abas marcando ao mesmo tempo não dão erro.
- **Limpeza:** na mesma gravação, as linhas do próprio usuário com `dia` anterior a hoje são apagadas.

## 5. Casos de uso

Todos recusam quem não é da equipe (`EhInterno` falso) com `AcessoNegado`. Nenhum implementa `IConsultaAuditavel`:
mostram só atividades que o ator já pode ver, e o contador roda a cada troca de tela (mesmo tratamento do contador de
pendências do usuário). Abrir a ficha continua auditado como hoje.

| Requisição | Retorno | O que faz |
|---|---|---|
| `ListarMeusLembretes()` | `Resultado<LembretesDoDia>` | `Dia` (o hoje usado), `Total`, `Novos` e os lembretes: atividade (id, título), nome do cliente, data de entrega, ordem da situação, tipo, dias de atraso, razão e se é novo |
| `ContarMeusLembretesNovos()` | `Resultado<int>` | Só o número de novos, sem títulos. Usa a mesma consulta da lista, só contada: os dois números nunca divergem |
| `MarcarLembretesVistos(Dia, Lembretes)` | `Resultado` | `Lembretes`: pares (atividade, data de entrega) da lista mostrada. Se `Dia` não é o hoje do escritório, nada é marcado (a lista era de outro dia). Cada par só é marcado se confere com um lembrete atual do ator, com a ordem da situação lida agora; o resto é ignorado, sem erro e sem auditoria |
| `MarcarLembreteDaAtividadeVisto(AtividadeId)` | `Resultado` | Usado pela ficha: marca o lembrete de hoje do ator para essa atividade, se houver; senão não faz nada |

**Ordem da lista:** vencidas (da mais atrasada para a menos), depois as de hoje, depois as de véspera (pela data de
entrega); dentro de cada grupo, pelo título.

**Porta:** `ILembretesDePrazo`, na Infrastructure, faz a consulta e as gravações. A Application calcula `hoje` e
`limite` e os passa à porta, como `ListarAtividades` faz com `hoje`. A consulta usa as regras da seção 3.1 traduzidas
pelo EF; `atividades.data_entrega` e `atividades.status` já têm índice.

## 6. Telas

### 6.1 Serviço do contador (Web)

Um serviço com escopo do circuito (`ContadorDeLembretes`, em `Web/Infra`) é o único que consulta
`ContarMeusLembretesNovos`. O layout assina o aviso de mudança e só mostra o número que o serviço guarda.

- **Só consulta com ator interno conhecido.** Para o cliente do portal e enquanto o ator não é conhecido, não manda
  nada; a navegação do cliente não gera consulta nem evento de acesso negado.
- **Quando consulta:** ao montar o layout, quando o caminho muda (só a consulta do endereço mudar não conta), e quando
  uma tela avisa que marcou algo.
- **Vale a resposta do pedido mais recente.** Uma resposta atrasada de um pedido anterior é descartada.
- **Falha ou `AcessoNegado`:** o contador some (não mostra "0") e não há nova tentativa até a próxima troca de
  caminho. Com `AcessoNegado`, o serviço para de consultar.
- **Pré-renderização:** o serviço não consulta na pré-renderização; o contador aparece na primeira renderização
  interativa. Assim não há número que pisca.

### 6.2 Menu

- **Menu lateral** (desktop, e o menu completo do "Mais" no tablet e no mobile): item novo "Notificações", com o ícone
  "sino", no grupo "Dia a dia", logo depois de "Início", levando a `/notificacoes`. Com novos, o item leva a pílula de
  contador ("3"; acima de 99, "99+").
- **Trilho do tablet e barra inferior do mobile:** sem item novo. O selo de contador fica sobre o ícone do "Início",
  onde está o quadro de notificações.
- **Leitor de tela:** o número da pílula e do selo leva `aria-hidden="true"`; ao lado, um texto `aj-so-leitor` diz
  ", 3 notificações novas". O nome acessível fica "Notificações, 3 notificações novas" e "Início, 3 notificações novas".
- **Rotas:** `notificacoes` entra em `MenuDaProducao` e `MenuDaDiretoria` e fica fora de `TrilhoDaEquipe` e de
  `BarraDaEquipe`; o "Mais" acende nessa tela, como nas outras que só estão no menu. `RotasDoCliente` é lista de
  permissão: o cliente em `/notificacoes` cai em "não encontrada" sem mudança.

### 6.3 Página `/notificacoes`

- **Cabeçalho:** "Notificações", com o subtítulo "5 lembretes · 2 novos" (ou "Nenhum lembrete"; com lembretes e nenhum novo, "3 lembretes · nenhum novo").
- **Três grupos**, cada um com um `h2`: "Vencidas", "Vencem hoje", "Próximos prazos". O grupo vazio não aparece.
- **Desktop:** uma tabela por grupo, com as colunas Atividade (o título é o link para
  `/atividades/{id}?de=notificacoes`, cujo "voltar" traz de volta a esta página), Cliente,
  Entrega, Prazo (o texto do tipo; em vencida, com a classe de data atrasada) e Razão. A marca "Novo" vai na célula
  do título.
- **Tablet e mobile:** dentro do mesmo painel de cada grupo, uma lista de linhas (`aj-linhas` / `aj-linha--link`, como o
  quadro do Início), com o título e a marca "Novo", o texto do tipo e, embaixo, cliente, data e razão. (Ajuste da
  implementação: a primeira versão desta spec previa cartões; a linha no painel mantém os três grupos com o seu `h2`.)
- **"Marcar todos como vistos":** botão secundário no cabeçalho, só quando há novos. Depois de marcar, aparece um
  `Aviso` de sucesso com `role="status"` ("Os lembretes foram marcados como vistos."), o botão some e o foco vai ao
  título da página (`h1`).
- **Vazio:** "Nenhum prazo vencido, para hoje ou para o próximo dia útil."
- **Carregando e erro:** "Carregando…"; erro num `Aviso` no lugar da lista. Erro não é "nenhum lembrete".
- **Sem paginação:** a lista é de uma pessoa e só tem vencidos, de hoje e da véspera.

### 6.4 Tela inicial da equipe

O Início da equipe já é feito de blocos empilhados em `Components/Inicio/` (`QuadrosDeAtividades` da #12 e
`AudienciasDaSemana` da #13); os cartões antigos já saíram. O quadro desta issue é mais um bloco,
`Components/Inicio/QuadroDeNotificacoes.razor`, no mesmo contrato dos outros:

- parâmetros `Ator` (o `UsuarioAutenticado` que a tela inicial leu) e `AoPerderAcesso` (`EventCallback`, chamado no
  `AcessoNegado`: a tela inteira se encerra);
- faz a própria consulta e cuida dos próprios estados; a falha da consulta aparece no próprio bloco com
  `EstadoDaLista` e "Tentar de novo";
- na `Home.razor`, fica num `ErrorBoundary` com o `Aviso` de erro e "Tentar de novo" ("Não foi possível carregar as
  notificações."), **antes** dos outros dois blocos;
- entra em `Migradas` de `TelasNoDesignSystemTests`.

O que o bloco mostra:

- **Título:** `h2` "Notificações", com "Ver todas (N)" à direita, levando a `/notificacoes`.
- **Conteúdo:** os até 5 primeiros lembretes, na ordem da seção 5, numa lista compacta (título com link para
  `/atividades/{id}?de=inicio`, marca "Novo", texto do tipo, cliente). O mesmo formato em todas as visões.
- **"Marcar todos como vistos":** só quando há novos e todos os novos estão entre os 5 mostrados. Depois de marcar,
  `Aviso` com `role="status"` e o foco no `h2` do quadro.
- **Vazio:** o mesmo texto da página, sem "Ver todas".
- **Depois de marcar**, o quadro avisa o serviço do contador.

### 6.5 Ficha da atividade

Ao carregar com sucesso, na fase interativa (não na pré-renderização), a ficha manda
`MarcarLembreteDaAtividadeVisto(id)` e avisa o serviço do contador. Uma falha nessa marcação não aparece para o
usuário e não atrapalha a ficha.

`OrigemDaAtividade` ganha duas origens, ao lado de `produtores` e `calendario`: `notificacoes` (voltar a
`/notificacoes`, "Notificações") e `inicio` (voltar a `/`, "Início"), sem outros parâmetros. Como as outras, a origem
segue para editar, responsáveis, devolver e reabrir e volta à ficha.

## 7. Design system

`tokens.css` e `componentes.css` são cópias do artifact do design system e não se editam à mão; o `app.css` não aceita
regra nova (`AppCssTests`). As peças novas entram primeiro no artifact, numa seção própria do `components/bundle.css`
("---------- Notificações (dez/2026) ----------", com o cabeçalho de duas linhas das seções de dezembro), e depois só
essa seção é copiada para o `componentes.css`. Nada provisório entra no `app.css`.

**Peças novas (pré-requisito, entram primeiro no artifact):**

| Peça | Onde | Observação |
|---|---|---|
| Ícone `sino` | `Icone.razor` e grupo Ícones do design system | Traço da grade de 24px, como os demais |
| Pílula de contador | Dentro de `.aj-menu__item` | Alinhada à direita do item; contraste sobre o verde do menu, normal e ativo |
| Selo sobre o ícone | `.aj-trilho__item` e `.aj-nav-inferior__item` | O trilho não tem `<span>` em volta do ícone: a marcação muda (o ícone ganha um invólucro, como na barra inferior), e o design system define esse invólucro |
| Marca "Novo" | Linha de tabela, linha da lista e quadro | Pequena, ao lado do título; não depende só da cor. Publicadas como `aj-menu__contador`, `aj-selo` (com o invólucro `aj-trilho__icone`) e `aj-marca-novo` |

O quadro compacto do Início não pede classe nova: é um `aj-painel` com `aj-painel__cabecalho` e a lista em `aj-linhas`
/ `aj-linha`, como o bloco da semana da #13.

**Reaproveitadas:** `aj-painel` (e `aj-painel__cabecalho`), `aj-linhas`, `aj-tabela` com `aj-tabela__data--atrasada`,
`aj-so-leitor`, `aj-botao--secundario`, `Aviso`, `CabecalhoDePagina`.

## 8. Testes

**Domínio (unitários)**

- `DiasUteis`: os feriados fixos; Sexta-feira Santa, Carnaval e Corpus Christi de anos conhecidos (Páscoa de 2026:
  5/4; de 2027: 28/3); o próximo dia útil a partir de sexta, sábado, véspera de feriado e feriado emendado ao fim de
  semana; os três formatos da configuração; entradas inválidas recusadas com a entrada na mensagem.
- Tipo do lembrete: cada linha da tabela da seção 3.2 e os três exemplos; os textos "Venceu ontem", "Venceu há N
  dias", "Vence hoje", "Vence amanhã" (inclusive de sexta para sábado), "Vence no sábado, 19/12" (de quinta, com a sexta
  sem expediente), "Vence no domingo, 20/12" e "Vence na segunda-feira, 21/12".
- "Aguarda partes" e "aguarda revisão": um teste que percorre todos os valores de `StatusAtividade` e confere a
  pertinência a cada conjunto (inclusive Suspensa e Cancelada, fora de tudo).

**Integração (PostgreSQL real)**

- Quem recebe, linha por linha da seção 3.3: Criada com e sem data; responsável com parte concluída não recebe; um
  responsável pendente ativo e outro inativo; todos os pendentes inativos repassa à Diretoria; revisor só em Feita e
  Corrigida; revisor inativo e revisor rebaixado repassam; a mesma pessoa por dois caminhos recebe um só; Produção
  nunca vê atividade em que não é responsável; excluída, concluída, suspensa e cancelada não geram.
- Virada do dia no fuso: com o relógio de teste em UTC, 23h30 e 00h30 do escritório dão "hoje" diferentes, e os
  tipos mudam de acordo.
- Visto: marcar e listar; volta como novo no dia seguinte; prazo trocado volta como novo; devolvida para correção no
  mesmo dia volta como nova; marcar duas vezes não dá erro; a limpeza apaga só os dias anteriores do próprio usuário;
  `MarcarLembretesVistos` com atividade alheia, com data de entrega que não confere ou com `Dia` de outro dia ignora
  sem erro e sem registro de auditoria.
- A contagem é igual ao `Novos` da lista, em cenários com novos e vistos misturados.
- Ordem da lista: vencidas da mais atrasada para a menos, depois hoje, depois véspera; título dentro do grupo.
- Cliente do portal: as quatro requisições recusadas com `AcessoNegado`.

**Web e interativos (no padrão dos `*WebTests` e `*InterativoTests`)**

- Menu: item "Notificações" com a pílula; "99+" acima de 99; selo no "Início" do trilho e da barra inferior; nome
  acessível com o texto do leitor; sem contador quando a consulta falha.
- O "Mais" acende em `/notificacoes`; o cliente em `/notificacoes` cai em "não encontrada".
- A navegação do cliente não gera consulta do contador nem evento de acesso negado.
- Página: os três grupos com `h2`, uma tabela por grupo no desktop, vazio, erro; "Marcar todos" zera o contador sem
  recarregar, mostra o aviso e leva o foco ao `h1`.
- Início: o quadro no topo, com no máximo 5; "Ver todas (N)"; "Marcar todos" só quando todos os novos estão à vista;
  foco no `h2` depois de marcar; erro no quadro não derruba os outros blocos; o Início do cliente sem o quadro.
- Ficha: abrir a ficha baixa o contador; a pré-renderização não marca; aberta com `?de=notificacoes` ou `?de=inicio`,
  o "voltar" leva de volta.

## 9. Consequências registradas

- **Reaberta e Para correção sem prazo novo nascem vencidas.** Se a data de entrega antiga já passou, o lembrete sai
  como `Vencida` no mesmo instante. A #7 já avisa isso ao retomar e reativar.
- **Os números da #12 e da #11 divergem por definição.** O quadro "Atividades atrasadas" da #12 conta as atividades vencidas
  do escopo; o contador da #11 conta lembretes novos de uma pessoa (sem os vistos e sem as que estão com outra
  pessoa).
- **Vencidas não têm teto.** Uma atividade esquecida gera lembrete todo dia. A saída prevista é Suspender ou Cancelar
  (#7), que tiram a atividade de "em aberto".
- **Feriados da configuração valem para o escritório inteiro.** Não há feriado por pessoa ou por área.

## 10. Relação com outras issues do épico

Todas já estão na `main` (`a8a6410`); esta é a última issue do épico. O que esta issue precisa preservar:

- **#7 (situações).** `EmAndamento`, `SituacoesDaAtividade` (`EmAberto`, `NaoEncerradas`), Suspensa e Cancelada.
- **#12 (quadros do Início).** "Prazo hoje" (`Atividade.VenceHoje`) e o bloco `QuadrosDeAtividades`. O quadro "Atividades
  atrasadas" da #12 e o contador desta issue contam coisas diferentes (seção 9).
- **#13 (quadro da semana).** O bloco `AudienciasDaSemana` e o contrato dos blocos do Início (seção 6.4).
- **#6 (calendário de atividades).** Os três `@onclick="CalendarioGuardado.Limpar"` dos links "Atividades" do
  `MainLayout.razor` (menu, trilho e barra inferior) e a origem `calendario` de `OrigemDaAtividade`. O item novo entra
  depois de "Início", sem tocar nesses links.
- **#15 (Minha senha em diálogo).** As marcas do `MainLayout` para o diálogo (`_senhaAberta`, `_aguardandoAVoltaDaSenha`)
  e a lógica de `AoNavegar`. A reconsulta do contador entra em `AoNavegar` só quando o caminho muda, sem mexer no que
  ela decide sobre o menu e o diálogo.
- **#10 (responsáveis na ficha).** O quadro de responsáveis editável e `Travada` em `AtividadeFicha.razor`; a marcação
  do visto fica só na carga.
- **#8 e #9.** Estendem `ICalendarioDoEscritorio`; esta issue não mexe nele.

## 11. Emendas às specs anteriores

- **`2026-10-06-modelagem-dominio-design.md`, fora do escopo:** onde diz "notificações por e-mail ou mensagem",
  acrescentar: "Os lembretes de prazo dentro do sistema existem desde a issue #11
  (`2026-12-14-notificacoes-de-prazo-design.md`); o aviso por e-mail ou mensagem continua fora."
- **`2026-10-10-migracao-para-o-design-system-design.md`, seção 7.1, linha do Início:** acrescentar "Emenda de
  2026-12-14 (#11): a tela inicial da equipe ganha no topo o quadro de notificações (`Inicio/QuadroDeNotificacoes`)."
- **A mesma spec, seção 4.3 (layout):** acrescentar "Emenda de 2026-12-14 (#11): o menu da equipe ganha
  'Notificações', depois de 'Início', com a pílula de contador; no trilho e na barra inferior, o contador vai num selo
  sobre o ícone do 'Início', e o ícone do trilho passa a ter invólucro, como o da barra inferior."
