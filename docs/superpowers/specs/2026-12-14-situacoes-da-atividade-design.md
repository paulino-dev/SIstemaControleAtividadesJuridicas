# Situações da atividade: Em andamento, Suspensa e Cancelada

Data: 2026-12-14
Estado: revisada (Fable 5.2, "aprovada com ajustes"); ajustes e respostas do dono do produto aplicados em 2026-12-14
Origem: issue #7 ("Atividades: rever as opções do filtro de situação"), do épico #5; pedido do Jonas em 17/11/2026
(`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 3)
Emenda: `2026-10-06-modelagem-dominio-design.md` (seção 8), `2026-10-08-portal-do-cliente-design.md` (seções 2 e 5) e
`2026-11-13-solicitacoes-do-cliente-design.md` (seções 2, 4, 6 e 10). O texto das emendas está na seção 10 e é
aplicado nos três arquivos durante a implementação.

## 1. Objetivo

O escritório quer que o filtro "Situação" da lista de atividades fale a língua do dia a dia. O pedido do Jonas trouxe
"Em andamento", "Suspensas" e "Canceladas" ao lado das situações que já existem. O dono do produto decidiu:

- "Direcionada" passa a se chamar **Em andamento** em todo o sistema. "Criada" continua: é como a Diretoria acha o que
  ainda falta distribuir.
- **Suspensa** e **Cancelada** entram como situações novas da atividade, cada uma com a sua ação e com motivo no
  histórico. Hoje a única saída para uma atividade que parou ou deixou de ser necessária é excluí-la, e com isso se
  perdem o registro e o histórico.

### Critérios de sucesso

- Nenhuma tela, etiqueta, filtro, histórico ou mensagem mostra mais "Direcionada" como situação. A única exceção são os
  registros de auditoria gravados antes da mudança, que guardam o nome antigo (seção 9).
- A Diretoria suspende, retoma, cancela e reativa uma atividade. O motivo fica no histórico e é obrigatório em tudo,
  menos ao retomar.
- Retomar e reativar levam a atividade de volta à situação de trabalho em que ela estava antes de parar. Valem para
  isso todos os casos, inclusive a atividade cancelada enquanto estava suspensa. As partes dos responsáveis voltam como
  estavam.
- Uma atividade suspensa ou cancelada nunca aparece como atrasada nem conta entre as atrasadas.
- Os responsáveis da Produção veem, no histórico, a suspensão, o cancelamento e os motivos, como já veem os de
  devolução e de reabertura.
- O cliente vê a suspensa como "Em andamento" e a cancelada como "Cancelada", no Andamento e na solicitação. Se a
  atividade é reativada, ele volta a ver "Em andamento".
- As regras "em aberto" e "não encerrada" existem cada uma num lugar só do domínio. As issues #11 e #12 as
  reaproveitam.
- `/atividades?situacao=<valor>` abre a lista já filtrada, inclusive pelo grupo `em-aberto`, de que a #12 depende.

### Fora do escopo

- Suspensão automática quando o processo vinculado é marcado como "Suspenso".
- Os lembretes de prazo (#11) e os quadros da tela inicial (#12).
- Outros parâmetros de URL na lista (só atrasadas, responsável, prazo hoje). A #12 os acrescenta no mesmo padrão, se
  precisar.
- Reescrever a URL quando o usuário troca o filtro: o endereço é só uma porta de entrada.
- Data de suspensão ou de cancelamento como coluna. Ela fica no histórico.
- Prazo máximo de suspensão.
- Mostrar ao cliente o motivo ou a data do cancelamento.
- Criar outra atividade a partir de uma solicitação cuja atividade foi cancelada. Para isso, reativa-se a atividade ou
  exclui-se, como hoje.
- Cancelar uma atividade concluída. Reabre-se antes, por decisão do dono do produto.

## 2. Decisões

| Tema | Decisão |
|---|---|
| "Em andamento" | É a situação `Direcionada` com outro nome. O membro do enum passa a `EmAndamento`, e o valor gravado continua 2 |
| "Criada" | Continua como situação e como opção do filtro |
| Suspensa e Cancelada | Situações novas do enum, `Suspensa = 8` e `Cancelada = 9` |
| Quem faz | Só a Diretoria, por decisão manual: suspender, retomar, cancelar e reativar |
| Motivo | Obrigatório para suspender, cancelar e reativar; opcional para retomar. Fica no histórico, visível a quem vê a atividade |
| Volta | Retomar e reativar levam à **última situação em aberto** registrada no histórico (seção 3). Reativar uma cancelada que estava suspensa leva direto à situação de trabalho, sem passar por Suspensa |
| Prazo | A suspensa e a cancelada não ficam atrasadas. Retomar e reativar pedem a data de entrega, que já vem com a data que a atividade tem, e avisam quando essa data já passou |
| Concorrência | Retomar e reativar enviam a versão que o usuário viu, porque gravam a data de entrega vinda de formulário. Suspender e cancelar seguem o molde de reabrir, sem versão |
| "Todas" e o total | Incluem as canceladas |
| Portal do cliente | A suspensa aparece como "Em andamento"; a cancelada, como "Cancelada" |
| Diretoria na solicitação | Continua "Distribuída" mesmo com a atividade cancelada |
| Excluir | Continua. Excluir é para o que foi criado por engano; cancelar guarda o registro e o histórico |
| Filtro pela URL | `?situacao=` com um valor por situação e o grupo `em-aberto` (seção 7) |
| Banco | Sem migration: a situação é gravada como inteiro, e a situação de volta sai do histórico |

### Abordagens consideradas

1. **"Em andamento" como agrupamento só no filtro** (Criada + Direcionada), sem situação nova. É barato, mas o dono do
   produto quer o nome novo em todo o sistema e quer Criada à parte. Descartada.
2. **Suspensa como marcador ao lado da situação** (a atividade continua "Em andamento" e ganha uma marca de suspensa).
   Preservaria a situação sem ler o histórico, mas tem três custos: o filtro "Suspensa" ficaria sobreposto aos outros;
   todas as regras (em aberto, atrasada, ações) teriam de olhar dois campos; e o histórico não registraria a suspensão.
   Também exige migration. Descartada.
3. **Situações novas no fluxo, com a volta lida no histórico** (escolhida). Segue o modelo do fluxo que já existe: toda
   mudança é uma transição com linha no histórico. Sem migration.
4. **Guardar a situação de volta numa coluna.** É mais explícito, mas duplica o que o histórico já guarda e exige
   migration. Descartada, porque a regra da seção 3 é determinística e coberta por teste com recarga do banco.

## 3. Domínio

### `StatusAtividade`

```
Criada = 1, EmAndamento = 2 (antes Direcionada), Feita = 3, ParaCorrecao = 4, Corrigida = 5,
Concluida = 6, Reaberta = 7, Suspensa = 8, Cancelada = 9
```

Os valores gravados não mudam. As linhas antigas com 2 passam a ser lidas como `EmAndamento` sem nenhuma conversão.

### Os dois conjuntos (regra central)

Os dois conjuntos ficam definidos no domínio, cada um num lugar só, e servem tanto em memória quanto em consulta do EF.
Sugestão de forma: uma lista estática de cada conjunto, que o EF traduz em `IN`, e um método de extensão sobre
`StatusAtividade` (`EstaEmAberto()`, `EstaEncerrada()`). Os nomes finais ficam a critério de quem implementa.

| Conjunto | Situações | Quem usa |
|---|---|---|
| **Em aberto** | `Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida`, `Reaberta` | Atrasada (`Atividade.EstaAtrasada`, `AtividadeRepositorio.SoAtrasadas`); de onde se pode suspender; o destino de retomar e reativar; o grupo `em-aberto` da URL e de `ListarAtividades`; a #11 (lembretes) e a #12 ("em aberto", "pendentes") |
| **Não encerrada** (em aberto + `Suspensa`; ou seja, nem `Concluida` nem `Cancelada`) | as seis acima e `Suspensa` | De onde se pode cancelar; `PodeTrocarRevisor`; `ContadorDePendencias` (partes pendentes e revisões); o rosto "Em andamento" do Andamento do portal; a precedência da situação da solicitação para o cliente |

**Atrasada** passa a ser "em aberto **e** `DataEntrega` anterior a hoje (data do escritório)". Isso substitui "status
diferente de `Concluida`". A lista e o contador de atrasadas usam a mesma regra, como hoje.

O aviso de inativação de usuário chama hoje de "revisões em aberto" o que é "não encerrada". Para não confundir com o
conjunto "em aberto":

- O texto passa a "revisão pendente" / "revisões pendentes", no mesmo tom de "parte pendente".
- A propriedade `PendenciasDoUsuario.RevisoesEmAberto` passa a `RevisoesPendentes`.

### Fluxo de status

As transições que já existem continuam, com `Direcionada` lida como `EmAndamento`. Entram estas:

| De | Para | Gatilho | Quem |
|---|---|---|---|
| Situação em aberto | `Suspensa` | Suspender, com motivo | Diretoria |
| `Suspensa` | A situação de volta | Retomar, com a data de entrega e motivo opcional | Diretoria |
| Situação não encerrada (em aberto ou `Suspensa`) | `Cancelada` | Cancelar, com motivo | Diretoria |
| `Cancelada` | A situação de volta | Reativar, com a data de entrega e motivo | Diretoria |

```mermaid
stateDiagram-v2
    [*] --> Criada
    Criada --> EmAndamento
    EmAndamento --> Feita
    Feita --> Concluida
    Feita --> ParaCorrecao
    ParaCorrecao --> Corrigida
    Corrigida --> Concluida
    Corrigida --> ParaCorrecao
    Concluida --> Reaberta
    Reaberta --> Feita
    state "Em aberto (Criada, EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta)" as Aberta
    Aberta --> Suspensa: suspender
    Suspensa --> Aberta: retomar (situação de volta)
    Aberta --> Cancelada: cancelar
    Suspensa --> Cancelada: cancelar
    Cancelada --> Aberta: reativar (situação de volta)
```

### Situação de volta

- **Regra.** A situação de volta é o `StatusNovo` da linha mais recente do histórico (a de maior `Ordem`) cujo
  `StatusNovo` está em aberto. Ela só existe enquanto a atividade está `Suspensa` ou `Cancelada`; nas outras
  situações é nula.
- **Por que funciona.**
  - A primeira linha de toda atividade é `Criada`, que está em aberto, então sempre há uma linha que serve.
  - Suspensa e Cancelada nunca contam como volta.
  - Por isso a cadeia suspensa → cancelada → reativada leva direto à situação de trabalho de antes da suspensão, como
    o dono do produto pediu.
  - Também não importa o que `Transicionar` grava como `StatusAnterior`: a linha de reativação, por exemplo, guarda
    `Cancelada → X`, e a regra continua escolhendo X.
- **Ordem.** "Mais recente" é sempre a maior `Ordem`, nunca a posição na coleção. `ObterPorIdAsync` carrega o
  histórico sem ordenar.
- **Defeito.** Sem nenhuma linha em aberto, a situação é inconsistente e não é validação: `InvalidOperationException`.
- **Onde aparece.** O domínio expõe a regra como propriedade (sugestão: `Atividade.SituacaoDeVolta`, um
  `StatusAtividade?`). `AtividadeDetalhe` leva o valor, para as telas de retomar e reativar mostrarem "Volta para:
  <situação>".

### Métodos novos em `Atividade`

Assinaturas sugeridas, no padrão de `Reabrir`:

- `Suspender(string motivo, DateTime agoraUtc, Guid? atorId)`
- `Retomar(DateOnly? dataEntrega, string? motivo, DateTime agoraUtc, Guid? atorId)`
- `Cancelar(string motivo, DateTime agoraUtc, Guid? atorId)`
- `Reativar(DateOnly? dataEntrega, string motivo, DateTime agoraUtc, Guid? atorId)`

### Regras

- **Motivo.** Suspender, cancelar e reativar usam a validação de motivo que já existe: obrigatório ("Informe o
  motivo.") e com até `AtividadeHistoricoStatus.TamanhoMaximoMotivo` caracteres. Retomar aceita motivo vazio, gravado
  como nulo; se vier preenchido, vale o mesmo limite.
- **Situação errada.** Cada ação recusa a situação que não é a sua, com `ExcecaoDeDominio`:
  - "Só uma atividade em aberto pode ser suspensa."
  - "Só uma atividade suspensa pode ser retomada."
  - "Só uma atividade em aberto ou suspensa pode ser cancelada." (Concluída e Cancelada caem aqui.)
  - "Só uma atividade cancelada pode ser reativada."
- **Data de entrega ao retomar e ao reativar.**
  - O valor informado substitui `DataEntrega`.
  - É obrigatório quando a atividade tem responsáveis, com a mensagem da regra geral abaixo. Sem responsáveis (volta
    para `Criada`), pode ficar vazio.
  - Data passada é aceita, como na edição: a atividade volta já atrasada, e a tela avisa antes (seção 7).
  - A troca de data entra na auditoria de alterações da entidade.
- **Data de entrega obrigatória (regra geral).** Hoje o teste é "status diferente de `Criada`". Com as situações
  novas, esse teste erraria: editar uma atividade suspensa a partir de `Criada` passaria a exigir data.
  - Nova regra: **a data de entrega é obrigatória sempre que a atividade tem responsáveis.** Para as situações
    antigas dá o mesmo resultado, porque só `Criada` fica sem responsáveis.
  - A mensagem de `Validar` passa a ser "A data de entrega é obrigatória depois que a atividade recebe responsáveis."
  - A de `DefinirResponsaveis` ("Informe a data de entrega antes de direcionar a atividade.") passa a ser "Informe a
    data de entrega antes de definir os responsáveis."
- **Partes preservadas.**
  - As quatro ações não mexem nas partes nem em `VersaoDasPartes`. Cada uma grava exatamente uma transição.
  - O avanço automático (`AvancarSeTodosConcluiram`) não é chamado por elas.
  - Não há caso alcançável em que a situação de volta tenha todas as partes concluídas e devesse avançar: nas
    situações que aguardam partes, a última conclusão já avança na hora.
- **`ConcluidaEm`.** Nenhuma das quatro ações sai de `Concluida` nem leva a ela, e `Transicionar` já mantém nulo fora
  de `Concluida`.
- **Enquanto suspensa ou cancelada:**
  - Concluir parte, aprovar, devolver e alterar responsáveis ficam recusados pelas regras atuais: `AguardaPartes`,
    `AguardaRevisao` e `PodeAlterarResponsaveis` só listam situações em aberto.
  - Editar, comentar, enviar documento e excluir continuam permitidos, como em qualquer situação.
  - Trocar o revisor vale enquanto a atividade não está encerrada. `PodeTrocarRevisor` passa a usar "não encerrada",
    com a mensagem "O revisor não pode ser trocado em atividade concluída ou cancelada."
- **Mensagens que citam "direcionada" como situação** passam a dizer "em andamento":
  - "Os responsáveis só podem ser alterados enquanto a atividade está criada, em andamento, em correção ou reaberta."
  - "A parte só pode ser concluída enquanto a atividade está em andamento, em correção ou reaberta."
  - "Direcionamento" (a orientação dada a cada responsável) é outra coisa e não muda.

## 4. Casos de uso

### Novos (Application/Atividades)

| Requisição | Campos | Versão |
|---|---|---|
| `SuspenderAtividade` | `Id`, `Motivo` | Não envia (molde de `ReabrirAtividade`) |
| `RetomarAtividade` | `Id`, `DataEntrega`, `Motivo` (anulável), `VersaoEsperada` | Envia; versão diferente da atual dá `Conflito` (`AcessoAAtividade.Alterada`), como em `SalvarAtividade` |
| `CancelarAtividade` | `Id`, `Motivo` | Não envia |
| `ReativarAtividade` | `Id`, `DataEntrega`, `Motivo`, `VersaoEsperada` | Envia |

Todos seguem o mesmo padrão:

- Sem Diretoria: `AcessoNegado` ("Acesso negado.").
- Atividade inexistente: `NaoEncontrado` (`AcessoAAtividade.NaoEncontrada`).
- `ExcecaoDeDominio` vira `Validacao` com a mensagem do domínio.
- `ExcecaoDeConflito` e `ExcecaoDeConcorrencia` viram `Conflito` (`AcessoAAtividade.Alterada`).
- Usam `IRelogio.AgoraUtc` e o ator como autor da linha do histórico.
- Nenhum é aberto ao cliente. O teste do portão do cliente cobre isso, porque percorre todas as requisições.

### Mudanças nos que existem

- **`ObterAtividade`**:
  - `AcoesDaAtividade` ganha quatro ações:
    - `Suspender` = Diretoria e em aberto.
    - `Retomar` = Diretoria e `Suspensa`.
    - `Cancelar` = Diretoria e não encerrada.
    - `Reativar` = Diretoria e `Cancelada`.
  - `TrocarRevisor` passa a usar o novo `PodeTrocarRevisor`. `ConcluirMinhaParte` troca `Direcionada` por
    `EmAndamento`.
  - `AtividadeDetalhe` ganha `SituacaoDeVolta` (`StatusAtividade?`), que vai para quem vê a atividade.
- **`ListarAtividades`**:
  - Ganha `Grupo` (`GrupoDeSituacao?`, padrão nulo), que filtra por um conjunto: `EmAberto` ou `NaoEncerradas`. Valor
    fora do enum responde `Validacao` ("Filtro inválido.").
  - Combinado com `Status`, valem os dois (E). A tela nunca manda os dois juntos.
  - `FiltroDeAtividades` ganha o mesmo campo, e o `Detalhe` da auditoria passa a incluí-lo.
- **`AtividadeRepositorio`**:
  - `SoAtrasadas` usa "em aberto", e `ListarAsync` aplica o `Grupo`.
  - `ContarAsync`: o total do escopo continua contando todas as situações, inclusive canceladas. As atrasadas seguem a
    regra nova.
- **`ContadorDePendencias`** (o aviso ao inativar um usuário):
  - Partes pendentes = parte com `ConcluidoEm` nulo em atividade não encerrada. Para as situações antigas dá o mesmo
    resultado: em `Criada` não há partes, e em `Feita`, `Corrigida` e `Concluida` não há parte pendente. A suspensa
    passa a contar, porque vai voltar.
  - Revisões = revisor em atividade não encerrada.
- **Andamento do portal** e **situação da solicitação para o cliente**: seção 6.
- **Produtividade**: nada muda. Só a `Concluida` conta.
- **Agenda**: nada muda.
  - O evento continua podendo ser vinculado a uma atividade em qualquer situação (`Evento.AtividadeId`).
  - A busca de atividade do formulário de evento (`ListarAtividades` com `Busca`) continua trazendo todas as
    situações, cada uma com a sua etiqueta.
  - O vínculo de um evento com uma atividade que é suspensa ou cancelada fica como está.

## 5. O nome "Em andamento" na equipe e no portal

**O conflito de nomes.** Depois desta mudança, "Em andamento" passa a ter dois sentidos:

- **Na equipe** (Diretoria e Produção), é uma situação só: a antiga Direcionada.
- **No portal do cliente**, já é, desde a fase 8, o rosto simplificado de tudo que não está encerrado: Criada,
  EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta e, agora, Suspensa.

**Por que dá para conviver.** O cliente nunca vê as situações internas, e a equipe não abre as páginas do portal (a
guarda de rotas as esconde). Nenhuma tela mostra os dois sentidos ao mesmo tempo. O dono do produto decidiu que a
suspensa continua "Em andamento" para o cliente, e isso confirma o sentido amplo no portal.

**O que fica escrito.** As specs registram a diferença, e o código mantém os dois enums separados:
`StatusAtividade.EmAndamento` (interno) e `SituacaoDoAndamento.EmAndamento` (portal). O comentário de
`SituacaoDoAndamento` diz que ela agrupa as situações não encerradas.

**Risco aceito.** Numa conversa com o escritório, o "em andamento" do cliente pode ser uma atividade "Feita" ou
"Suspensa" para a equipe.

Alternativa descartada: dar outro nome ao rosto do portal. Trocaria um texto que os clientes já conhecem, sem pedido
deles.

## 6. Portal do cliente

- **`SituacaoDoAndamento`** ganha `Cancelada = 3`. `Andamento.SituacaoDe` devolve `Concluida` para `Concluida`,
  `Cancelada` para `Cancelada` e `EmAndamento` para as não encerradas.
- **Totais.** `AndamentoDoCliente` ganha o total `Canceladas`. O total `EmAndamento` passa a contar só as não
  encerradas. A validação de `ListarMeuAndamento` ("Situação inválida.") passa a aceitar as três situações.
- **Ordem da lista**:
  1. As em andamento, da criação mais recente para a mais antiga.
  2. As concluídas, da conclusão mais recente para a mais antiga.
  3. As canceladas, da criação mais recente para a mais antiga.

  O desempate final continua pelo identificador. A data de conclusão só vai com `Concluída`. A cancelada não leva
  data.
- **Tela Andamento.**
  - O chip "Canceladas · N" aparece quando o cliente tem ao menos uma cancelada, ou quando esse é o filtro aplicado.
  - O subtítulo ganha " · N canceladas" só quando N > 0.
- **Início do cliente.** Continua com os dois totais (Em andamento e Concluídas). A cancelada não entra em nenhum dos
  dois.
- **Situação da solicitação para o cliente.** A precedência passa a ser:
  1. Atividade viva `Concluida`: "Concluída".
  2. Atividade viva `Cancelada`: "Cancelada".
  3. Atividade viva não encerrada: "Em andamento".
  4. Sem atividade viva e com cancelamento do cliente: "Cancelada".
  5. Senão: "Aguardando análise".

  Vale na lista (a expressão no banco, em `SolicitacaoRepositorio`) e na ficha (`ObterMinhaSolicitacao`). Reativada a
  atividade, a solicitação volta sozinha a "Em andamento", porque a situação é calculada e não gravada. A ficha
  continua mostrando o título da atividade vinculada. O filtro "Cancelada" das solicitações do cliente passa a incluir
  as de atividade cancelada.
- **Diretoria.** A solicitação cuja atividade foi cancelada continua "Distribuída".
- **Etiqueta "Cancelada".** Usa a classe nova `aj-etiqueta--cancelada` nos três lugares onde aparece: na atividade
  (equipe), na situação para o cliente (`RotulosDeSolicitacao.Etiqueta(SituacaoParaOCliente)`, que hoje cai no padrão
  `aj-etiqueta--criada`) e na solicitação cancelada vista pela Diretoria (`Etiqueta(SituacaoDaSolicitacao)`, idem).
  Cada switch passa a ter o caso `Cancelada` explícito.

## 7. Telas

### Lista de atividades (`/atividades`)

- **Seletor "Situação"** (barra do desktop e painel de filtros), nesta ordem: Todas, **Em aberto**, Criada, Em
  andamento, Suspensa, Cancelada, Reaberta, Para correção, Corrigida, Feita, Concluída.
  - A ordem vem de uma lista explícita e não segue mais a ordem do enum.
  - Os rótulos ficam no singular, iguais às etiquetas.
  - "Em aberto" é proposta minha, a confirmar com o dono do produto (seção 13). Sem essa opção, quem chegasse pelo
    atalho da #12 veria uma lista filtrada sem nada no seletor que a explique ou deixe desfazer.
- **"Todas"** mostra todas as situações, inclusive suspensas e canceladas.
- **Chips**:
  - Tablet: Em andamento, Feitas, Para correção, Corrigidas, Concluídas.
  - Mobile: Em andamento, Feitas, Para correção, Concluídas.

  É o "Direcionadas" de hoje com o nome novo. Os demais ficam só no seletor.
- **Rótulos.** `RotulosDeAtividade.Status` dá "Em andamento", "Suspensa" e "Cancelada". `SituacaoNoPlural` dá "Em
  andamento", "Suspensas" e "Canceladas".
- **Modelo do filtro na tela.** A situação escolhida deixa de ser `StatusAtividade?` e passa a ser um valor de filtro
  que é "todas", "em aberto" ou uma situação. Ele vira `Status` ou `Grupo` na consulta.
- **Valores da URL.** O mapeamento entre o valor da URL e esse filtro fica num lugar só (`RotulosDeAtividade` ou um
  irmão), nos dois sentidos, para a #12 montar os links sem repetir texto. Valores: `em-aberto`, `criada`,
  `em-andamento`, `suspensa`, `cancelada`, `reaberta`, `para-correcao`, `corrigida`, `feita` e `concluida`.
- **Filtro pela URL (`?situacao=`)**:
  - Hoje a página carrega em `OnInitializedAsync`. A carga da lista passa para `OnParametersSetAsync`: ela acontece na
    primeira vez e sempre que o valor de `situacao` muda; uma nova renderização com o mesmo valor não recarrega.
    `OnInitializedAsync` continua com o ator e a lista de usuários. Não pode haver carga dupla na abertura.
  - Com valor válido, o filtro vai para os campos e para o aplicado: o seletor mostra a escolha, e o chip
    correspondente fica pressionado quando existe.
  - Sem o parâmetro, ou com valor desconhecido, abre com "Todas". O valor desconhecido não gera erro.
  - Uma navegação que **muda** o valor (inclusive para "sem parâmetro", como o clique no menu "Atividades") equivale a
    abrir a tela de novo:
    - busca, responsável, revisor e "só atrasadas" voltam a vazio;
    - a situação passa a ser a da URL, na página 1;
    - o painel de filtros fecha;
    - o recado que estava na tela é descartado.

    Navegar para o mesmo endereço em que já se está não muda nada.
  - A tela não reescreve a URL quando o usuário troca o filtro.
  - Vale igual para a Produção, dentro do escopo dela (as atividades em que é responsável).
- **Contador.** O subtítulo ("N atividades · M atrasadas") conta o escopo, com as canceladas no total. As atrasadas
  seguem a regra nova.

### Ficha da atividade

- **Ação principal.** Na `Suspensa`, é **Retomar** (abre o diálogo; veja o desvio em "Telas novas de motivo"). Na `Cancelada`, é **Reativar**
  (idem). Ficam no lugar e no estilo de "Reabrir" (botão secundário). As regras do servidor não
  deixam valer junto nenhuma outra ação principal.
- **Faixa de ações de cadastro.** Entram **Suspender** e **Cancelar atividade**, que abrem o diálogo,
  como botões fantasma depois de "Ver solicitação" e antes de Excluir. No tablet, os dois ficam num "Mais ações" da faixa
  (desvio de 2026-12-14).
  - No menu "Mais ações" do mobile, aparecem na mesma ordem, antes de Excluir.
  - O texto "Cancelar atividade" evita a confusão com os botões "Cancelar" das confirmações.
- **Produção.** Vê a etiqueta, o histórico e os motivos, sem nenhuma das quatro ações.
- **Etiqueta e histórico.** A etiqueta e o ponto do histórico usam as classes novas. O histórico mostra "Em andamento
  → Suspensa" e o motivo pela regra atual (`TextosDeAtividade.Mudanca` e `aj-historico__motivo`).

### Telas novas de motivo

> **Desvio de 2026-12-14, a pedido do usuário depois da conferência no navegador.** As quatro mudanças de situação não
> têm mais tela própria. Elas abrem um diálogo sobre a ficha, pelo princípio 1 da
> [Constituição da aplicação](../../principios-da-aplicacao.md): ação simples abre um modal, e tela nova fica só para
> cadastro amplo. O que vale agora:
>
> - **Sem rotas.** `/atividades/{id}/suspender`, `/retomar`, `/cancelar` e `/reativar` saíram e respondem "Página não
>   encontrada". Não há rota nova. Os parâmetros `?de=` e `?produtor=` deixam de importar, porque a pessoa não sai da ficha.
> - **Diálogo.** É o componente `Dialogo` (`aj-dialogo` no design system), um `<dialog>` aberto com `showModal()`.
>   - O título ("Suspender atividade" e os demais) é o nome acessível, e o título da atividade fica como ajuda no corpo.
>   - O foco vai ao primeiro campo ao abrir e fica preso no diálogo.
>   - Esc, "Voltar" e o botão de fechar fecham sem gravar, e o foco volta ao botão que abriu. O Esc vale com o foco em
>     qualquer lugar, porque chega pelo `cancel` do `<dialog>`.
>   - O "voltar" do aparelho ou do navegador fecha só o diálogo, e a pessoa continua na ficha, como no "Voltar" do
>     diálogo. Ao abrir, o diálogo põe no histórico uma entrada com a mesma URL; o voltar a consome. Fechado de outro
>     jeito, a entrada sai do histórico.
>   - Durante o envio, nada fecha o diálogo. O Esc e o voltar são ignorados, e a entrada do histórico volta na hora,
>     então dois toques rápidos no voltar não saem da ficha. Se o navegador fechar a caixa sozinho (o Esc repetido),
>     ela abre de novo sempre que o diálogo continua aberto para a tela. O `cancel` que vem antes desse fechamento já
>     pediu para fechar, e a tela fecha se puder.
>   - Limitações conhecidas: recarregar a página ou ir para outra tela com o diálogo aberto deixa a entrada dele no
>     histórico (um voltar a mais na mesma tela). Uma tela com `NavigationLock` não deve usar o diálogo, porque o
>     Blazor desfaz a navegação pelo índice da entrada, que é o mesmo da tela. A restauração de rolagem do
>     `history.back()` ao fechar não foi conferida no celular.
>   - Enquanto a ficha relê a atividade depois do diálogo, os botões dela ficam travados.
>   - No celular, o diálogo ocupa a tela, com os botões no rodapé.
> - **Campos, regras, textos, recados e versão esperada.** Os mesmos de antes.
>   - O motivo opcional ao retomar aparece como "Motivo" com o complemento "(opcional)".
>   - A versão enviada é a de quando o diálogo abriu.
> - **Resultado.** Ao gravar, o diálogo fecha, a ficha relê a atividade e mostra o recado no aviso de sucesso do topo.
> - **Recusa.** Um erro ou um conflito aparece dentro do diálogo, com o que foi digitado. Ao fechar depois de uma
>   recusa, a ficha relê a atividade, e um novo envio usa a versão nova.
> - **"Cancelar atividade" é destrutivo.** O botão de confirmar usa `aj-botao--secundario aj-botao--destrutivo`, o
>   destrutivo do design system para barras de ação.
> - **Tablet.** Na faixa da ficha, Suspender e Cancelar atividade vão para um "Mais ações" (`MenuDeAcoes`), como no
>   celular. Excluir continua com o ícone no fim da faixa. Assim, as sete ações da Feita com a Diretoria revisora cabem
>   numa linha a 834 px. O desktop continua com os botões fantasma na faixa.
> - **Sem aviso de ação que não vale mais.** O aviso "Esta atividade não permite mais essa ação." saiu, porque a ficha
>   só mostra o botão da ação que a atividade permite. Se a atividade mudou nesse meio-tempo, a recusa do servidor
>   aparece no diálogo.
>   Devolver e reabrir (#15), como a edição de responsáveis (#10), mantêm a releitura ao abrir e esse aviso, de
>   propósito: as duas ações não mandam versão, e `ReabrirPartes` ignora em silêncio um responsável acrescentado depois
>   da carga. A ficha passa a ter os dois modos: os diálogos de situação abrem com o `_detalhe`, e os de responsáveis
>   com releitura (emenda de 2026-12-14, issue #15).
>
> O texto abaixo é o da primeira versão. Onde ele fala em tela, cabeçalho de detalhe, barras de ação ou rota, vale o
> desvio acima.

- **Suspender e cancelar.**
  - Cabeçalho de detalhe com o título da atividade, campo "Motivo" obrigatório e as barras de ação nas três visões,
    como em `MotivoComResponsaveis`, sem escolha de responsáveis.
  - Botões: "Suspender" e "Cancelar atividade".
  - Ao gravar, volta para a ficha com o recado "Atividade suspensa." ou "Atividade cancelada.".
- **Retomar e reativar.**
  - Os mesmos elementos, mais a linha "Volta para: <situação>" (de `SituacaoDeVolta`) e o campo "Data de entrega",
    preenchido com a `DataEntrega` que a atividade tem (vazio se ela não tem).
  - Enquanto a data no campo é anterior a hoje (data do escritório), aparece um aviso de atenção: "Esta data já
    passou: a atividade volta atrasada."
  - A data é obrigatória quando a atividade tem responsáveis. O motivo é opcional ao retomar e obrigatório ao reativar.
  - A tela envia a versão carregada. No conflito, mostra a mensagem de `AcessoAAtividade.Alterada`, como o formulário
    de edição.
  - Botões: "Retomar" e "Reativar". Recados: "Atividade retomada." e "Atividade reativada.".
- Se a atividade já não permite a ação, aparece o aviso de hoje: "Esta atividade não permite mais essa ação."
- Os parâmetros de volta `?de=` e `?produtor=` seguem o padrão das telas de devolver e reabrir. Essas telas viraram modal: o padrão é o dos endereços antigos, que levam a origem à ficha (emenda de 2026-12-14, issue #15).
- Quem implementa decide se generaliza `MotivoComResponsaveis` ou cria um componente irmão. O comportamento acima é o
  que vale.

### Etiquetas e cores (design system)

`tokens.css` e `componentes.css` são cópias geradas do artifact do design system e não se editam à mão. A mudança se
faz primeiro no artifact e depois é copiada, como em `8eefe94`. Se o artifact não estiver acessível na sessão da
implementação, isso é pré-requisito do plano: as tarefas que dependem das classes novas esperam.

- **Em andamento.**
  - `ClasseDaEtiqueta(EmAndamento)` = `andamento`: a classe `aj-etiqueta--andamento` já existe, com as cores da
    antiga direcionada.
  - Entra `aj-historico__ponto--andamento`.
  - Saem `aj-etiqueta--direcionada` e `aj-historico__ponto--direcionada`.
  - Os tokens `--situacao-direcionada-*` também são usados por `aj-avatar--azul` e `aj-documento__icone--texto`. Se
    forem renomeados para `--situacao-andamento-*`, essas duas classes mudam junto. Renomear é opcional.
- **Suspensa.** Tokens `--situacao-suspensa-fundo: #E5E9EC` e `--situacao-suspensa-texto: #3D4F5C` (ardósia,
  contraste de cerca de 7,0:1). Classes `aj-etiqueta--suspensa` e `aj-historico__ponto--suspensa`.
- **Cancelada.** Tokens `--situacao-cancelada-fundo: #ECE7E7` e `--situacao-cancelada-texto: #6B4B4B` (cinza avinhado,
  contraste de cerca de 6,3:1). Classes `aj-etiqueta--cancelada` e `aj-historico__ponto--cancelada`.

## 8. Persistência

- Não há migration. `Status`, `StatusAnterior` e `StatusNovo` são gravados como inteiro (`HasConversion<int>`). Os
  valores 8 e 9 são novos, e o 2 só muda de nome no código.
- O índice em `Status` serve aos filtros por situação e aos conjuntos (`IN`).
- `ObterPorIdAsync` já carrega o histórico, sem ordem. A situação de volta ordena por `Ordem` (seção 3).

## 9. Auditoria

- **Ações novas.** As quatro alteram a atividade e entram na auditoria de alterações como qualquer gravação: `Status`
  e, ao retomar e ao reativar, `DataEntrega`. O histórico da atividade continua sendo o dado de negócio, com o motivo.
- **Nome antigo nos registros.** O interceptor grava enum pelo nome do membro (`AuditoriaInterceptor`, `Valor`: `Enum
  e => e.ToString()`). Os registros anteriores à mudança dizem `"Direcionada"`, e os novos, `"EmAndamento"`. Nada é
  reescrito: é a exceção registrada nos critérios de sucesso.
- **Listagem.** `ListarAtividades` continua registrando `Listou`, agora com `Grupo` no `Detalhe`.

## 10. Emendas às specs anteriores

### `2026-10-06-modelagem-dominio-design.md`, seção 8

- **Campos da atividade**:
  - `DataEntrega`: "Obrigatória sempre que a atividade tem responsáveis (a partir de `EmAndamento`); ao retomar ou
    reativar, é informada de novo."
  - `Status`: "Enum `StatusAtividade` (ver fluxo). Valores gravados: `Criada` 1, `EmAndamento` 2 (até 2026-12-14
    chamada `Direcionada`), `Feita` 3, `ParaCorrecao` 4, `Corrigida` 5, `Concluida` 6, `Reaberta` 7, `Suspensa` 8,
    `Cancelada` 9."
  - `RevisorId`: "obrigatório a partir de `EmAndamento`".
- **Fluxo de status**: trocar `Direcionada` por `EmAndamento` na tabela, no diagrama e nas regras; acrescentar as
  quatro transições, o diagrama novo, os dois conjuntos e a regra da situação de volta da seção 3.
- **Regras do fluxo**:
  - Substituir "Não existe status de cancelamento. Atividade criada por engano é excluída logicamente pela Diretoria."
    por: "A Diretoria suspende (em aberto) e cancela (não encerrada) uma atividade, com motivo, e a retoma ou reativa
    com a data de entrega. Ela volta à última situação em aberto do histórico. Excluir continua valendo para a
    atividade criada por engano. Concluída não se cancela: reabre-se antes."
  - Atrasada: "'Atrasada' não é status. É uma condição calculada: `DataEntrega` anterior à data atual em atividade em
    aberto (nunca `Concluida`, `Suspensa` ou `Cancelada`)."
  - Linha 440: "Depois de direcionada" → "Depois de receber responsáveis".
  - Linha 444, sobre edições simultâneas: "Editar, definir responsáveis, trocar o revisor, excluir, retomar e reativar
    enviam a versão que o usuário estava vendo."
- **Permissões**:
  - Acrescentar "Suspender, retomar, cancelar e reativar | Diretoria".
  - "Incluir e remover responsáveis" passa a citar `EmAndamento`.
  - "Trocar revisor | Diretoria, enquanto a atividade não está encerrada (nem `Concluida` nem `Cancelada`) (...)".
  - Linha 468: "Quem vê a atividade vê também o histórico, com os motivos de devolução, reabertura, suspensão,
    retomada, cancelamento e reativação."
- **Andamento**:
  - "A situação tem três faces: `Concluída` quando o status é `Concluida`; `Cancelada` quando é `Cancelada`; `Em
    andamento` nas não encerradas (`Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida`, `Reaberta`,
    `Suspensa`). O `Em andamento` do portal agrupa várias situações internas e não é a situação `EmAndamento` da
    equipe."
  - Os totais passam a três.
  - Linha 495: "um valor fora das três situações".
  - Ordem: canceladas por último, da criação mais recente.
  - Linha 499: acrescentar "motivos de suspensão, retomada, cancelamento e reativação" ao que não chega ao cliente.
- **Solicitações do cliente** (a frase dos quatro valores): "'Concluída' e 'Cancelada' vêm da atividade viva vinculada
  quando ela está concluída ou cancelada; com outra atividade viva, 'Em andamento'; sem atividade viva, vale a da
  própria solicitação. A Diretoria continua vendo 'Distribuída' com a atividade cancelada."

### `2026-10-08-portal-do-cliente-design.md`

- Linha 32 (tabela de decisões, Andamento): "Lista de atividades com situação simplificada: 'Em andamento',
  'Concluída' ou 'Cancelada'".
- Seção 5:
  - A linha "Situação:" recebe a redação das três faces.
  - Linha 191: os três totais.
  - Ordem e "um valor fora das três situações".
  - Linha 194: os motivos novos entre o que não chega ao cliente.

### `2026-11-13-solicitacoes-do-cliente-design.md`

- Linha 41 (decisões): "Situação mostrada ao cliente | A do andamento do portal: 'Em andamento', 'Concluída' ou
  'Cancelada'".
- Linha 119 (`ListarMinhasSolicitacoes`): "Em andamento", "Concluída" e "Cancelada" também vêm da atividade viva
  vinculada, pela precedência da seção 6 desta spec.
- Linha 207 (situação mostrada): manter os quatro valores e acrescentar que "Cancelada" também vale para a atividade
  vinculada cancelada.
- Linhas 363-364 ("Feito na A"): acrescentar uma nota datada de 2026-12-14 com a precedência nova. O registro
  histórico não é reescrito.

## 11. Testes

### Domínio (unitários)

- Cada ação a partir de cada situação permitida e a recusa em cada uma das outras. Concluída não se suspende nem se
  cancela.
- Situação de volta:
  - A partir de cada situação em aberto, suspender e retomar volta a ela.
  - Suspensa → cancelada → reativada volta à situação de antes da suspensão, e não a `Suspensa`.
  - Suspensa → retomada → suspensa de novo → cancelada → reativada volta à mais recente em aberto.
  - Com o histórico fora de ordem na coleção, a regra usa `Ordem`.
  - Sem linha em aberto, `InvalidOperationException`.
  - `SituacaoDeVolta` é nula fora de Suspensa e Cancelada.
- Motivo obrigatório (suspender, cancelar, reativar) e opcional (retomar), com o limite de tamanho.
- Data obrigatória com responsáveis e opcional sem eles; a troca da data ao voltar; data passada aceita.
- Partes e `VersaoDasPartes` intocadas pelas quatro ações; exatamente uma linha de histórico por ação, com autor e
  motivo.
- `EstaAtrasada` falso na suspensa e na cancelada com data passada, e verdadeiro de novo depois de retomar com data
  passada.
- Editar uma atividade suspensa a partir de `Criada` sem data é aceito.
- Trocar o revisor é recusado na cancelada e aceito na suspensa.
- Os dois conjuntos: cada uma das nove situações no conjunto certo.

### Aplicação (unitários)

- Os quatro casos de uso:
  - Produção recebe `AcessoNegado`.
  - Atividade inexistente dá `NaoEncontrado`.
  - Situação errada dá `Validacao`.
  - Versão diferente dá `Conflito` (retomar e reativar).
- `AcoesDaAtividade` em cada situação, para a Diretoria e para a Produção. A Produção nunca recebe as quatro ações e
  recebe o histórico com os motivos.
- `AtividadeDetalhe.SituacaoDeVolta`.
- `Andamento.SituacaoDe` com as nove situações; `ListarMeuAndamento` aceita as três situações e recusa outro valor.
- `ListarAtividades` repassa `Grupo` e força o escopo da Produção também com ele.
- `TextosDaInativacao` com "revisão pendente" e "revisões pendentes".

### Integração (PostgreSQL real)

- Suspender, recarregar do banco num contexto novo e retomar: volta à situação certa (prova a ordenação por `Ordem`).
- Concorrência: suspender e concluir a parte ao mesmo tempo sobre a mesma atividade. Só uma gravação passa, e a outra
  recebe `Conflito`.
- Filtro por `Suspensa`, por `Cancelada` e por `Grupo` (`EmAberto` e `NaoEncerradas`).
- "Só atrasadas" e o contador de atrasadas sem suspensas e canceladas; o total com as canceladas.
- `ContadorDePendencias`: parte pendente em suspensa conta e em cancelada não; revisões nas duas.
- Andamento do portal com cancelada: situação, três totais e ordem. Os totais do início do cliente sem a cancelada.
- Situação da solicitação para o cliente com a atividade cancelada e depois reativada, na lista, na ficha e no filtro
  "Cancelada".
- Linha antiga com status 2 lida como `EmAndamento`.

### Web (bUnit e testes de tela)

- Seletor com as onze opções na ordem; chips do tablet e do mobile.
- Mapeamento da URL nos dois sentidos para todos os valores.
- `?situacao=`:
  - Valor válido: lista filtrada, seletor e chip marcados.
  - `em-aberto`: o seletor mostra "Em aberto".
  - Valor desconhecido: "Todas".
  - Valor trocado com a página aberta: recarrega, limpa os outros campos e fecha o painel.
  - Navegação para o mesmo valor: não recarrega.
  - Carga única na abertura.
  - Funciona para a Produção.
- Ficha:
  - Suspender e "Cancelar atividade" na faixa e no menu do mobile.
  - Retomar na suspensa e Reativar na cancelada.
  - A Produção vê a suspensa com o motivo no histórico e sem as ações.
- As quatro telas de motivo: campos, "Volta para", data preenchida, aviso de data passada, obrigatoriedade, conflito de
  versão, recado e retorno.
- Andamento do portal com o chip "Canceladas"; etiqueta `aj-etiqueta--cancelada` nos três lugares.
- Nenhum "Direcionada" na marcação.

### Testes existentes

São cerca de 170 ocorrências de "Direcionad" em 18 arquivos de teste. A maioria é troca de nome, mas algumas exigem
repensar a asserção:

- `AndamentoTests.cs:228` (`NotContain("Direcionada")`): "EmAndamento" agora é também o nome da propriedade de total
  em `AndamentoDoCliente`. A asserção passa a levar a atividade a uma situação só interna (Feita ou Suspensa) e a
  conferir que esse nome não sai.
- `AtividadesInterativosTests.cs:139` fixa a ordem antiga do seletor.
- `AtividadeFichaWebTests.cs:106` e `AtividadeFichaInterativaTests.cs:137` fixam `aj-historico__ponto--direcionada`.
- `PendenciasEAuditoriaPorRegistroTests.cs` usa `RevisoesEmAberto`.
- O helper `DirecionarAsync` e os nomes de teste com "direcion" para o ato de definir responsáveis podem ficar: o
  verbo continua valendo.

## 12. Relação com outras issues do épico

- **#12 (quadros da tela inicial).** Usa os conjuntos do domínio e os links `?situacao=`, inclusive `em-aberto`.
  "Pendentes de conclusão" pode precisar de outro grupo: acrescenta-se no mesmo mapeamento. A #12 também mexe em
  `Atividades.razor`, então há risco de conflito de merge.
  - **Desvio de 2026-12-14, a pedido da #12** (spec dela, seções 5.1 e 12): no lugar do booleano `SomenteEmAberto`, o
    enum `GrupoDeSituacao { EmAberto = 1, NaoEncerradas = 2 }` (`Domain/Atividades/SituacoesDaAtividade.cs`), em
    `ListarAtividades.Grupo` e `FiltroDeAtividades.Grupo`; o filtro da tela é `FiltroDeSituacao(Status, Grupo)`. A tela
    e a URL só expõem `EmAberto` (`em-aberto`); `NaoEncerradas` fica na aplicação até a #12 pôr "Pendentes de
    conclusão" no seletor.
- **#11 (lembretes).** Usa "em aberto" e "atrasada". Não lembra suspensas nem canceladas.
- **#10 (responsáveis e revisor na ficha).** Mexe na mesma faixa de ações de `AtividadeFicha.razor`. O risco de
  conflito é alto, e convém rodar uma depois da outra. Quando se alteram responsáveis e revisor é regra da seção 3.
- **#6 (calendário de atividades)** e **#14 (relatório do cliente).** Mostram as situações novas pelos rótulos de
  `RotulosDeAtividade`. Se mostram canceladas, a decisão é delas.
- **#8 (produtividade).** Não é afetada.

## 13. Decisões minhas, para conferir

- **Opção "Em aberto" no seletor**, logo depois de "Todas". Muda a ordem aprovada e precisa do aval do dono do
  produto. Sem ela, o atalho da #12 abre a lista num filtro que o seletor não mostra.
- **Motivo opcional ao retomar.**
- **Reativar também pede a data de entrega.**
- **Pendências na inativação de usuário.** A parte pendente da suspensa conta. O texto passa a "revisões pendentes".
- **Data de entrega obrigatória "com responsáveis"**, e não mais "fora de Criada".
- **Portal do cliente.** O chip "Canceladas" só aparece quando há canceladas, e o início do cliente fica com dois
  totais.
- **Texto do botão: "Cancelar atividade".**
- **Cores das etiquetas novas.**
- **Navegar para a lista com outro `?situacao=` equivale a reabrir a tela**: os demais filtros são limpos.
