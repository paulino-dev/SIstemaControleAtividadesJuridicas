# Tela inicial: audiências e reuniões da semana

Data: 2026-12-14
Estado: revisada ("aprovada com ajustes"); inclui as decisões do dono do produto de 14/12 (A a C), as da coordenação
(D a I) e os achados da revisão
Origem: issue #13 ("Tela inicial: quadro de audiências e reuniões da semana"), do épico #5; pedido do Jonas em
17/11/2026 (`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 9)
Depende de: a porta `ICalendarioDoEscritorio` com `ParaLocal` e `InicioDoDiaEmUtc`, que a #9 acrescenta (commit
`d8179d8`). **A #9 precisa estar na `main` antes desta ser implementada.**

Nesta spec, "bloco" é cada parte empilhada da tela inicial (notificações, resumo de atividades, este). A palavra
"quadro" fica para os quadros do canvas de telas.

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
qual é a próxima audiência, e chegue a elas com um clique.

### Critérios de sucesso

- A Diretoria e a Produção veem, na tela inicial, quantas audiências e quantas reuniões ainda vão começar nesta semana
  (de agora até o fim do domingo).
- Cada número leva à Agenda, naquela semana, já filtrada por aquele tipo, e a Agenda deixa claro que está filtrada.
- A próxima audiência (desta semana ou de depois) aparece com data, hora, título, processo, local e participantes, e
  leva à ficha do evento.
- Os números contam o mesmo alcance que a Agenda mostra à pessoa: a Diretoria, o escritório todo; a Produção, os eventos
  em que participa ou que criou.

### Fora do escopo

- "Fóruns de Conciliações" e "Perícias" do print. Não viram tipos novos de evento nem abas.
- Os tipos "Prazo" e "Outro" no bloco. Prazos são assunto das #11 e #12.
- Lista dos eventos da semana na tela inicial. O bloco só conta; a lista é a Agenda.
- Levar o filtro de participante da Agenda para o endereço. Ele continua só na tela, como hoje.
- Desenho novo no canvas.

## 2. Decisões

| Ponto | Decisão | Quem decidiu |
|---|---|---|
| Conteúdo | Quantidade de audiências e de reuniões da semana, cada uma com atalho para a Agenda filtrada pelo tipo, mais a próxima audiência | Dono do produto (brainstorming, resposta 1) |
| O que é "da semana" | De segunda a domingo da semana corrente, no fuso do escritório, contando só o que ainda vai começar | Dono do produto (resposta 2) |
| Quando sai da conta | O evento sai da contagem e da "Próxima audiência" quando começa. Início igual a agora conta; início no instante em que a semana acaba não conta | Dono do produto (14/12, A) |
| O que a próxima audiência mostra | Data, hora, processo, local (fórum e sala), quem participa e o título do evento | Dono do produto (14/12, B) |
| Auditoria | A consulta do bloco não é registrada (seção 8) | Dono do produto (14/12, C) |
| Alcance | O mesmo da Agenda. Para a Diretoria, o bloco diz "Todo o escritório" | Dono do produto (resposta 3) e coordenação (E) |
| Fóruns e Perícias | Ficam de fora | Dono do produto (resposta 4) |
| Desenho | Peças que já existem no design system, sem desenhar antes. Classe nova vira pré-requisito do design system | Dono do produto (resposta 5) |
| Processo excluído | Como na ficha do evento: o processo excluído logicamente não aparece (sem `IgnoreQueryFilters`) | Coordenação (D) |
| Agenda filtrada pelo atalho | O tipo aparece no subtítulo, na região anunciada do período e, no celular, na linha do mês | Coordenação (F) |
| "Novo evento" na Agenda filtrada | Já vem com o tipo do filtro escolhido | Coordenação (G) |
| Ladrilhos da #12 | Quando `aj-quadro` entrar no design system, este bloco converge para ele. É evolução, não pré-requisito | Coordenação (H) |
| Contrato dos blocos da tela inicial | Seção 6 | Coordenação (I) |
| Layout da tela inicial | Notificações (#11) no topo, depois o resumo de atividades (#12), depois este bloco | Coordenação do épico |

### Abordagens consideradas

1. **A tela inicial chama `ListarEventos` e conta na Web.** Não exige consulta nova, mas traz todos os eventos da semana
   só para contar dois tipos, e a próxima audiência pode estar além da semana, o que pede outra chamada com janela
   arbitrária (o limite é de 92 dias). Descartada.
2. **Consulta nova na Application que devolve os números e a próxima audiência** (escolhida). Uma ida ao servidor, a
   regra de "semana" e de "a partir de agora" fica num lugar só, testável sem tela, e o alcance reaproveita a regra de
   `ListarEventos`.
3. **Mostrar a lista dos eventos da semana em vez de números.** O dono do produto preferiu os números.

## 3. Regras

- **Agora:** `IRelogio.AgoraUtc`, lido **uma vez** por consulta. O dia de hoje sai desse mesmo instante,
  `DateOnly.FromDateTime(calendario.ParaLocal(agora))`, e não de `ICalendarioDoEscritorio.Hoje`, que leria o relógio
  de novo.
- **Semana corrente:** da segunda-feira da semana de hoje até o domingo, inclusive. A segunda vem de
  `AgendaOpcoes.SegundaDe` (seção 5), a mesma conta da Agenda: o domingo pertence à semana que começou seis dias antes.
  O fim é `calendario.InicioDoDiaEmUtc(segunda + 7)`.
- **Conta na semana:** o evento do tipo (Audiência ou Reunião) com início em `[agora, fim)`. A contagem é só pelo
  início:
  - evento que já começou não conta, mesmo que ainda esteja em andamento (decisão A);
  - evento de vários dias conta uma vez, na semana em que começa;
  - evento que começou na semana anterior e entra nesta não conta;
  - evento que começa no domingo às 23:00 e termina na segunda conta nesta semana.
- **Intervalo vazio:** se `agora` não for anterior a `fim` (não deve acontecer, mas a regra não depende disso), os
  números são zero, sem consulta.
- **Próxima audiência:** o evento do tipo Audiência com o menor início igual ou posterior a `agora`, sem limite à
  frente (só o de `AgendaOpcoes.PeriodoMaximoUtc`). No empate de início, o de menor Id, como a ordem da Agenda. Pode
  ser da semana que vem ou de depois.
- **Alcance:** o de `ListarEventos`. Diretoria: todos. Produção: os eventos que criou ou em que participa. Participação
  retirada não conta (o filtro global de exclusão vale para `EventoParticipante`). O cliente (portal) é barrado pelo
  portão, como nas demais consultas da Agenda.
- **Excluídos:** eventos excluídos logicamente não contam e não viram próxima audiência.

### Coerência com a Agenda

O atalho abre a Agenda na semana contada (`data` = a segunda que o servidor usou), filtrada pelo tipo. A Agenda mostra
a semana inteira, inclusive o que já passou. Por isso, de terça em diante, a Agenda pode mostrar mais eventos do que o
número do bloco; o texto de apoio do bloco diz que a conta é "de agora até domingo". O alcance é o mesmo: para a
Diretoria, a Agenda abre com "Participante: Todos", como o bloco conta.

## 4. Domínio

Nada muda no domínio.

## 5. Aplicação e persistência

### Consulta nova: `ObterResumoDaSemana`

Em `src/AtividadesJuridicas.Application/Agenda/ObterResumoDaSemana.cs`.

```csharp
public sealed record ObterResumoDaSemana() : IRequisicao<Resultado<ResumoDaSemana>>;

/// <summary>
/// Segunda: o primeiro dia da semana contada. Hoje: o dia de hoje no fuso do escritório, do mesmo instante da conta
/// (a tela usa os dois para o texto de apoio e para os atalhos).
/// </summary>
public sealed record ResumoDaSemana(
    DateOnly Segunda, DateOnly Hoje, int Audiencias, int Reunioes, ProximaAudiencia? ProximaAudiencia);

/// <summary>
/// Local e ProcessoTitulo são nulos quando o evento não tem. Participantes: os nomes, em ordem alfabética, como na
/// Agenda; nome vazio quando o usuário não é mais encontrado.
/// </summary>
public sealed record ProximaAudiencia(
    Guid Id, string Titulo, DateTime InicioEm, string? Local, string? ProcessoTitulo, IReadOnlyList<string> Participantes);
```

- **Não implementa `IConsultaAuditavel`** (seção 8).
- **Sem ator:** `TipoErro.AcessoNegado`, como `ListarEventos`.
- **`VisivelPara`:** `null` para a Diretoria e o Id do ator para os demais, a mesma regra de `ListarEventos`.
- **Dependências do manipulador:** `IContextoDeAcesso`, `IEventoRepositorio`, `ICalendarioDoEscritorio` e `IRelogio`.

### A segunda-feira numa regra só

Hoje a conta da segunda-feira está só na Web (`RotulosDeAgenda.SegundaDe`). Ela passa para a Application, como
`AgendaOpcoes.SegundaDe(DateOnly dia)`, em `PortasDeAgenda.cs`, ao lado dos limites da Agenda, e
`RotulosDeAgenda.SegundaDe` passa a chamá-la. Um teste de unidade confere, para catorze dias seguidos (de segunda a
domingo, duas vezes), que as duas devolvem o mesmo dia. Assim, o teste quebra se alguém voltar a escrever a conta na
Web.

### Repositório (`IEventoRepositorio`, `EventoRepositorio`)

Dois métodos novos (nomes sugeridos):

- `ContarPorTipoAsync(DateTime deUtc, DateTime ateUtc, Guid? visivelPara, CancellationToken ct)`: quantos eventos de
  cada tipo começam em `[deUtc, ateUtc)`, num dicionário por tipo (tipo sem evento não aparece, e quem lê considera
  zero). A contagem é pelo início, então não precisa da janela ampliada nem do refinamento em memória de `ListarAsync`:
  um `GroupBy` por tipo no banco basta, com o índice de `inicio_em`.
- `ProximoAsync(TipoEvento tipo, DateTime aPartirDeUtc, Guid? visivelPara, CancellationToken ct)`: o primeiro evento do
  tipo com início igual ou posterior a `aPartirDeUtc` e anterior a `AgendaOpcoes.PeriodoMaximoUtc`, ordenado por início
  e Id, já como `ProximaAudiencia`.
  - **Título do processo:** pelos filtros globais, **sem** `IgnoreQueryFilters`, como a ficha do evento
    (`ObterEvento` usa `IProcessoRepositorio.ObterPorIdAsync`). Processo excluído logicamente fica como "sem processo".
  - **Nomes dos participantes:** como em `ListarAsync`: os participantes vivos, os nomes lidos com
    `IgnoreQueryFilters`, ordenados com `StringComparer.CurrentCultureIgnoreCase`.

O filtro de visibilidade dos dois é o mesmo de `ListarAsync` (`CriadorId == visivelPara` ou participante), e convém
que os três usem uma expressão só. Não há migration.

## 6. Tela inicial

### Contrato comum dos blocos (#11, #12 e #13)

- Cada bloco é um componente próprio em `Components/Inicio/`. Este é `Components/Inicio/AudienciasDaSemana.razor`.
- **Parâmetros:**
  - `UsuarioAutenticado Ator`: o ator que a `Home` já leu. O bloco não chama `ObterMeuAcesso`.
  - `EventCallback AoPerderAcesso`: o bloco o invoca quando a consulta responde `AcessoNegado`, e a `Home` encerra a
    tela inteira (o "Seu acesso foi encerrado. Entre novamente." de hoje), não só o bloco.
- **Título:** cada bloco tem `h2`.
- **Erro inesperado:** a falha real chega como exceção (o `Despachante` registra e relança). Por isso a `Home` envolve
  cada bloco num `ErrorBoundary`. O conteúdo de erro é um `Aviso` de erro com o nome do bloco ("Não foi possível
  carregar as audiências e reuniões da semana.") e o botão "Tentar de novo" (`aj-botao--secundario`), que chama
  `Recover()` e remonta o bloco. Os outros blocos continuam.
- **Falha esperada** (um `Resultado` sem sucesso que não seja acesso negado): o bloco mostra, no lugar do conteúdo, o
  `EstadoDaLista` com a mensagem e "Tentar de novo", que consulta de novo.
- **Carregando:** o bloco mostra "Carregando…" como texto comum, sem `role="status"`. Assim um só "Carregando…" é
  anunciado: o da `Home`, enquanto ela lê o ator.
- **Cartões antigos:** a #13 tira "Agenda da semana"; a #12 tira "Minhas atividades"; a #11 não tira nenhum.
- **Conflitos previstos:** `Home.razor`, `InicioWebTests.cs` e o `@using` de `Components/Inicio` em
  `Components/_Imports.razor` (a #11 e a #12 também o acrescentam). A primeira das três a entrar monta a `Home` em
  blocos empilhados, com os `ErrorBoundary`, e acrescenta o `@using`. As outras encaixam o seu bloco na ordem combinada.

### Disposição

Para a equipe (Diretoria e Produção), de cima para baixo:

1. Cabeçalho com a saudação, como hoje.
2. Notificações (#11), quando existirem.
3. Resumo de atividades (#12), quando existir. Até lá fica o cartão "Minhas atividades".
4. **Este bloco.**

O início do cliente não muda e não monta este bloco.

### O bloco

```
┌──────────────────────────────────────────────────────────────┐
│ Audiências e reuniões da semana                Abrir agenda  │
│ Todo o escritório · de agora até domingo, 20/12/2026         │
│ ──────────────────────────────────────────────────────────── │
│ Audiências                                                 3 │
│ ──────────────────────────────────────────────────────────── │
│ Reuniões                                                   1 │
│ ──────────────────────────────────────────────────────────── │
│ Próxima audiência                                            │
│ quarta-feira, 16/12/2026 às 10:30                            │
│ Audiência de instrução                                       │
│ Ação de cobrança — Fulano x Banco                            │
│ Fórum Central, sala 3                                        │
│ Ana Souza, Bruno Lima                                        │
└──────────────────────────────────────────────────────────────┘
```

- **Título:** `h2` "Audiências e reuniões da semana".
- **"Abrir agenda":** link à direita do título, para `/agenda?visao=semana&data={Segunda}`.
- **Texto de apoio:**
  - de segunda a sábado: "De agora até domingo, {dd/MM/yyyy}" (o domingo é `Segunda + 6`);
  - no domingo (`Hoje == Segunda + 6`): "Hoje, até o fim do dia";
  - para a Diretoria, o texto começa com "Todo o escritório · " e a primeira letra do resto fica minúscula ("Todo o
    escritório · de agora até domingo, 20/12/2026"). Para a Produção, sem esse começo.
- **Linha "Audiências":** um link (`a.aj-linha.aj-linha--link`) para `/agenda?visao=semana&data={Segunda}&tipo=audiencia`.
  - À esquerda, o rótulo; à direita, em `aj-linha__lado`, o número em `<strong>`.
  - Depois do número, um texto `aj-so-leitor`: ", ainda nesta semana, abrir na agenda". O nome acessível fica
    "Audiências 3, ainda nesta semana, abrir na agenda".
- **Linha "Reuniões":** igual, com `tipo=reuniao`.
- **Zero:** a linha continua aparecendo, com o número 0, e continua sendo link.
- **Próxima audiência:** uma linha (`div.aj-linha`) com o título "Próxima audiência" e, embaixo, em `aj-ajuda`, uma
  informação por linha:
  1. a data e a hora: "quarta-feira, 16/12/2026 às 10:30", no fuso do escritório (`RotulosDeAgenda.Dia` e `HH:mm`);
  2. o título do evento, como link (`<a>` dentro da linha, com a cor de link de `aj-linha`) para a ficha:
     `/agenda/{id}?visao=semana&data={data da audiência}`. O "Voltar" da ficha cai na Agenda, na semana da audiência;
  3. o título do processo, quando há (e não foi excluído);
  4. o local, quando há;
  5. os participantes, separados por vírgula, com "Usuário não encontrado" para nome vazio, como a Agenda já faz.

  A linha que não tem dado não aparece.
- **Sem próxima audiência:** no lugar das linhas, "Nenhuma audiência marcada", sem link.
- **Visões:** a mesma marcação nas três larguras. No desktop o painel tem até 680px (`aj-painel--medio`); no tablet e
  no mobile, a largura toda.

### Design system

O bloco usa só classes que já existem:

- `aj-painel aj-painel--medio` para o bloco; `aj-painel__cabecalho` para o título e o "Abrir agenda"; `aj-ajuda` para o
  texto de apoio e as linhas de apoio;
- `aj-linhas` com `aj-linha`, `aj-linha--link`, `aj-linha__texto`, `aj-linha__titulo` e `aj-linha__lado`;
- `aj-so-leitor`, `Aviso`, `EstadoDaLista`.

O destaque do número é o `<strong>` (negrito, com os algarismos tabulares de `aj-linha__lado`), sem classe nova.
`tokens.css`, `componentes.css` e `app.css` não mudam.

**Evolução (H), não pré-requisito:** quando os ladrilhos da #12 (`aj-quadros`, `aj-quadro`) estiverem no design system,
as linhas "Audiências" e "Reuniões" passam a usá-los, para os números da tela inicial terem a mesma cara. Isso fica
para depois das duas issues e não bloqueia esta.

## 7. Agenda: o tipo no endereço

Hoje a Agenda lê só `?visao` e `?data`. Os filtros (Tipo e Participante) ficam no estado da tela (plano da fase 9F:
"Os filtros ficam no estado da página, não no endereço"). Para o atalho funcionar, o Tipo passa a fazer parte do
endereço. O Participante continua como está.

### Parâmetro

- `tipo`, com os valores `audiencia`, `reuniao`, `prazo` e `outro`.
- A escrita usa `CartaoDeEvento.Sufixo(TipoEvento)`, que já dá esses textos às classes e aos pontos da faixa. A leitura
  é o inverso dela, num lugar só, ao lado da leitura de `visao`.
- Ausente, vazio ou desconhecido vale "Todos", sem erro, como a visão desconhecida. Um tipo desconhecido não é
  repassado: os endereços que a Agenda gera depois não o levam.
- O tipo entra no mesmo objeto que gera o endereço da Agenda (hoje `PeriodoDaAgenda`: `Consulta`, `Endereco`,
  `ConsultaDeOrigem`). Assim, todos os links que a Agenda gera o levam: setas, "Hoje", visões, faixa de dias, grade do
  mês, "+N", cartões de evento e "Novo evento".

### Campo Tipo e endereço

- **Tipo aplicado:** é sempre o do endereço.
- **Campo Tipo:** é regravado com o tipo do endereço **só quando o tipo do endereço muda** em relação à última leitura.
  Uma troca de período, que mantém o tipo, não mexe no campo.
- **"Filtrar":**
  - grava o participante aplicado no estado da tela, como hoje, e tira o recado;
  - se o Tipo escolhido difere do tipo do endereço, navega para o mesmo período com o tipo novo. A consulta acontece
    uma vez só, pela troca de endereço, já com o participante novo. Tipo e Participante mudados juntos dão uma consulta
    só;
  - se o Tipo não mudou, consulta direto, como hoje, sem navegar.
- **"Limpar":** só volta os campos a "Todos", sem consultar, como hoje.
- **Fechar o painel sem filtrar:** devolve aos campos o filtro aplicado, com o tipo do endereço.
- **Voltar do navegador depois de um "Filtrar":** o endereço volta ao tipo anterior. O campo é regravado com ele e a
  consulta usa esse tipo. O participante aplicado continua o que está na tela; ele nunca esteve no endereço.
- **Menu "Agenda" com a Agenda filtrada:** o link do menu é `/agenda`, sem tipo. O tipo do endereço muda para nenhum,
  o campo volta a "Todos" e a Agenda consulta sem tipo, na semana padrão. O participante aplicado continua, como
  continua hoje.
- **Uma consulta por pedido:** navegar para o mesmo intervalo, tipo e participante não consulta de novo (a regra de
  hoje, com o tipo vindo do endereço).
- **Troca de tipo como troca de endereço:** a regra que hoje compara o endereço do período passa a comparar o endereço
  com o tipo. Trocar o tipo tira o recado de outra tela e cancela o foco pendente do "+N", como a troca de período. A
  região anunciada do período muda de texto (ela passa a dizer o tipo, abaixo) e por isso é anunciada.

### A Agenda diz que está filtrada (F)

- **Subtítulo:** com tipo no endereço, o subtítulo do período ganha " · só {tipo no plural}". Exemplo: "Semana de 14/12
  a 20/12/2026 · só audiências". O mesmo subtítulo serve ao desktop e ao tablet.
- **Plural:** "só audiências", "só reuniões", "só prazos", "só outros eventos". O texto fica em `RotulosDeAgenda`.
- **Regiões anunciadas do período:** as duas `aj-so-leitor` com `role="status"` (desktop e tablet; mobile) usam o mesmo
  texto, com o tipo.
- **Celular:** o celular não tem subtítulo à vista. O tipo vai para a linha do mês da barra superior, no mesmo
  `strong` de `aj-barra-superior__periodo`: "Dezembro 2026 · só audiências". É peça que já existe. A conferência no
  navegador a 390px (seção 10) verifica o caso mais longo ("Fevereiro 2026 · só audiências") ao lado das duas setas.
  Se não couber sem quebrar a linha das setas, o ajuste (por exemplo, reticências no `strong`) vira pré-requisito do
  design system, e até lá o texto fica como está, quebrando em duas linhas.

### Ficha e formulário do evento

- `ConsultaDeOrigem` passa a aceitar também o `tipo`. Na ficha, o "Voltar", o "Editar" e a volta depois de excluir
  levam o tipo. No formulário, o "Voltar", o X do celular, o "Cancelar" e a volta da edição para a ficha também o
  levam.
- **"Novo evento" com a Agenda filtrada (G):** o formulário de evento novo aberto com `?tipo=…` já vem com esse tipo
  escolhido, no lugar do padrão de hoje (Reunião), na lista do desktop e nos ladrilhos do tablet e do celular. Na
  edição, o tipo do endereço só serve para a volta; o campo mostra o tipo do evento.
- **Depois de salvar um evento novo:** a volta para a Agenda vai **sem** o tipo. O evento novo pode ter trocado de tipo
  no formulário e precisa aparecer, que é o motivo de hoje a volta ir para a data do evento.

## 8. Auditoria

`ObterResumoDaSemana` não implementa `IConsultaAuditavel` e não gera `RegistroAcesso`. É a mesma regra das consultas
dos outros blocos da tela inicial (#11 e #12) e do contador de pendências do usuário (`ObterPendenciasDoUsuario`).

Justificativa:

- O bloco mostra contagens e o resumo de um evento. Tudo isso o ator já pode listar pela Agenda (`ListarEventos`), com
  o mesmo alcance.
- A consulta roda sozinha a cada abertura da tela inicial, sem que a pessoa tenha pedido nada. Registrá-la encheria a
  trilha de entradas que não dizem o que a pessoa quis ver.
- O que a pessoa abre a partir do bloco continua registrado como hoje: a Agenda (`Listou` de `Evento`, agora com o
  `Tipo` no detalhe) e a ficha do evento (`Visualizou`).

A emenda à modelagem está na seção 9.

## 9. Emendas às specs e planos anteriores

- **`2026-10-06-modelagem-dominio-design.md`, seção 10, `RegistroAcesso`:** depois de "A consulta interna que a
  interface faz para saber quem é o usuário atual não gera registro.", acrescentar: "Os blocos da tela inicial da
  equipe (as notificações de prazo, o resumo de atividades e as audiências e reuniões da semana) também não geram
  registro. Eles mostram, sem pedido do usuário, contagens e resumos do que o ator já pode listar; abrir a lista ou a
  ficha a partir deles continua registrado." A #11 e a #12 podem fazer emenda parecida. Quem entrar depois junta as
  frases numa só.
- **`2026-10-10-migracao-para-o-design-system-design.md`, seção 7.1 (Início):** registrar que o cartão "Agenda da
  semana" da equipe deu lugar ao bloco "Audiências e reuniões da semana" (#13).
- **`2026-10-15-fase-9f-agenda.md`:** junto da frase sobre os filtros fora do endereço, anotar que desde a #13 o Tipo
  está no endereço (`?tipo=`) e o Participante continua no estado da página.

## 10. Testes

### Aplicação (unitários, com relógio e calendário falsos)

- `ObterResumoDaSemana`:
  - lê o relógio uma vez e usa o mesmo instante para o dia e para a contagem;
  - acha a segunda e o fim da semana, inclusive num domingo (a semana que começou seis dias antes);
  - sem ator: acesso negado;
  - a Diretoria consulta sem `VisivelPara`; a Produção, com o próprio Id;
  - monta `Segunda`, `Hoje`, os dois números e a próxima audiência a partir do que o repositório devolve; "Prazo" e
    "Outro" não entram nos números;
  - não é `IConsultaAuditavel`.
- `AgendaOpcoes.SegundaDe` e `RotulosDeAgenda.SegundaDe` coincidem em catorze dias seguidos.

### Integração (PostgreSQL real)

O relógio é fixo (um `RelogioDeTeste` registrado no lugar do `IRelogio`). Hoje há um, privado, em
`AtividadesTests.cs`; ele passa para um arquivo compartilhado. O calendário é o `CalendarioDoEscritorio` real, com
`America/Sao_Paulo`.

- **Contagem:**
  - conta audiência e reunião que começam a partir de agora até o fim do domingo;
  - conta a que começa exatamente agora;
  - não conta: a que começou um minuto antes (inclusive em andamento), a que começa exatamente no fim da semana, a da
    semana seguinte, a que começou na semana anterior e ainda dura, "Prazo" e "Outro", nem evento excluído;
  - conta uma vez o evento de vários dias que começa nesta semana.
- **Limites no fuso do escritório:** segunda-feira 02:30 UTC é domingo 23:30 em São Paulo. Com o relógio na
  segunda-feira 02:00 UTC (domingo 23:00 de lá), um evento nesse instante conta como desta semana, e `Hoje` é o
  domingo. Um evento na segunda 03:30 UTC (segunda 00:30 de lá) não conta.
- **Alcance da contagem:** a Produção conta os eventos em que participa e os que criou, e não os dos outros, com uma
  positiva no mesmo teste. A Diretoria conta todos.
- **Alcance da próxima audiência:**
  - a Produção não recebe a audiência de outra pessoa, mesmo sendo a mais próxima, e recebe a sua, mais tarde, no
    mesmo teste;
  - a pessoa que teve a participação retirada deixa de receber a audiência (a menos que a tenha criado);
  - a Diretoria recebe a mais próxima de qualquer pessoa.
- **Próxima audiência, demais casos:**
  - a da semana que vem, quando não há mais nesta;
  - nenhuma, quando não há;
  - o empate de início resolvido pelo Id;
  - reunião não vira próxima audiência;
  - local, título, participantes em ordem alfabética;
  - o processo vivo aparece; o excluído logicamente vem nulo.
- **Sem auditoria:** nenhum `RegistroAcesso` novo depois da consulta.
- **Cliente:** recusado.

### Web

- **`InicioWebTests`** (aplicação real; só o que não depende do dia):
  - o início da equipe tem o `h2` "Audiências e reuniões da semana", o "Abrir agenda" e os links das duas linhas, com
    `tipo=audiencia` e `tipo=reuniao`;
  - o cartão "Agenda da semana" não aparece mais;
  - o início do cliente não tem o bloco.
- **bUnit do bloco**, com despachante falso (como os `*InterativaTests`, com `DespachanteCombinado`) devolvendo um
  `ResumoDaSemana` montado:
  - os números, incluindo o zero;
  - os `href` com `data={Segunda}`;
  - o texto `aj-so-leitor`;
  - o texto de apoio de segunda a sábado, o do domingo e o "Todo o escritório" só para a Diretoria;
  - a próxima audiência com todas as linhas e com as opcionais faltando;
  - o link da ficha com a data da audiência;
  - "Nenhuma audiência marcada";
  - a falha esperada com `EstadoDaLista` e "Tentar de novo" (consulta de novo);
  - o `AcessoNegado` invocando `AoPerderAcesso`;
  - "Carregando…" sem `role="status"`.
- **`Home`:**
  - uma exceção no bloco mostra o aviso com "Tentar de novo" e mantém o resto da tela;
  - "Tentar de novo" remonta o bloco;
  - `AoPerderAcesso` encerra a tela inteira.
- **`AgendaWebTests` e `AgendaInterativaTests`:**
  - `?tipo=audiencia` consulta com o tipo e marca o campo nas duas barras;
  - tipo desconhecido vale "Todos" e não aparece nos links gerados;
  - setas, "Hoje", visões, faixa, grade e "+N" mantêm o tipo;
  - cartões de evento e "Novo evento" levam o tipo;
  - "Filtrar" com outro tipo navega e consulta uma vez só, inclusive com o participante mudado junto;
  - "Filtrar" só com outro participante não navega;
  - a troca de período não regrava o campo Tipo editado e não aplicado;
  - voltar do navegador regrava o campo e consulta;
  - o menu "Agenda" volta o campo a "Todos";
  - o subtítulo, as regiões anunciadas e a linha do mês do celular com "· só audiências";
  - trocar o tipo tira o recado.
- **`AgendaPuraTests`:** a leitura e a escrita de `tipo` no objeto do período (valores válidos, desconhecido, vazio,
  manutenção nas navegações, `ConsultaDeOrigem`) e o plural de `RotulosDeAgenda`.
- **`EventoFichaWebTests` e `EventoFichaInterativaTests`:** "Voltar" e "Editar" levam o tipo; excluir pela ficha volta
  à Agenda com o tipo.
- **`EventoFormularioWebTests` e `EventoFormularioInterativoTests`:**
  - o evento novo com `?tipo=audiencia` abre com Audiência escolhida no desktop e nos ladrilhos;
  - sem `tipo`, continua Reunião;
  - na edição, o tipo do endereço não muda o campo;
  - "Cancelar" leva o tipo;
  - depois de salvar o evento novo, a volta vai sem o tipo.
- **Conferência no navegador:**
  - o bloco nas três larguras;
  - a Agenda aberta pelo atalho nas três larguras, com a linha do mês a 390px no caso mais longo;
  - o leitor de tela no link das linhas.

### Testes existentes

- `InicioWebTests.Inicio_da_equipe_tem_o_cabecalho_os_atalhos_e_a_barra_superior_da_tela` muda: o cartão "Agenda da
  semana" sai e o bloco entra.
- Testes da Agenda que conferem o subtítulo ou o endereço continuam valendo sem tipo; o que verificava que o filtro não
  ia ao endereço (se houver) passa a verificar o tipo no endereço e o participante fora dele.

## 11. Relação com outras issues do épico

- **#11 (notificações) e #12 (resumo de atividades).**
  - As três mexem em `Home.razor`, `InicioWebTests.cs` e `Components/_Imports.razor`: há conflito de merge certo.
  - O contrato comum está na seção 6. A primeira a entrar monta os blocos com os `ErrorBoundary` e o `@using`; as
    outras encaixam o seu bloco.
  - As três seguem a mesma regra de auditoria (seção 8) e o mesmo "Carregando…" sem anúncio.
- **#12, aparência.** A #12 cria os ladrilhos `aj-quadros` e `aj-quadro`. Este bloco converge para eles depois (seção
  6, evolução H).
- **#6 (agenda de atividades).** Não mexe em `Agenda.razor` nem em `PeriodoDaAgenda.cs`. O único arquivo em comum é
  `RotulosDeAgenda.cs`, onde esta issue acrescenta o plural do tipo e a delegação de `SegundaDe`. O conflito, se houver,
  é pequeno.
- **#9 (histórico de consultas do processo).** Esta issue depende dos métodos que a #9 acrescenta a
  `ICalendarioDoEscritorio` (commit `d8179d8`). A #9 entra na `main` antes.
- **#11, conteúdo.** Deixar "Prazo" fora deste bloco evita mostrar o mesmo assunto em dois lugares.

## 12. Decisões minhas, para conferir

- Na próxima audiência, o processo aparece pelo título (como na ficha), não pelo número CNJ.
- O formato da data e hora: "quarta-feira, 16/12/2026 às 10:30".
- Na próxima audiência, só o título do evento é link. As outras linhas são texto, para o nome do link não ficar longo.
- O link da próxima audiência leva à ficha com a origem na semana da audiência, e não à tela inicial: a ficha do evento
  só sabe voltar para a Agenda.
- Para a Produção, o texto de apoio não diz de quem são os eventos; só a Diretoria vê "Todo o escritório".
- O plural "só outros eventos" para o tipo Outro.
- O tipo vai para o endereço da Agenda e acompanha a navegação dentro dela, a ficha e a edição, mas não a volta depois
  de criar um evento novo.
- O número em `<strong>`, sem classe nova, até a convergência com os ladrilhos da #12.
