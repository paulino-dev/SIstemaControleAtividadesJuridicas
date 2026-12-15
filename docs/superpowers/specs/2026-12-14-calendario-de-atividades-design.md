# Calendário de atividades, com filtro por área e por pessoas

Data: 2026-12-14
Estado: implementada (branch `issue-6-calendario`); revisada antes (Fable 5.2, "aprovada com ajustes"), com os ajustes e as respostas do dono do produto incorporados
Origem: issue #6 ("Agenda: ver as atividades em calendário, com filtro por área e pessoa"), do épico #5. Pedido do
Jonas e conversa com a Raissa em 17 e 18/11/2026 (`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 2).

Depende de `2026-12-14-situacoes-da-atividade-design.md` (issue #7, já na `main`). Esta spec usa o que a #7 define:

- o nome "Em andamento";
- as situações Suspensa e Cancelada;
- a regra central de "em aberto" e de "atrasada" (`SituacoesDaAtividade.EmAberto`, `EstaEmAberto()`);
- os tokens e as etiquetas novas.

As ações da #7 (suspender, retomar, cancelar, reativar) ficaram num diálogo sobre a ficha, não em telas próprias. Por
isso não há tela de ação para repassar a origem. As issues #11 e #12 vêm depois e tratam do aviso das atrasadas de
meses anteriores.

Emendas: `2026-10-06-modelagem-dominio-design.md` (seção 8, Permissões, e seção 10, RegistroAcesso). O texto está na
seção 11 desta spec.

Design system: seção 8. Decisão do usuário (2026-12-14): **esperar o design system**, nada no `app.css`. Na
implementação o artifact ficou acessível: as classes novas entram primeiro nele e depois são copiadas para o
`componentes.css`.

## 1. Objetivo

O escritório quer ver as atividades **como numa agenda**: cada uma no dia da **data de entrega**, num calendário de mês
ou de semana. Hoje só há a lista, ordenada por entrega e paginada de 20 em 20. A Agenda mostra só eventos
(audiências, reuniões, prazos), não atividades.

O caso que motivou o pedido é o da Raissa, da Diretoria. Ela pode ver todas as atividades, mas no dia a dia quer ver
só as dela: "O Jonas tem as demandas dele, que eu não quero ver, mas quero ter a possibilidade." O Jonas confirmou
que não precisa misturar com os eventos da Agenda: "Visualizar como agenda já resolve."

### Decisões do dono do produto

| Tema | Decisão |
|---|---|
| Onde fica | Só na tela **Atividades**, com o controle **"Lista \| Calendário"**. Nada muda na Agenda, nem um atalho |
| Ao abrir | A Diretoria vê **só as próprias atividades** e pode trocar para outras pessoas ou para todas |
| Pessoa | Um filtro só: a pessoa é **responsável ou revisora** da atividade |
| Várias pessoas | **Multisseleção**, que permite "todos menos o Jonas", com os atalhos **"Minhas"** e **"Todas"** |
| Sem responsável, sem área | O filtro de pessoas tem **"Sem responsável"** e o de área tem **"Sem área"** |
| Área | A **área de atuação** que a atividade já tem (Trabalhista, Cível…) |
| Situações | Por padrão, **só as em aberto** (regra da #7). **Uma caixa só** traz concluídas, suspensas e canceladas, cada uma com a sua cor |
| Atrasada de mês anterior | Fica **só no dia da entrega, em vermelho** |
| Selo "Revisão" | O cartão mostra um selo discreto **"Revisão"** quando a pessoa filtrada é só revisora da atividade |
| Filtro guardado | O filtro aplicado **continua** depois de abrir a ficha e voltar, de ir à Lista e voltar e de passar por "Nova atividade". Só volta a "Minhas" quando se entra de novo pelo menu |

### Decisões do coordenador (seguem os padrões que já existem)

| Tema | Decisão |
|---|---|
| Controle "Lista \| Calendário" | Fica ao lado do título, no encaixe `Complemento` do `CabecalhoDePagina`, e no `LinhaDoMobile`, como na Auditoria. Usa botões que navegam, com o segmentado atual (`aria-pressed`), sem CSS novo |
| Pessoas no desktop | Um botão abre o **mesmo painel de filtros** do tablet. Não entra lista suspensa nova |
| "Nova atividade" aberta do calendário | Volta ao calendário, tanto no Cancelar quanto depois de salvar |
| Design system | Classes novas só onde é inevitável. Elas entram primeiro no artifact do design system e depois são copiadas para o `componentes.css` (seção 8). `tokens.css` e `componentes.css` não se editam à mão |
| Ordem | A #6 é implementada depois da #7 |

### Critérios de sucesso

- Na tela Atividades, "Calendário" mostra as atividades no dia da entrega, nas visões Mês e Semana, nas três larguras.
- A Diretoria abre o calendário vendo só as atividades em que é responsável ou revisora. Ela marca e desmarca pessoas
  ("todas menos o Jonas"), inclui "Sem responsável" e volta a "Minhas" ou a "Todas" com um clique.
- A Produção vê no calendário exatamente as atividades que vê na lista: aquelas em que é responsável.
- O filtro de área restringe à área escolhida ou às atividades sem área.
- As concluídas, suspensas e canceladas só aparecem com a caixa ligada, cada uma com a cor da sua situação.
- A atividade atrasada aparece em vermelho no dia em que deveria ter sido entregue, e só nele.
- O cartão da atividade em que a pessoa filtrada é só revisora tem o selo "Revisão".
- O clique numa atividade abre a ficha. O "Voltar" da ficha, inclusive depois de passar por uma tela de ação, devolve
  ao calendário no mesmo período e com o mesmo filtro.
- A Agenda não muda.

### Fora do escopo

- Mostrar eventos e atividades no mesmo calendário, ou atividades na tela Agenda.
- Arrastar uma atividade para outro dia (mudar a entrega pelo calendário).
- Visão Dia: a atividade não tem hora.
- Guardar o filtro entre sessões, ou depois de recarregar a página (F5). O F5 abre uma conexão nova, e o filtro volta
  ao padrão.
- Levar o filtro da lista para o calendário, ou o contrário. Cada visão tem o seu filtro.
- Filtro de área com várias áreas ao mesmo tempo.
- Filtro de situação completo no calendário (as dez opções da lista). Fica só a caixa da seção 7.
- Mostrar no calendário as atividades sem data de entrega.
- Repetir a atrasada no dia de hoje, ou um aviso de "N atrasadas antes deste período". Isso é das issues #11 e #12.

## 2. Abordagens consideradas

1. **Visão de calendário dentro da tela Atividades** (escolhida pelo dono do produto). Os filtros e a regra de quem vê
   são os das atividades. O calendário é uma página irmã da lista, com o mesmo cabeçalho e o controle "Lista |
   Calendário".
2. **Chave "Eventos | Atividades" dentro da Agenda.** Os filtros da Agenda (Tipo, Participante) não servem para
   atividades. Descartada.
3. **Atividades misturadas aos eventos na Agenda.** O Jonas disse que não precisa, e a mistura confundiria a atividade
   com o evento do tipo "Prazo". Descartada.

**Filtro de pessoas: duas leituras de "todos menos o Jonas".**

- **Inclusão** (escolhida): a atividade aparece quando **alguma** pessoa marcada é responsável ou revisora dela.
- **Exclusão**: a atividade some quando **alguma** pessoa desmarcada participa dela. Isso esconderia trabalho de quem
  está marcado (por exemplo, a atividade que a Raissa divide com o Jonas). Descartada.

**Como o filtro sobrevive à ida e volta.**

- **Serviço guardado na conexão** (escolhida). É o mesmo mecanismo de `Recados`: um serviço `Scoped`, que no Blazor
  Server vive enquanto dura a conexão. Não alonga o endereço, e não precisa passar o filtro por todas as telas de
  ação.
- **Filtro no endereço**: com várias pessoas, o endereço passaria de 1 KB, e todas as telas de ação teriam de repassar
  o filtro. Descartada.

## 3. Regras

### Quais atividades aparecem

Uma atividade aparece no calendário quando todas as condições abaixo valem.

1. **Está no escopo de quem consulta.**
   - A Diretoria vê todas.
   - Quem não é da Diretoria vê só aquelas em que é responsável, qualquer que seja o filtro pedido, como na lista
     (`ListarAtividades`).
   - O cliente não tem acesso.
2. **Tem data de entrega no período consultado.** A atividade sem data não aparece.
3. **Está em aberto**, pela regra central da #7: nem `Concluida`, nem `Suspensa`, nem `Cancelada`. Com a caixa "Mostrar
   encerradas e suspensas" ligada, essa condição cai, e entram todas as situações.
4. **Bate com o filtro de área.**
   - "Todas as áreas": qualquer área, ou nenhuma.
   - "Sem área": `AreaAtuacaoId` nulo.
   - Uma área: `AreaAtuacaoId` igual a ela.
5. **Bate com o filtro de pessoas** (só a Diretoria filtra por pessoas).
   - "Todas": não há filtro de pessoas.
   - Com pessoas marcadas e/ou "Sem responsável", a atividade aparece quando vale ao menos uma destas:
     - alguma pessoa marcada é responsável por ela;
     - alguma pessoa marcada é a revisora dela;
     - "Sem responsável" está marcado e ela não tem responsável vivo, qualquer que seja o revisor.

### Atrasada

Vale a regra da #7: em aberto e com data de entrega anterior a hoje, na data do escritório. A atrasada fica no dia da
entrega, em vermelho, e não se repete em outro dia. Concluída, suspensa e cancelada nunca ficam atrasadas.

### Selo "Revisão"

- O cartão leva o selo quando alguma pessoa marcada é a revisora da atividade **e** nenhuma pessoa marcada é
  responsável por ela.
- Isso vale do mesmo jeito para "Minhas", para uma pessoa só e para a multisseleção. Na multisseleção, o selo quer
  dizer "entre as pessoas marcadas, ela só aparece aqui como revisão".
- Com "Todas", não há selo: não há pessoa de referência.
- "Sem responsável" não conta para o selo.
- A Produção nunca vê o selo, porque o filtro dela é por responsável.
- Quem calcula é o servidor (`SomenteRevisao`, seção 4).

### "Minhas", "Todas" e a multisseleção

- **"Todas"** é um estado próprio, e não "todas as caixas marcadas". Ele não manda filtro de pessoas ao servidor e
  inclui as atividades sem responsável e as das pessoas que forem criadas depois.
  - Com "Todas", as caixas aparecem todas marcadas, inclusive "Sem responsável".
  - Desmarcar uma caixa sai de "Todas" e vira a seleção das que ficaram marcadas.
  - Marcar à mão todas as caixas não volta a "Todas": continua uma seleção explícita, com o resumo "N pessoas e sem
    responsável". O resultado é o mesmo, exceto para usuários criados depois.
- **"Minhas"** marca só o próprio usuário e desmarca o resto, inclusive "Sem responsável".
- **Nenhuma caixa marcada** não é um filtro válido. O "Filtrar" mostra "Marque ao menos uma pessoa." junto ao grupo e
  não consulta. O servidor responde com a mesma frase.

### Período

- **Mês:** as semanas inteiras, de segunda a domingo, que cobrem o mês da data (de 4 a 6 semanas).
- **Semana:** os sete dias, de segunda a domingo, da semana da data. Uma semana pode cruzar dois meses.
- A consulta aceita até 92 dias, como a Agenda e a produtividade.
- A data de entrega é uma data, sem hora. Não há conversão de fuso: o intervalo é de datas, `[De, Ate)`.

### Ordem dentro do dia

1. As em aberto (no mesmo dia, atrasadas ou não, todas têm a mesma data).
2. Com a caixa ligada: as concluídas, depois as suspensas, depois as canceladas.

Dentro de cada grupo, por título (sem diferenciar maiúsculas nem acentos) e, no empate, pelo identificador.

## 4. Aplicação

### Requisição nova: `ListarAtividadesDoCalendario`

Fica em `Application/Atividades`. É separada de `ListarAtividades` para não mexer no `FiltroDeAtividades`, que é um
record posicional e que a #12 também vai estender.

| Campo | Tipo | Regra |
|---|---|---|
| `De` | `DateOnly` | Primeiro dia, inclusivo |
| `Ate` | `DateOnly` | Dia seguinte ao último, exclusivo. `De < Ate`, com no máximo 92 dias |
| `AreaAtuacaoId` | `Guid?` | Nulo = sem filtro de área. `Guid.Empty` é inválido |
| `SemArea` | `bool` | Só as sem área. Não pode vir junto com `AreaAtuacaoId` |
| `PessoaIds` | `IReadOnlyList<Guid>?` | Nulo = "Todas". `Guid.Empty` é inválido, os repetidos são ignorados, no máximo 500 |
| `SemResponsavel` | `bool` | "Sem responsável" marcado. Só vale com `PessoaIds` não nulo (pode ser lista vazia) |
| `IncluirEncerradasESuspensas` | `bool` | Falso = só as em aberto |

O filtro de pessoas da Diretoria:

| `PessoaIds` | `SemResponsavel` | Sentido |
|---|---|---|
| nulo | falso | "Todas" |
| nulo | verdadeiro | Inválido |
| lista vazia | falso | Inválido |
| lista vazia | verdadeiro | Só as sem responsável |
| com ids | qualquer | Seleção explícita |

Respostas:

| Situação | Resposta |
|---|---|
| Sem usuário, ou perfil Cliente | `AcessoNegado` ("Acesso negado."). O portão do cliente já barra a requisição, e o teste do portão, que percorre todas as requisições, a cobre |
| Período invertido, vazio ou com mais de 92 dias | `Validacao`: "Período inválido." ou "O período deve ter no máximo 92 dias." |
| `AreaAtuacaoId` vazio | `Validacao`: "Área de atuação inválida." |
| `AreaAtuacaoId` junto com `SemArea` | `Validacao`: "Escolha uma área ou 'Sem área', não as duas." |
| Pessoas da Diretoria inválidas (`Guid.Empty`, combinação inválida da tabela acima) | `Validacao`: "Marque ao menos uma pessoa." |
| Mais de 500 ids | `Validacao`: "Marque no máximo 500 pessoas." |

Quem não é da Diretoria:

- `PessoaIds` e `SemResponsavel` são ignorados, sem validação, qualquer que seja o valor (inclusive lista vazia).
- O filtro vira "responsável = o próprio usuário", só responsável, porque o revisor é sempre da Diretoria. É o mesmo
  padrão de `ListarAtividades`.

Sucesso: `IReadOnlyList<AtividadeNoCalendario>`, na ordem da seção 3, sem paginação.

**Auditoria.** `IConsultaAuditavel`, recurso `Atividade`, ação `Listou`. O `Detalhe` é o JSON de
`DetalheDeConsulta.Serializar`, com os campos nesta ordem:

1. `De`, `Ate`, `AreaAtuacaoId`, `SemArea`, `IncluirEncerradasESuspensas`, `SemResponsavel`;
2. por último, `PessoaIds`, quando tem até 40 ids. Com mais de 40, vai `PessoasQuantidade` (o número) no lugar.

O `RegistroAcesso` corta o `Detalhe` em 2.000 caracteres. Quarenta ids ocupam cerca de 1.560 caracteres. Com isso, o
corte nunca come os outros campos e nunca deixa o JSON pela metade.

**Limite de dias.** Usa a constante de 92 dias que já existe, `ProdutividadeOpcoes.PeriodoMaximoEmDias`, cujo
comentário já diz "o mesmo limite da agenda". Não se cria uma terceira cópia. Se o nome incomodar, quem implementa pode
movê-la para `AtividadesOpcoes` e reapontar a produtividade, sem mudar o valor.

### Resultado: `AtividadeNoCalendario`

```
AtividadeNoCalendario(
    Guid Id, string Titulo, StatusAtividade Status, DateOnly DataEntrega, bool Atrasada, bool SomenteRevisao,
    string? ClienteNome, string? AreaNome, IReadOnlyList<string> Responsaveis, string? RevisorNome)
```

- Os nomes dos responsáveis vêm em ordem alfabética, como em `AtividadeResumo`.
- Cliente, área e usuários excluídos logicamente continuam identificados pelo nome, como na lista.
- Não leva descrição nem direcionamentos.

### Porta nova no repositório

```
Task<IReadOnlyList<AtividadeNoCalendario>> ListarDoCalendarioAsync(FiltroDoCalendario filtro, CancellationToken ct);

FiltroDoCalendario(
    DateOnly De, DateOnly Ate, Guid? AreaAtuacaoId, bool SemArea, IReadOnlyCollection<Guid>? PessoaIds,
    bool SemResponsavel, Guid? SomenteResponsavel, bool IncluirEncerradasESuspensas, DateOnly Hoje)
```

- `SomenteResponsavel` é o escopo de quem não é da Diretoria; `PessoaIds` e `SemResponsavel` são o filtro da
  Diretoria. Os dois lados nunca vêm juntos.
- `Hoje` vem do `ICalendarioDoEscritorio` e serve para calcular `Atrasada`.
- "Em aberto" e "atrasada" usam a regra central do domínio da #7, traduzível pelo EF (`IN`), sem repetir no
  repositório a lista de situações.
- A condição de pessoas é a da seção 3. A entrada de responsável excluída logicamente fica de fora pelo filtro global,
  como em `DoResponsavel`.
- `SomenteRevisao` é calculado em memória sobre a página carregada: `PessoaIds` contém o `RevisorId` e nenhum
  responsável. É sempre falso com `PessoaIds` nulo.
- Os nomes saem em consultas à parte, com `IgnoreQueryFilters`, como em `ListarAsync`.

## 5. Persistência

- Não há migration.
- Os índices que existem bastam:
  - `data_entrega` e `status` (`AtividadeConfiguracao`);
  - `area_atuacao_id` e `revisor_id`, os índices de chave estrangeira que o EF cria por convenção;
  - `usuario_id` em `atividades_responsaveis`.

## 6. O filtro guardado na conexão

O serviço novo `CalendarioDeAtividadesGuardado` fica em `Web/Infra`, registrado como `Scoped` como `Recados`. Ele
guarda:

- o **filtro aplicado** (área, pessoas, a caixa);
- o **último período** do calendário (visão e data).

**Quando grava.** A página do calendário grava a cada "Filtrar" e a cada troca de período.

**Quando restaura.** Ao abrir, a página usa o filtro guardado, se houver. Isso cobre:

- a volta pela ficha (`?de=calendario`);
- o botão do navegador;
- o controle "Lista | Calendário".

O botão "Calendário" do controle, na lista, leva ao último período guardado. Sem período guardado, leva ao mês de hoje.

**Quando apaga.** O serviço volta ao vazio (padrão "Minhas" para a Diretoria, todas as áreas, caixa desligada) quando:

1. **Uma navegação sai da seção Atividades**, isto é, o primeiro trecho do endereço deixa de ser `atividades`. O
   serviço observa o `NavigationManager.LocationChanged`.
2. **O usuário clica no item "Atividades" do menu lateral, do trilho do tablet ou da navegação inferior do mobile**,
   mesmo já estando na seção. É o "entrar de novo pelo menu" do dono do produto.
   - O `MainLayout` chama `Limpar()` no `@onclick` desses três links, sem impedir a navegação.
   - A #11 também mexe no `MainLayout` (notificações). É uma mudança de três atributos, e o conflito é pequeno.

A ficha, as telas de ação, o formulário e a lista ficam todos na seção (`/atividades…`). Passar por eles não apaga o
filtro.

O F5, ou uma aba nova, abre outra conexão e começa vazio. Isso está fora do escopo.

## 7. Telas

### Lista | Calendário

- **Endereços:**
  - `/atividades`: a lista, como hoje;
  - `/atividades/calendario`: o calendário, novo. O roteador não o confunde com a ficha, porque a rota da ficha exige
    um Guid (`{Id:guid}`).
- **Controle:** um segmentado `aj-segmentado aj-segmentado--recuado` com dois botões, "Lista" e "Calendário".
  - O botão da página atual tem `aria-pressed="true"`.
  - O outro navega com `NavigationManager.NavigateTo`.
  - O grupo tem `role="group"` e `aria-label="Como ver as atividades"`.
  - Vai no `Complemento` do `CabecalhoDePagina` (desktop e tablet, ao lado do título) e no `LinhaDoMobile`, como em
    `Auditoria.razor`.
  - Na lista, o `LinhaDoMobile` já tem a busca e os chips. O segmentado entra antes deles.
  - Não há CSS novo. Em `Atividades.razor`, a mudança se limita a esse controle e ao encaixe `Complemento`.
- **Menu:** o item "Atividades" fica marcado nas duas páginas, porque o `NavLink` casa por prefixo e
  `MainLayout.Secao` olha o primeiro trecho. A única mudança no menu é o `@onclick` da seção 6.
- **Cliente:** `/atividades/calendario` não entra em `RotasDoCliente`, que é fechada por padrão.

### Cabeçalho do calendário

- Título "Atividades".
- Subtítulo com o período da visão, nos textos da Agenda: `RotulosDeAgenda.SubtituloDoMes` no Mês e
  `SubtituloDaSemana` na Semana.
- Ação "Nova atividade" para a Diretoria, com `AcaoHref` igual a `/atividades/nova?de=calendario&visao=…&data=…`.

### Visões e navegação de período

- Duas visões, **Mês** e **Semana**, num segmentado como o da Agenda, sem "Dia".
- Sem visão no endereço, as três larguras abrem no **Mês**, e a consulta é a das semanas do mês. Na Agenda, sem visão
  no endereço, a consulta é a da semana; aqui não.
- O período fica no endereço: `/atividades/calendario?visao=mes|semana&data=yyyy-MM-dd`, com as setas de período
  anterior e seguinte e o botão "Hoje", como na Agenda.
- No mobile, as setas andam de mês em mês no Mês e de semana em semana na Semana.
- A visão desconhecida, inclusive `dia`, conta como ausente. A data inválida, ou fora de 2000 a 2100, vira hoje.
- **Componente:** `PeriodoDoCalendario`, um irmão de `PeriodoDaAgenda` em `Components/Atividades`.
  - Reaproveita os auxiliares de `RotulosDeAgenda` (`SegundaDe`, subtítulos, nomes dos dias).
  - Não altera `PeriodoDaAgenda`. A suíte da Agenda passa sem mudança.

### Componentes

Os componentes da Agenda são tipados em `EventoResumo` e ordenam por hora. Os do calendário são **irmãos**, em
`Components/Atividades`:

- `MesDoCalendario`: a grade do desktop e do tablet, mais a grade compacta e a lista do dia no mobile;
- `SemanaDoCalendario`: as colunas do desktop e as seções do tablet e do mobile;
- `CartaoDeAtividadeNoCalendario`: as formas `Mes`, `Coluna` e `Folgado`;
- `PontosDaAtividade`.

Eles usam as classes da Agenda (`aj-mes`, `aj-semana`, `aj-secao-dia`, `aj-faixa-dias`, `aj-evento`,
`aj-dia-escolhido`, `aj-pontos-evento`) e as da seção 8.

### Mês

**Desktop e tablet.**

- A grade das semanas inteiras.
- O dia de fora do mês fica apagado e sem atividades.
- Hoje tem o número no círculo.
- Até **três** atividades por dia, e o "+N" com o resto. O "+N" leva à **Semana** daquela data:
  - `aria-label` = "Mais N atividades em <dia por extenso>", ou "Mais 1 atividade em …";
  - quando a Semana aparece, o foco vai ao título daquele dia (seção "Foco").

**Mobile.**

- No topo, a grade compacta do mês, com um ponto por atividade, até seis. O ponto leva a cor da situação.
- Embaixo, a lista do dia escolhido.
- Tocar num dia troca a data e fica no Mês.

**Cartão no Mês.**

- Só o título, com as cores da situação (seção 8). Com o selo, vem antes do título o selo "Revisão".
- Para o leitor de tela, o texto escondido diz a situação, "atrasada" quando for o caso, e "revisão" quando há o selo.
  Exemplo: "Em andamento, atrasada, revisão, Contestação do processo X".

### Semana

**Desktop.**

- Sete colunas, de segunda a domingo. Hoje fica destacado, e o fim de semana apagado.
- O dia sem atividade mostra "Sem atividades".
- O cartão (forma `Coluna`) mostra a situação ("Atrasada" quando for o caso), o selo, o título, o cliente (quando há) e
  os responsáveis.

**Tablet e mobile.**

- Uma seção por dia, como `SecaoDoDia`.
- O cartão (forma `Folgado`, sem a coluna de hora) mostra a etiqueta de situação, o selo, o título, o cliente e os
  responsáveis.
- O dia vazio diz "Sem atividades".

### Foco do "+N"

- O título de cada dia na Semana (`aj-semana__cabeca` no desktop, `aj-secao-dia__cabeca` no tablet e no mobile) tem
  `tabindex="-1"` e `data-dia="yyyy-MM-dd"`. A Agenda não faz isso: na Semana dela, o título não é focável.
- O "+N" grava o pedido de foco antes de navegar. Depois da carga, a página chama
  `Foco.FocarPrimeiroVisivelAsync("[data-dia=\"yyyy-MM-dd\"]")`.
- Qualquer outra troca de período, ou um "Filtrar", cancela o pedido.
- A região do período fica calada nessa troca, como o `_calarPeriodo` da Agenda.

### Lista do dia (mobile, no Mês)

- O título do dia com o total: "3 atividades", "1 atividade".
- O vazio diz "Nenhuma atividade com entrega neste dia", sem dica de "+".

### Cartão, ficha e origem `calendario`

O cartão inteiro é o link para a ficha: `/atividades/{id}?de=calendario&visao=…&data=…`, só com o que estiver no
endereço do calendário.

**A origem.** `OrigemDaAtividade` passa a representar a origem lida do endereço: `de`, `produtor`, `mes`, `visao` e
`data`.

- Todas as telas que hoje recebem `(De, Produtor, Mes)` passam a ler também `visao` e `data` e a repassá-los:
  - `AtividadeFicha`;
  - `AtividadeFormulario`;
  - `AtividadeResponsaveis`;
  - `AtividadeDevolver` e `AtividadeReabrir`, via `MotivoComResponsaveis`.

  As ações da #7 são um diálogo dentro da ficha e não precisam de nada.
- A forma fica a critério de quem implementa (um record `Origem` lido das quatro chaves, ou sobrecargas). A origem
  `produtores` não muda de comportamento.
- Com `de=calendario`, a parte inválida é descartada e o resto fica, como `PeriodoDaAgenda.ConsultaDeOrigem`:
  - visão que não é `mes` nem `semana` sai;
  - data inválida sai;
  - `de=calendario` sozinho volta ao calendário sem período, que abre no mês de hoje. O calendário lê sempre o período
    do endereço, para o Voltar do navegador mostrar o que o endereço diz; o período guardado vale só para o botão
    "Calendário" do controle "Lista | Calendário" (decisão da revisão de código, 2026-12-14).

**Ficha com origem calendário.**

- "Voltar" leva a `/atividades/calendario` com a visão e a data da origem.
- O rótulo do voltar é "Calendário", no lugar de "Atividades" ou "Produtores".

**Excluir pela ficha com origem calendário.**

- Deixa o recado "Atividade excluída." e volta ao calendário, com a mesma visão e data.
- O calendário lê `Recados.Retirar()` ao abrir e mostra o recado com `Aviso`, como a lista.
- Sem origem calendário, nada muda: volta à lista.

**"Nova atividade" aberta do calendário** (`/atividades/nova?de=calendario&visao=&data=`).

- "Cancelar" e o voltar do cabeçalho levam ao calendário, com a visão e a data.
- Depois de salvar, a navegação segue o padrão de `76d190c`: abre a ficha da atividade nova, agora com a origem
  calendário. Assim o "Voltar" da ficha leva ao calendário.
- A atividade recém-criada costuma estar em `Criada`, sem responsáveis e muitas vezes sem data. Voltar direto ao
  calendário a esconderia, e o próximo passo natural é definir os responsáveis na ficha.
- Confirmado pelo usuário em 2026-12-14: salvar abre a ficha nova, e o "Voltar" dela leva ao calendário.

**A nova a partir de uma solicitação** (`?solicitacao=`) não vem do calendário e não muda.

### Filtros

**Como valem.**

- O filtro em edição só passa a valer no **"Filtrar"**, como na Agenda.
- O filtro aplicado sobrevive à troca de período e à ida e volta (seção 6).

**Desktop.** A barra tem, em ordem:

1. o campo "Área" (select);
2. a caixa "Mostrar encerradas e suspensas";
3. para a Diretoria, o botão **"Pessoas"** (`aj-botao aj-botao--secundario aj-botao--com-icone`, ícone `filtros`), com
   `aria-expanded` e `aria-controls="filtros-do-calendario"`;
4. o botão "Filtrar".

O botão "Pessoas" abre o painel `PainelDeFiltros` logo abaixo da barra.

**O painel e o foco.**

- O painel fica no fluxo da página (não flutua), por isso não precisa da mecânica de clique fora do `MenuDeAcoes`.
- Com muitas pessoas, o painel cresce e a página rola. Não há rolagem interna nem CSS novo.
- O `PainelDeFiltros` já faz o resto:
  - ao abrir, o foco vai à primeira caixa visível;
  - Esc fecha e devolve o foco ao botão que abriu (`button[aria-controls=…]` visível);
  - o "Filtrar" do painel fecha e devolve o foco do mesmo jeito.
- Abrir ou fechar pelo botão descarta o que se mudou e não se aplicou, como na Agenda.

**Tablet e mobile.**

- Um botão "Filtros" abre o mesmo painel, com `aria-expanded` e `aria-controls`: no tablet, na barra; no mobile, na
  barra superior (`AcaoDoMobile`).
- No painel aparecem, em ordem: o campo "Área", a caixa "Mostrar encerradas e suspensas" e, para a Diretoria, o grupo
  "Pessoas".
- Para o desktop não repetir o que já está na barra, "Área" e a caixa ficam no painel dentro de `aj-tablet-mobile`.
- Há um painel só, com o id `filtros-do-calendario`.

**O grupo "Pessoas"** (só a Diretoria) é um `fieldset class="aj-conjunto"` com `legend` "Pessoas". Contém, em ordem:

1. dois botões de atalho, "Minhas" e "Todas" (`aj-chip` num `aj-chips`, cujo `aria-pressed` tem estilo no design system; o botão fantasma não tem), com `aria-pressed` mostrando o estado
   em edição;
2. um `div class="aj-opcoes"` com uma caixa `aj-opcao` por usuário da equipe, sem clientes. Os inativos aparecem com
   " (inativo)", e a ordem é alfabética. As pessoas vêm de `ListarUsuarios`;
3. por último, a caixa "Sem responsável";
4. a mensagem de erro "Marque ao menos uma pessoa.", com `role="alert"`, quando o "Filtrar" é recusado. O painel não
   fecha.

**O campo "Área".**

- Opções, em ordem: "Todas as áreas", "Sem área" e as áreas em ordem alfabética, inclusive as inativas, com
  " (inativa)".
- As áreas vêm de `ListarAreasAtuacao(SomenteAtivas: false)`, que todo usuário interno consulta.

**A caixa "Mostrar encerradas e suspensas".**

- Ligada, traz as concluídas e as canceladas (encerradas) e as suspensas.
- O `title` e a descrição para o leitor de tela dizem "Concluídas, canceladas e suspensas".
- Desligada por padrão.

**Limpar** volta os campos ao padrão: todas as áreas, "Minhas" para a Diretoria, caixa desligada. Ele só vale no
"Filtrar".

**Padrão** (sem filtro guardado): todas as áreas, caixa desligada, e "Minhas" para a Diretoria.

**O resumo do filtro aplicado.** Logo acima do calendário, nas três larguras, uma linha `aj-ajuda` diz o que está
aplicado. Exemplos:

- "Pessoas: Minhas · Todas as áreas · Só em aberto";
- "Pessoas: Todas menos Jonas Silva · Área: Trabalhista · Com encerradas e suspensas";
- para a Produção, sem a parte de pessoas: "Área: Trabalhista · Só em aberto".

A parte de pessoas é escrita assim, na ordem:

| Estado | Texto |
|---|---|
| "Todas" | "Todas" |
| Só o próprio usuário | "Minhas" |
| Uma pessoa, que não é o usuário | O nome dela |
| Só "Sem responsável" | "Sem responsável" |
| Todas as pessoas da lista menos uma, com "Sem responsável" marcado | "Todas menos <nome>" |
| Os demais casos | "N pessoas", ou "1 pessoa", com " e sem responsável" quando ele está marcado |

### Estados

- "Carregando…" durante a consulta. No Mês, como no `MesDaAgenda`, a grade compacta do mobile fica.
- Uma resposta que chega depois de outra consulta mais nova é descartada (o contador de geração da Agenda).
- A falha na consulta mostra o erro no lugar do calendário, com "Tentar de novo", e nenhuma atividade antiga.
- A falha ao carregar as áreas ou as pessoas mostra um aviso, e o calendário consulta mesmo assim, com o filtro em
  vigor.
- `AcessoNegado` encerra a tela, como na Agenda: "Seu acesso foi encerrado. Entre novamente."
- Período sem atividades: a grade fica vazia. No mobile, a lista do dia diz "Nenhuma atividade com entrega neste dia".

## 8. Cores e pré-requisitos no design system

`tokens.css` e `componentes.css` são cópias geradas do artifact do design system e não se editam à mão. O que não dá
para fazer com as classes de hoje entra primeiro no artifact (arquivo `components/bundle.css`). Depois só o bloco novo
é copiado para o `componentes.css`, e só então vêm as telas. O calendário também não está no canvas. Essa divergência
fica registrada para atualizar o canvas depois.

### Tabela de cores por situação

Os tokens de "Suspensa" e "Cancelada" são os da #7. A #7 manteve o par `--situacao-direcionada-*` para a "Em
andamento". O sufixo de classe é `andamento`, como o da etiqueta.

| Situação (sufixo) | Fundo do cartão | Texto do cartão | Ponto (mobile) |
|---|---|---|---|
| Criada (`criada`) | `--situacao-criada-fundo` | `--situacao-criada-texto` | `--situacao-criada-texto` |
| Em andamento (`andamento`) | `--situacao-direcionada-fundo` | `--situacao-direcionada-texto` | `--situacao-direcionada-texto` |
| Feita (`feita`) | `--situacao-feita-fundo` | `--situacao-feita-texto` | `--situacao-feita-texto` |
| Para correção (`correcao`) | `--situacao-correcao-fundo` | `--situacao-correcao-texto` | `--situacao-correcao-texto` |
| Corrigida (`corrigida`) | `--situacao-corrigida-fundo` | `--situacao-corrigida-texto` | `--situacao-corrigida-texto` |
| Reaberta (`reaberta`) | `--situacao-reaberta-fundo` | `--situacao-reaberta-texto` | `--situacao-reaberta-texto` |
| Concluída (`concluida`) | `--situacao-concluida-fundo` (verde) | `--sobre-verde` | `--situacao-concluida-fundo` (verde; o texto é branco e não serviria) |
| Suspensa (`suspensa`, #7) | `--situacao-suspensa-fundo` | `--situacao-suspensa-texto` | `--situacao-suspensa-texto` |
| Cancelada (`cancelada`, #7) | `--situacao-cancelada-fundo` | `--situacao-cancelada-texto` | `--situacao-cancelada-texto` |
| **Atrasada** (`atrasada`, substitui a da situação) | `--situacao-atrasada-fundo` (vermelho) | `--sobre-verde` | `--situacao-atrasada-fundo` |

- Não há token de texto para "atrasada" nem para "concluída". As duas usam `--sobre-verde`, como as etiquetas
  (`aj-etiqueta--atrasada`, `aj-etiqueta--concluida`). Não se cria token.
- O contraste do texto sobre o fundo fica em 4,5:1 ou mais em cada linha, inclusive no título de 12 px do cartão do
  Mês. Quem aplica no artifact confere.

### Pré-requisitos (P1 a P3)

**P1. Cores do cartão e do ponto por situação.** No artifact, para cada linha da tabela:

```
.aj-evento--situacao-<sufixo>{background:<fundo>;color:<texto>;--aj-evento-rotulo:<texto>}
.aj-ponto-evento--situacao-<sufixo>{background:<ponto>}
```

O cartão do calendário usa `aj-evento aj-evento--<forma> aj-evento--situacao-<sufixo>`.

**P2. Cartão sem hora (formas `Folgado` e `Coluna` sem `aj-evento__hora` nem `aj-evento__horario`).**

- Primeiro tenta-se com as classes de hoje, omitindo a coluna de hora: o `aj-evento` é flex, e o corpo ocupa a
  largura.
- Se a conferência visual mostrar defeito (alinhamento, espaço vazio), entra no artifact o modificador
  `aj-evento--sem-hora`.

**P3. Selo "Revisão".**

- Na implementação, o cartão inteiro já leva a cor da situação. Uma etiqueta da mesma cor por cima dele sumiria.
  Por isso o selo é o mesmo `aj-evento__selo` nas três formas, e a situação, na Semana e na lista do dia, vai em
  `aj-evento__tipo` (o rótulo com ponto do cartão de evento), como "Em andamento · atrasada".
- No cartão do Mês, a linha de 12 px não comporta a etiqueta. Entra no artifact o elemento `aj-evento__selo`:
  - texto "Revisão" em 10,5 px, peso 600;
  - borda de 1 px em `currentColor`;
  - raio de 4 px;
  - sem fundo próprio.

**Decisão do usuário (2026-12-14): esperar o design system.**

- Nada vai para o `app.css`, nem provisoriamente.
- Na implementação, o artifact ficou acessível e o coordenador liberou o processo: P1 e P3 (e P2, se a conferência
  visual pedir) entram no `components/bundle.css` do artifact, num bloco "Calendário de atividades (dez/2026)".
  Depois esse bloco é copiado igual para o fim do `componentes.css`, mantendo o cabeçalho de 2 linhas do arquivo. O
  commit cita a versão do artifact.

## 9. Auditoria e segurança

- A consulta registra `Listou` no recurso `Atividade`, com os filtros em `Detalhe` (seção 4).
- O escopo é aplicado no servidor. A Produção não vê atividade de outra pessoa nem mandando `PessoaIds`.
- O cliente recebe `AcessoNegado` na requisição e não abre a página.
- A ficha mantém a sua própria regra de acesso. O calendário só leva a ela.
- O serviço guardado vive no escopo da conexão e não passa de um usuário para outro.

## 10. Testes

### Aplicação (unitários)

- `AcessoNegado` para o cliente e para o usuário ausente.
- Período invertido, igual ou com mais de 92 dias: `Validacao`.
- Área: `AreaAtuacaoId` vazio, e `AreaAtuacaoId` junto com `SemArea`.
- Pessoas, cada linha inválida da tabela da seção 4:
  - `PessoaIds` com `Guid.Empty`;
  - lista vazia sem `SemResponsavel`;
  - `SemResponsavel` com `PessoaIds` nulo;
  - mais de 500 ids, com a mensagem própria.
- A Produção com `PessoaIds` (inclusive lista vazia) e `SemResponsavel` recebe o filtro do próprio usuário, sem
  `Validacao`.
- O `Detalhe`:
  - `PessoaIds` por último;
  - com 41 pessoas, vai `PessoasQuantidade`;
  - o tamanho fica abaixo de 2.000.

### Integração (PostgreSQL real)

- **Período:**
  - `[De, Ate)`: a do primeiro dia entra, a do dia `Ate` fica de fora;
  - o Mês em semanas inteiras, com a entrega no dia de fora do mês dentro da consulta;
  - a Semana que cruza meses.
- **Situações:**
  - sem data fica de fora;
  - em aberto por padrão; concluídas, suspensas e canceladas só com a caixa.
- **Área:** uma área, "Sem área", e todas as áreas incluindo a sem área.
- **Pessoas:**
  - como responsável e como revisora;
  - várias pessoas (inclusão): a atividade com uma marcada e uma desmarcada aparece;
  - "Sem responsável", sozinho e combinado com pessoas;
  - a entrada de responsável excluída não conta;
  - pessoa inativa.
- **Fora sempre:** a atividade excluída.
- **Produção:** vê só as suas, mesmo pedindo outras pessoas.
- **`Atrasada`:** com o "hoje" fixado no calendário falso, falsa na suspensa e na cancelada com data passada.
- **`SomenteRevisao`:**
  - verdadeiro em "Minhas" quando o usuário é só revisor;
  - falso quando também é responsável;
  - falso com "Todas";
  - na multisseleção, pela regra da seção 3.
- **Ordem** dentro do dia.
- **Nomes** de cliente, área e usuário excluídos logicamente.

### Web (bUnit e páginas)

- **Controle "Lista | Calendário":** nas duas páginas, com `aria-pressed`; o botão navega; na lista, "Calendário"
  leva ao último período guardado.
- **Mês e Semana:**
  - nas três larguras;
  - o dia de fora do mês sem atividades;
  - a Semana que cruza meses;
  - a visão `dia` ou desconhecida cai no Mês.
- **"+N":** leva à Semana da data, com `aria-label` em "atividades"; o foco vai ao título do dia (`data-dia`, com
  `tabindex="-1"`); outra navegação cancela o pedido.
- **Cores e selo:**
  - classe por situação, atrasada vermelha;
  - o ponto da concluída com a classe própria (visível);
  - o selo "Revisão" no Mês e na Semana;
  - o texto para o leitor de tela.
- **Filtro de pessoas:**
  - o padrão "Minhas";
  - "Minhas" e "Todas";
  - "Todas" como estado (desmarcar uma sai de "Todas"; marcar todas à mão não volta a ele);
  - com um só usuário no escritório, "Minhas" e "Todas" continuam diferentes;
  - nenhuma caixa: o aviso, o painel aberto e nenhuma consulta;
  - "Sem responsável";
  - pessoa inativa com " (inativo)";
  - o resumo nos seis casos.
- **Área:** "Sem área" e área inativa com " (inativa)".
- **Caixa** "Mostrar encerradas e suspensas".
- **Painel:**
  - botão "Pessoas" no desktop, com `aria-expanded`; foco ao abrir e ao fechar por Esc e por "Filtrar";
  - abrir e fechar descarta o que não foi aplicado;
  - "Limpar" volta ao padrão.
- **Filtro aplicado:** só no "Filtrar"; sobrevive à troca de período; a resposta antiga é descartada.
- **Produção:** sem o grupo "Pessoas" e sem a parte de pessoas no resumo.
- **Filtro guardado:**
  - mantido em ficha → calendário;
  - mantido em ficha → editar → ficha → calendário;
  - mantido em ficha → uma tela de ação (devolver ou reabrir, e uma da #7) → ficha → calendário;
  - mantido em calendário → Lista → Calendário;
  - mantido em "Nova atividade" → Cancelar;
  - mantido em "Nova atividade" → salvar → ficha → Voltar;
  - apagado ao navegar para outra seção e voltar;
  - apagado ao clicar no "Atividades" do menu (nas três navegações).
- **Origem `calendario`:**
  - visão e data repassadas;
  - parte inválida descartada;
  - rótulo "Calendário" no voltar;
  - excluir volta ao calendário com o recado;
  - a origem `produtores` sem mudança.
- **Estados:** carga, erro com "Tentar de novo" e acesso encerrado.
- **Agenda:** a suíte que existe passa sem mudança.

## 11. Emendas às specs anteriores

### `2026-10-06-modelagem-dominio-design.md`

**Seção 8, Permissões.** Depois da regra da listagem, entra:

> O calendário das atividades mostra, num período de até 92 dias, as atividades com data de entrega nele. Por padrão,
> só as em aberto; com a opção, também as concluídas, suspensas e canceladas. Vale o mesmo escopo da listagem. A
> Diretoria filtra por várias pessoas ao mesmo tempo: a atividade aparece quando alguma delas é responsável ou
> revisora, ou, com "Sem responsável", quando não tem responsável. O filtro de área usa a área de atuação da
> atividade, ou "Sem área". A tela da Diretoria abre com o próprio usuário como única pessoa e mantém o filtro
> enquanto o usuário não sai da seção Atividades nem entra de novo pelo menu.

**Seção 10, RegistroAcesso.** Na linha de atividades, passa a dizer: "listar, inclusive no calendário, registra
`Listou`".

## 12. Relação com outras issues do épico

- **#7 (situações):** é pré-requisito. A #6 usa:
  - o nome "Em andamento" e as situações Suspensa e Cancelada;
  - a regra central de "em aberto" e "atrasada";
  - os rótulos de `RotulosDeAtividade` e os tokens novos.

  As ações da #7 ficaram num diálogo na ficha, então não há tela de ação para repassar a origem.
- **#12 (quadros da tela inicial):** também mexe em `Atividades.razor`. A #6 acrescenta ali só o controle "Lista |
  Calendário" e não toca no `FiltroDeAtividades`.
- **#11 (lembretes):** usa a mesma regra de "em aberto". Também mexe no `MainLayout`, onde a #6 só acrescenta o
  `@onclick` de três links. As duas cuidam do aviso das atrasadas de meses anteriores, que o calendário não repete.
- **#10 (responsáveis e revisor na ficha):** também mexe em `AtividadeFicha.razor`. A #6 muda ali só a origem, o
  voltar e o destino da exclusão. Convém não rodar as duas em paralelo.
- **#13 (audiências da semana):** mexe na Agenda e na tela inicial. A #6 não toca em nenhuma das duas.
- **#8 e #14:** sem relação.

## 13. Decisões minhas, para conferir

- O calendário fica num endereço próprio, `/atividades/calendario`, e não num `?visao=` dentro de `/atividades`.
- O Mês é o padrão nas três larguras, e não há visão Dia.
- O "+N" do Mês leva à Semana daquela data.
- A caixa se chama **"Mostrar encerradas e suspensas"**: "encerradas" são as concluídas e as canceladas. Evitei
  "pausadas" para não criar um terceiro nome para a suspensa.
- "Nova atividade" aberta do calendário: o Cancelar volta ao calendário; depois de salvar, abre a ficha da nova com a
  origem calendário, cujo "Voltar" leva ao calendário. Confirmado pelo usuário em 2026-12-14.
- O filtro guardado é apagado por qualquer navegação para fora da seção e pelo clique no "Atividades" do menu.
- A Diretoria marca à mão todas as caixas: isso não equivale a "Todas" (seção 3).
- O selo na multisseleção quer dizer "só revisão entre as marcadas".
- O resumo do filtro aplicado fica numa linha acima do calendário, nas três larguras.
- As áreas inativas aparecem no filtro, com " (inativa)".
- O `Detalhe` da auditoria leva até 40 ids e, acima disso, só a quantidade.
- A ordem dentro do dia: em aberto primeiro, depois concluídas, suspensas e canceladas, por título.
- A Produção não vê as atividades em que só é revisora, porque o revisor é sempre da Diretoria.
