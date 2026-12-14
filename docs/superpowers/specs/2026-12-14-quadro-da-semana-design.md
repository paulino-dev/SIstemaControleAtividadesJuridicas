# Tela inicial: quadro de audiências e reuniões da semana

Data: 2026-12-14
Estado: rascunho, com as respostas do dono do produto às cinco perguntas do brainstorming; aguarda revisão
Origem: issue #13 ("Tela inicial: quadro de audiências e reuniões da semana"), do épico #5; pedido do Jonas em
17/11/2026 (`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 9)
Depende de: a porta `ICalendarioDoEscritorio` com `ParaLocal` e `InicioDoDiaEmUtc`, que a #9 acrescenta (commit
`d8179d8` no branch da #9). Se a #9 não estiver na `main` quando esta for implementada, o branch desta parte do da #9
ou traz aquele commit (seção 5).

## 1. Objetivo

O pedido do Jonas:

> Ainda na tela inicial, adicionar quadro resumo com atalhos que direcionam direto para as audiências e reuniões da
> semana.
>
> OBS: A imagem acima é só um exemplo.

O print que veio com o pedido (`09-inicio-quadro-de-audiencias.png`) é do sistema que o escritório usa hoje. Ele
mostra um quadro "Audiências/Fóruns de Conciliações/Perícias" com abas, uma tabela "Situação × Quantidade" ("Audiências
Futuras", "Audiências Futuras de Conciliação") em que cada número é um link, e embaixo "Próxima audiência: quarta-feira,
02/12/2026 - 10:30".

Hoje a tela inicial da equipe tem o cartão-atalho "Agenda da semana", que é só um link para `/agenda`: não conta nada
e não filtra nada. A ideia é que quem entra no sistema veja logo quantas audiências e reuniões ainda tem na semana e
quando é a próxima audiência, e chegue a elas com um clique.

### Critérios de sucesso

- A Diretoria e a Produção veem, na tela inicial, quantas audiências e quantas reuniões ainda vão acontecer nesta
  semana (de agora até domingo).
- Cada número leva à Agenda, na semana corrente, já filtrada por aquele tipo.
- A próxima audiência (desta semana ou de depois) aparece com dia da semana, data, hora e processo, e leva à ficha do
  evento.
- Os números contam o mesmo alcance que a Agenda mostra à pessoa: a Diretoria, o escritório todo; a Produção, os eventos
  em que participa ou que criou.

### Fora do escopo

- "Fóruns de Conciliações" e "Perícias" do print. Não viram tipos novos de evento nem abas (resposta 4).
- Os tipos "Prazo" e "Outro". Prazos são assunto das #11 e #12.
- Lista dos eventos da semana na tela inicial. O quadro só conta; a lista é a Agenda (resposta 1).
- Mudar o filtro de participante da Agenda. Ele continua só na tela, como hoje.
- Desenho novo no canvas (resposta 5).

## 2. Decisões

| Ponto | Decisão | Quem decidiu |
|---|---|---|
| Conteúdo do quadro | Quantidade de audiências e de reuniões da semana, cada uma com atalho para a Agenda filtrada pelo tipo, mais a próxima audiência com data, hora e processo | Dono do produto (resposta 1) |
| O que é "da semana" | De segunda a domingo da semana corrente, no fuso do escritório, contando só o que ainda vai acontecer a partir de agora | Dono do produto (resposta 2) |
| Alcance | O mesmo da Agenda: a Diretoria vê todos os eventos; a Produção, os em que participa ou que criou | Dono do produto (resposta 3) |
| Fóruns e Perícias | Ficam de fora | Dono do produto (resposta 4) |
| Desenho | Construir com as peças que já existem no design system, sem desenhar antes. Se precisar de classe nova, ela vira pré-requisito do design system, registrado nesta spec | Dono do produto (resposta 5) |
| Layout da tela inicial | Notificações (#11) no topo, depois os quadros-resumo (#12), depois este quadro. Os dois cartões antigos saem | Coordenação do épico |
| Datas e horas no servidor | Pela porta `ICalendarioDoEscritorio` (com `ParaLocal` e `InicioDoDiaEmUtc` da #9) | Coordenação do épico |

### Abordagens consideradas

1. **A tela inicial chama `ListarEventos` duas vezes e conta na Web.** Não exige consulta nova, mas traz para a tela
   todos os eventos da semana (com participantes e nomes) só para contar dois tipos. A próxima audiência pode estar
   além da semana, o que pede uma terceira chamada com janela arbitrária (o limite é de 92 dias). Cada chamada gera um
   registro de auditoria. Descartada.
2. **Consulta nova na Application que devolve os números e a próxima audiência** (escolhida). Uma ida ao servidor, a
   regra de "semana" e de "a partir de agora" fica num lugar só, testável sem tela, e o alcance reaproveita a regra de
   `ListarEventos`.
3. **Mostrar a lista dos eventos da semana em vez de números.** O dono do produto preferiu os números (resposta 1).

## 3. O quadro

### 3.1 Regras

- **Agora:** `IRelogio.AgoraUtc`.
- **Semana corrente:** a segunda-feira da semana de `ICalendarioDoEscritorio.Hoje` até o domingo, inclusive. O fim é
  `InicioDoDiaEmUtc(segunda + 7)`. A conta da segunda-feira é a mesma de `RotulosDeAgenda.SegundaDe`: domingo pertence
  à semana que começou seis dias antes.
- **Conta na semana:** o evento do tipo (Audiência ou Reunião) cujo início é igual ou posterior a agora e anterior ao
  fim da semana. Evento que já começou não conta, mesmo que ainda esteja em andamento (decisão minha, seção 11).
- **Próxima audiência:** o evento do tipo Audiência com o menor início igual ou posterior a agora, sem limite de data
  (só o limite de anos dos eventos). No empate de início, o de menor Id, como a ordem da Agenda. Pode ser da semana que
  vem ou de depois. Sem nenhuma, não há próxima.
- **Alcance:** o da Agenda (`ListarEventos`). Diretoria: todos. Produção: os eventos que criou ou em que participa. O
  cliente (portal) não chega a esta consulta.
- **Excluídos:** eventos e participantes excluídos logicamente não contam, pelos filtros globais de sempre.

### 3.2 Coerência com a Agenda

O atalho abre a Agenda na semana corrente, filtrada pelo tipo. A Agenda mostra a semana inteira, inclusive o que já
passou. Por isso, de terça em diante, a Agenda pode mostrar mais eventos do que o número do quadro. O texto de apoio do
quadro diz que a conta é "de agora até domingo" (seção 6). O alcance é o mesmo: para a Diretoria, a Agenda abre com
"Participante: Todos", como o quadro conta.

## 4. Domínio

Nada muda no domínio. `TipoEvento` continua com Audiência, Reunião, Prazo e Outro.

## 5. Aplicação e persistência

### Consulta nova: `ObterQuadroDaSemana`

Em `src/AtividadesJuridicas.Application/Agenda/`. Os nomes são sugestão; o plano pode ajustá-los.

```csharp
public sealed record ObterQuadroDaSemana()
    : IRequisicao<Resultado<QuadroDaSemana>>, IConsultaAuditavel
{
    public string TipoRecurso => "Evento";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;
}

/// <summary>Segunda: o primeiro dia da semana contada, para a tela escrever o período.</summary>
public sealed record QuadroDaSemana(DateOnly Segunda, int Audiencias, int Reunioes, ProximaAudiencia? ProximaAudiencia);

/// <summary>ProcessoTitulo é nulo quando o evento não tem processo.</summary>
public sealed record ProximaAudiencia(Guid Id, string Titulo, DateTime InicioEm, string? ProcessoTitulo);
```

- Sem ator: `TipoErro.AcessoNegado`, como `ListarEventos`. A requisição não é aberta ao cliente
  (`IRequisicaoAbertaAoCliente`), então o cliente é recusado pelo pipeline, como nas demais consultas da Agenda.
- `VisivelPara` = `null` para a Diretoria e o Id do ator para os demais, a mesma regra de `ListarEventos`. Convém que
  as duas consultas usem uma expressão só para isso.
- O manipulador recebe `ICalendarioDoEscritorio` e `IRelogio`. Usa `Hoje` para achar a segunda, `InicioDoDiaEmUtc`
  para o fim da semana e `AgoraUtc` para o começo da contagem.

### Repositório (`IEventoRepositorio`, `EventoRepositorio`)

Dois métodos novos (nomes sugeridos):

- `ContarPorTipoAsync(DateTime deUtc, DateTime ateUtc, Guid? visivelPara, CancellationToken ct)`: quantos eventos de
  cada tipo começam em `[deUtc, ateUtc)`. A contagem é pelo início, então não precisa da janela ampliada nem do
  refinamento em memória de `ListarAsync`: um `GroupBy` por tipo no banco basta, com o índice de `inicio_em`.
- `ProximoAsync(TipoEvento tipo, DateTime aPartirDeUtc, Guid? visivelPara, CancellationToken ct)`: o primeiro evento
  do tipo com início igual ou posterior a `aPartirDeUtc`, ordenado por início e Id, com o título do processo. Processo
  excluído logicamente continua identificado pelo título (`IgnoreQueryFilters`, como em `ListarAsync`).

O filtro de visibilidade é o mesmo de `ListarAsync` (`CriadorId == visivelPara` ou participante). Sem migration.

### Dependência da #9

A #9 acrescenta `ParaLocal(DateTime utc)` e `InicioDoDiaEmUtc(DateOnly dia)` a `ICalendarioDoEscritorio` (e
`ConversaoDeFuso`, que a `FusoDoEscritorio` da Web passa a usar), no commit `d8179d8`. Esta issue usa
`InicioDoDiaEmUtc`. Se a #9 ainda não estiver na `main`, o branch desta parte do da #9 ou traz o commit. Não se cria uma
segunda versão desses métodos, para não haver conflito com a #9.

## 6. Tela inicial

### Disposição

Para a equipe (Diretoria e Produção), de cima para baixo:

1. Cabeçalho com a saudação, como hoje.
2. Notificações (#11), quando existirem.
3. Quadros-resumo de atividades (#12), quando existirem. Enquanto a #12 não entra, fica o cartão "Minhas atividades".
4. **Quadro desta issue.**

O cartão "Agenda da semana" sai: este quadro o substitui. O início do cliente não muda.

As três issues mexem em `Home.razor`. Para reduzir conflitos, o quadro fica num componente próprio,
`Components/Inicio/QuadroDaSemana.razor`, que faz a própria consulta e cuida dos próprios estados. A `Home.razor` só o
inclui, para quem não é cliente, na posição 4. A primeira das três issues a entrar monta a tela em seções empilhadas;
as outras encaixam o seu componente.

### O quadro

```
┌──────────────────────────────────────────────────────────────┐
│ Audiências e reuniões da semana                Abrir agenda  │
│ De agora até domingo, 20/12/2026                             │
│ ──────────────────────────────────────────────────────────── │
│ Audiências                                                 3 │
│ ──────────────────────────────────────────────────────────── │
│ Reuniões                                                   1 │
│ ──────────────────────────────────────────────────────────── │
│ Próxima audiência                                            │
│ quarta-feira, 16/12/2026 às 10:30                            │
│ Ação de cobrança — Fulano x Banco                            │
└──────────────────────────────────────────────────────────────┘
```

- **Título:** "Audiências e reuniões da semana" (`h2`).
- **Link "Abrir agenda":** à direita do título, para `/agenda?visao=semana`.
- **Texto de apoio:** "De agora até domingo, {dd/MM/yyyy}", com o domingo da semana (`Segunda + 6`).
- **Linha "Audiências":** um link com o rótulo à esquerda e o número à direita, para
  `/agenda?visao=semana&tipo=audiencia`. O nome acessível é o texto visível ("Audiências 3").
- **Linha "Reuniões":** igual, para `/agenda?visao=semana&tipo=reuniao`.
- Linha com zero continua aparecendo, com o número 0, e continua sendo link.
- **Próxima audiência:** um link com "Próxima audiência" como título e duas linhas de apoio: a data e a hora
  ("quarta-feira, 16/12/2026 às 10:30", no fuso do escritório, com `RotulosDeAgenda.Dia` e a hora `HH:mm`); e o título
  do processo, ou o título do evento quando ele não tem processo. Leva à ficha do evento,
  `/agenda/{id}?visao=semana&data={data da audiência}`. Assim o "Voltar" da ficha cai na Agenda, na semana da
  audiência.
- **Sem próxima audiência:** no lugar do link, o texto "Nenhuma audiência marcada", sem link.
- **Carregando:** "Carregando…" (`aj-subtitulo`, `role="status"`) dentro do painel, como nas demais telas.
- **Falha da consulta:** um `Aviso` de erro dentro da seção ("Não foi possível consultar a agenda da semana.", ou a
  mensagem que vier no resultado). O resto da tela inicial continua, como já acontece com os totais do portal do
  cliente. Acesso negado mostra o aviso "Seu acesso foi encerrado. Entre novamente.", também só na seção.
- **Visões:** a mesma marcação nas três larguras. No desktop o painel tem até 680px; no tablet e no mobile, a largura
  toda.

### Design system

Monta-se só com classes que já existem:

- `aj-painel aj-painel--medio` para o quadro; `aj-painel__cabecalho` para o título e o link "Abrir agenda";
  `aj-ajuda` para o texto de apoio;
- `aj-linhas` com `a.aj-linha.aj-linha--link` para cada linha; `aj-linha__texto`, `aj-linha__titulo` e `aj-ajuda` para
  o rótulo e as linhas de apoio; `aj-linha__lado` para o número;
- `Aviso` e `aj-subtitulo` para a falha e a carga.

Nenhuma classe nova; `tokens.css` e `componentes.css` não mudam. Se o plano ou a revisão concluírem que falta alguma
coisa (por exemplo, um estado de passagem do mouse em `aj-linha--link`), ela vira pré-requisito: primeiro entra no
artifact do design system, depois os dois arquivos são regenerados. Eles não se editam à mão.

## 7. Agenda: o tipo no endereço

Hoje a Agenda lê só `?visao` e `?data`, e os filtros (Tipo e Participante) ficam no estado da tela (plano da fase 9F,
"Os filtros ficam no estado da página, não no endereço"). Para o atalho funcionar, o Tipo passa a fazer parte do
endereço. O Participante continua como está.

- **Parâmetro:** `tipo`, com os valores `audiencia`, `reuniao`, `prazo` e `outro` (um mapeamento só, nos dois
  sentidos, ao lado da leitura de `visao`). Ausente, vazio ou desconhecido vale como "Todos", sem erro, como a visão
  desconhecida.
- **Entrada:** a Agenda aberta com `?tipo=…` mostra o campo Tipo com aquele valor (na barra do desktop e no painel do
  tablet e do mobile) e consulta com ele.
- **Navegação de período:** setas, "Hoje", visões, faixa de dias, grade do mês e "+N" mantêm o tipo no endereço. Na
  prática, o tipo entra no mesmo objeto que gera o endereço da Agenda (hoje `PeriodoDaAgenda.Consulta` e `Endereco`),
  e todos os links que a Agenda gera (cartões de evento, "Novo evento") o levam.
- **Filtrar:** se o Tipo escolhido mudou, a tela navega para o endereço com o tipo novo (mesmo período), e a consulta
  acontece pela troca de endereço, como na troca de período. Se só o Participante mudou, a tela consulta como hoje,
  sem navegar. "Limpar" continua só voltando os campos a "Todos". Fechar o painel sem filtrar continua devolvendo aos
  campos o filtro aplicado, e o tipo aplicado é o do endereço.
- **Uma consulta por pedido:** navegar para o mesmo intervalo, tipo e participante não consulta de novo (a regra de
  hoje, com o tipo vindo do endereço).
- **Ficha e formulário do evento:** a origem que eles recebem e repassam (`ConsultaDeOrigem`) passa a aceitar também o
  `tipo`. O "Voltar" da ficha, o "Editar" e a volta da edição para a ficha levam o tipo. Depois de salvar um evento
  **novo**, a volta para a Agenda vai **sem** o tipo: o evento novo pode ser de outro tipo e precisa aparecer, que é o
  motivo de hoje a volta ir para a data do evento.
- **Participante:** continua só na tela. Ao navegar por causa do tipo, o participante aplicado continua valendo, como
  já continua na troca de período.

## 8. Auditoria

`ObterQuadroDaSemana` registra `Listou` de `Evento`, sem detalhe. Cada abertura da tela inicial da equipe gera um
registro, como o início do cliente já gera com `ListarMeuAndamento` e como a #12 gera com os quadros dela. A Agenda
aberta pelo atalho registra o `ListarEventos` de sempre, agora com o `Tipo` no detalhe.

## 9. Emendas às specs e planos anteriores

- `2026-10-10-migracao-para-o-design-system-design.md`, seção 7.1 (Início): registrar que o cartão "Agenda da semana"
  da equipe deu lugar ao quadro da semana (#13).
- `2026-10-15-fase-9f-agenda.md`: anotar, junto da frase sobre os filtros fora do endereço, que desde a #13 o Tipo está
  no endereço (`?tipo=`) e o Participante continua no estado da página.

## 10. Testes

### Aplicação (unitários, com relógio e calendário falsos)

- A segunda e o fim da semana pelo `Hoje` do calendário, inclusive num domingo (a semana que começou seis dias antes).
- Sem ator: acesso negado.
- A Diretoria consulta sem `VisivelPara`; a Produção, com o próprio Id.
- O resultado monta `Segunda`, os dois números e a próxima audiência a partir do que o repositório devolve; tipos
  "Prazo" e "Outro" não entram nos números.

### Integração (PostgreSQL real)

- Conta audiência e reunião que começam a partir de agora até domingo; não conta a que começou antes de agora (inclusive
  uma em andamento), nem a da segunda seguinte, nem Prazo ou Outro, nem evento excluído.
- Os limites no fuso do escritório: um evento no domingo às 23:30 de lá conta; um na segunda seguinte às 00:30 de lá,
  não.
- A Produção conta os eventos em que participa e os que criou, e não os dos outros, com uma positiva no mesmo teste. A
  Diretoria conta todos.
- Próxima audiência: a da semana que vem quando não há mais nesta; nenhuma quando não há; o empate de início resolvido
  pelo Id; o título do processo, inclusive de processo excluído logicamente; reunião não vira próxima audiência.
- O registro de auditoria `Listou` de `Evento`.
- O cliente é recusado.

### Web (bUnit e testes de tela)

- Início da equipe: o quadro com título, texto de apoio, os dois números e os links `/agenda?visao=semana&tipo=audiencia`
  e `…&tipo=reuniao`; a próxima audiência com data, hora e processo, e o link para a ficha com a semana da audiência;
  o título do evento quando não há processo; "Nenhuma audiência marcada"; o zero; a falha com o aviso e o resto da
  tela intacto; o cartão "Agenda da semana" não aparece mais.
- Início do cliente: sem o quadro e sem a consulta.
- Agenda: `?tipo=audiencia` consulta com o tipo e marca o campo nas duas barras; tipo desconhecido vale "Todos"; setas,
  "Hoje" e visões mantêm o tipo no endereço; os cartões de evento levam o tipo na origem; "Filtrar" com outro tipo
  navega para o endereço novo e consulta uma vez só; "Filtrar" só com outro participante não navega; o participante
  aplicado sobrevive à troca de tipo.
- Ficha do evento: o "Voltar" e o "Editar" levam o tipo recebido; o formulário de evento novo volta à Agenda sem o
  tipo depois de salvar.

### Testes existentes

- `InicioWebTests.Inicio_da_equipe_tem_o_cabecalho_os_atalhos_e_a_barra_superior_da_tela` muda: o cartão "Agenda da
  semana" sai, o quadro entra.
- `AgendaWebTests` e `AgendaInterativaTests`: os testes do filtro continuam valendo; o que verificava que o filtro não
  ia ao endereço (se houver) passa a verificar o tipo no endereço e o participante fora dele.

## 11. Relação com outras issues do épico

- **#11 (notificações) e #12 (quadros-resumo).** As três mexem em `Home.razor` e em `InicioWebTests.cs`: há conflito de
  merge certo. Cada uma põe o seu bloco num componente próprio e a `Home` só os inclui, na ordem da seção 6. A primeira
  a entrar monta as seções empilhadas e tira o cartão que lhe cabe; as outras encaixam o seu componente. Convém que as
  três não entrem no mesmo lote sem combinar quem resolve o conflito.
- **#12.** A #12 cria classes novas para os quadros dela (`aj-quadros`, `aj-quadro`). Este quadro usa linhas num
  painel, com as classes que já existem (resposta 5). Se a revisão preferir que os dois quadros tenham a mesma cara, o
  caminho é reaproveitar as classes da #12 depois que elas estiverem no design system.
- **#6 (agenda de atividades).** Pode mexer em `Agenda.razor`, no filtro Tipo e em `PeriodoDaAgenda.cs`, os mesmos
  arquivos em que esta issue põe o `?tipo=`. Se a #6 entrar depois, ela deve reaproveitar o `tipo` no endereço; se
  entrar antes, esta issue se ajusta ao que ela tiver feito no filtro.
- **#9 (histórico de consultas do processo).** Esta issue depende dos métodos que a #9 acrescenta a
  `ICalendarioDoEscritorio` (seção 5).
- **#11.** Deixar "Prazo" fora deste quadro evita mostrar o mesmo assunto em dois lugares.

## 12. Decisões minhas, para conferir

- Evento que já começou não conta, mesmo em andamento ("a partir de agora" é pelo início). A alternativa seria contar
  os que ainda não terminaram.
- A próxima audiência não tem limite de data à frente.
- Na próxima audiência aparece o título do processo (como na Agenda), não o número CNJ; sem processo, o título do
  evento.
- O formato da data e hora: "quarta-feira, 16/12/2026 às 10:30".
- O link da próxima audiência leva à ficha com a origem na semana da audiência, e não à tela inicial: a ficha do evento
  só sabe voltar para a Agenda, e ensinar a ela outra origem seria mudança fora do pedido.
- O tipo vai para o endereço da Agenda e acompanha a navegação dentro dela, a ficha e a edição, mas não a volta depois
  de criar um evento novo.
- O quadro é um painel com linhas (classes que já existem), não ladrilhos como os da #12.
- O cliente não vê o quadro.
