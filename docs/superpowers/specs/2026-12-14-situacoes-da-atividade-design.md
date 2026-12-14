# Situações da atividade: Em andamento, Suspensa e Cancelada

Data: 2026-12-14
Estado: aguardando revisão
Origem: issue #7 ("Atividades: rever as opções do filtro de situação"), do épico #5; pedido do Jonas em 17/11/2026
(`docs/melhorias-clientes/2026-11-17-a-18/README.md`, item 3)
Emenda: `2026-10-06-modelagem-dominio-design.md` (seção 8: campos da atividade, fluxo de status, permissões,
andamento e solicitações do cliente) e `2026-10-08-portal-do-cliente-design.md` (seção 5). O texto das emendas está
na seção 9 desta spec e é aplicado nos dois arquivos durante a implementação.

## 1. Objetivo

O escritório quer que o filtro "Situação" da lista de atividades fale a língua do dia a dia. O pedido do Jonas listou
"Em andamento", "Suspensas" e "Canceladas" ao lado das situações que já existem. O dono do produto decidiu:

- "Direcionada" passa a se chamar **Em andamento** em todo o sistema. "Criada" continua: é como a Diretoria acha o que
  ainda falta distribuir.
- **Suspensa** e **Cancelada** entram como situações novas da atividade, cada uma com a sua ação e com motivo no
  histórico. Hoje a única saída para uma atividade que parou ou deixou de ser necessária é excluí-la, e aí se perdem o
  registro e o histórico.

### Critérios de sucesso

- Nenhuma tela, etiqueta, filtro, histórico ou mensagem mostra mais "Direcionada" como situação.
- A Diretoria suspende, retoma, cancela e reativa uma atividade, sempre com o motivo no histórico. A única exceção é
  retomar, em que o motivo é opcional (seção 3).
- A atividade retomada ou reativada volta exatamente à situação em que estava, com as partes dos responsáveis como
  estavam.
- Uma atividade suspensa ou cancelada nunca aparece como atrasada nem conta entre as atrasadas.
- O cliente vê a suspensa como "Em andamento" e a cancelada como "Cancelada", no Andamento e na solicitação.
- A regra de "em aberto" existe num lugar só do domínio, e as issues #11 e #12 a reaproveitam.
- `/atividades?situacao=<valor>` abre a lista já filtrada. A #12 depende disso.

### Fora do escopo

- Suspensão automática quando o processo vinculado é marcado como "Suspenso".
- Lembretes de prazo (#11).
- Quadros da tela inicial (#12).
- Outros parâmetros de URL na lista, como "só atrasadas" e responsável. A #12 os acrescenta no mesmo padrão, se
  precisar.
- A tela da URL não acompanha o filtro escolhido depois: o endereço é só uma porta de entrada.
- Data de suspensão ou de cancelamento como coluna. Ela fica no histórico.
- Prazo máximo de suspensão.
- Mostrar ao cliente o motivo ou a data do cancelamento.
- Criar outra atividade a partir de uma solicitação cuja atividade foi cancelada. Para isso, reativa-se a atividade ou
  exclui-se, como hoje.

## 2. Decisões

| Tema | Decisão |
|---|---|
| "Em andamento" | É a situação `Direcionada` com outro nome. O membro do enum passa a `EmAndamento`, e o valor gravado continua 2 |
| "Criada" | Continua como situação e como opção do filtro |
| Suspensa e Cancelada | Situações novas do enum, `Suspensa = 8` e `Cancelada = 9` |
| Quem faz | Só a Diretoria, por decisão manual, nas quatro ações: suspender, retomar, cancelar e reativar |
| Motivo | Obrigatório para suspender, cancelar e reativar; opcional para retomar. Fica no histórico |
| Volta | Retomar (da Suspensa) e reativar (da Cancelada) voltam à situação anterior, lida no histórico |
| Prazo | A suspensa e a cancelada não ficam atrasadas. Retomar e reativar pedem a data de entrega, já preenchida com a atual |
| Portal do cliente | A suspensa aparece como "Em andamento"; a cancelada, como "Cancelada" |
| Diretoria na solicitação | Continua "Distribuída" mesmo com a atividade cancelada |
| Excluir | Continua. Excluir é para o que foi criado por engano; cancelar guarda o registro e o histórico |
| Filtro pela URL | `?situacao=` com um valor por situação (seção 6) |
| Banco | Sem migration: a situação é gravada como inteiro, e a situação anterior sai do histórico |

### Abordagens consideradas

1. **"Em andamento" como agrupamento só no filtro** (Criada + Direcionada), sem situação nova. É barato, mas o dono do
   produto quer o nome novo em todo o sistema e quer manter Criada à parte. Descartada.
2. **Suspensa como marcador ao lado da situação** (a atividade continua "Em andamento" e ganha uma marca de suspensa).
   Preservaria a situação sem precisar ler o histórico. Em troca, o filtro "Suspensa" ficaria sobreposto aos outros,
   todas as regras ("em aberto", atrasada, ações) teriam de olhar dois campos, o histórico não registraria a suspensão
   e seria preciso migration. Descartada.
3. **Situações novas no fluxo, com a volta lida no histórico** (escolhida). Segue o modelo do fluxo que já existe:
   toda mudança é uma transição com linha no histórico. O filtro continua de uma situação só (`StatusAtividade?`) e não
   há migration.
4. **Guardar a situação anterior numa coluna** (`StatusAntesDaPausa`). É mais explícito, mas duplica o que o
   histórico já guarda e exige migration. Fica como alternativa, se o revisor preferir não depender do histórico
   (seção 3, "Volta").

## 3. Domínio

### `StatusAtividade`

```
Criada = 1, EmAndamento = 2 (antes Direcionada), Feita = 3, ParaCorrecao = 4, Corrigida = 5,
Concluida = 6, Reaberta = 7, Suspensa = 8, Cancelada = 9
```

Os valores gravados não mudam. Linhas antigas de `atividades` e de `atividades_historico_status` com 2 passam a ser
lidas como `EmAndamento` sem nenhuma conversão.

### Em aberto (regra central)

Uma atividade está **em aberto** quando a situação não é `Concluida`, `Suspensa` nem `Cancelada`. Ou seja: `Criada`,
`EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida` ou `Reaberta`.

- No domínio, a regra fica num lugar só e serve tanto em memória quanto em consulta do EF. Sugestão: uma lista
  estática das situações em aberto, que o EF traduz em `IN`, mais um método `EstaEmAberto` sobre `StatusAtividade` e
  sobre `Atividade`. O nome fica a critério de quem implementa.
- **Atrasada** = em aberto **e** `DataEntrega` anterior a hoje (data do escritório). Isso substitui "status diferente
  de `Concluida`" em `Atividade.EstaAtrasada` e em `AtividadeRepositorio.SoAtrasadas`. A lista e o contador de
  atrasadas usam a mesma regra, como hoje.
- A #11 (lembretes) e a #12 (quadros "em aberto" e "pendentes") usam esta regra. Não definem a sua própria.

### Fluxo de status

As transições que já existem continuam, com `Direcionada` lida como `EmAndamento`. Entram estas:

| De | Para | Gatilho | Quem |
|---|---|---|---|
| Qualquer situação em aberto | `Suspensa` | Suspender, com motivo | Diretoria |
| `Suspensa` | A situação anterior à suspensão | Retomar, com a data de entrega e motivo opcional | Diretoria |
| Qualquer situação em aberto, ou `Suspensa` | `Cancelada` | Cancelar, com motivo | Diretoria |
| `Cancelada` | A situação anterior ao cancelamento | Reativar, com a data de entrega e motivo | Diretoria |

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
    Suspensa --> Aberta: retomar (volta à anterior)
    Aberta --> Cancelada: cancelar
    Suspensa --> Cancelada: cancelar
    Cancelada --> Aberta: reativar (volta à anterior)
    Cancelada --> Suspensa: reativar, se foi cancelada estando suspensa
```

Métodos novos em `Atividade` (assinaturas sugeridas, no padrão de `Reabrir`):

- `Suspender(string motivo, DateTime agoraUtc, Guid? atorId)`
- `Retomar(DateOnly? dataEntrega, string? motivo, DateTime agoraUtc, Guid? atorId)`
- `Cancelar(string motivo, DateTime agoraUtc, Guid? atorId)`
- `Reativar(DateOnly? dataEntrega, string motivo, DateTime agoraUtc, Guid? atorId)`

#### Regras

- **Motivo.** Suspender, cancelar e reativar usam a validação de motivo que já existe: obrigatório ("Informe o
  motivo.") e com até `AtividadeHistoricoStatus.TamanhoMaximoMotivo` caracteres. Retomar aceita motivo vazio, que é
  gravado como nulo; se vier preenchido, vale o mesmo limite.
- **Situação errada.** Cada ação recusa a situação que não é a sua, com `ExcecaoDeDominio`:
  - "Só uma atividade em aberto pode ser suspensa."
  - "Só uma atividade suspensa pode ser retomada."
  - "Só uma atividade em aberto ou suspensa pode ser cancelada."
  - "Só uma atividade cancelada pode ser reativada."
- **Volta.** A situação de volta é o `StatusAnterior` da última linha do histórico: a linha que levou a atividade a
  `Suspensa` ou a `Cancelada`.
  - A invariante que sustenta isso: toda mudança de situação passa por `Transicionar`, que sempre acrescenta uma
    linha, e nenhuma outra operação mexe no histórico.
  - Se a última linha não for a de entrada na situação atual, isso é defeito: `InvalidOperationException`, não
    validação.
  - Cancelar uma suspensa e reativar depois a devolve a `Suspensa`. Para voltar ao trabalho, retoma-se em seguida.
- **Data de entrega ao retomar e ao reativar.** O valor informado substitui `DataEntrega`.
  - É obrigatório quando a atividade tem responsáveis, com a mesma mensagem da regra geral abaixo. Sem responsáveis
    (suspensa ou cancelada a partir de `Criada`), pode ficar vazio.
  - Data passada é aceita, como na edição. A atividade volta já atrasada.
  - A troca de data entra na auditoria de alterações da entidade, como qualquer edição.
- **Data de entrega obrigatória (regra geral).** Hoje a regra é "obrigatória a partir de `Direcionada`", testada como
  "status diferente de `Criada`". Com as situações novas, esse teste erraria: uma atividade suspensa a partir de
  `Criada` passaria a exigir data ao ser editada.
  - Nova regra: **a data de entrega é obrigatória sempre que a atividade tem responsáveis.** Para as situações antigas
    dá o mesmo resultado, porque só `Criada` fica sem responsáveis.
  - A mensagem de `Validar` passa a ser "A data de entrega é obrigatória depois que a atividade recebe responsáveis."
  - A mensagem de `DefinirResponsaveis` ("Informe a data de entrega antes de direcionar a atividade.") passa a ser
    "Informe a data de entrega antes de definir os responsáveis."
- **Partes preservadas.** Suspender, cancelar, retomar e reativar não mexem nas partes nem em `VersaoDasPartes`.
  Também não avançam a atividade sozinhas: retomar uma `EmAndamento` com todas as partes concluídas não a leva a
  `Feita`.
- **`ConcluidaEm`.** Nenhuma das quatro ações sai de `Concluida` nem leva a ela, e `Transicionar` já mantém nulo fora
  de `Concluida`.
- **Enquanto suspensa ou cancelada:**
  - Concluir parte, aprovar, devolver e alterar responsáveis já ficam recusados pelas regras atuais
    (`AguardaPartes`, `AguardaRevisao` e `PodeAlterarResponsaveis` só listam situações em aberto).
  - Editar, comentar, enviar documento e excluir continuam permitidos, como em qualquer situação.
  - Trocar o revisor vale na `Suspensa` e é recusado na `Cancelada`. `PodeTrocarRevisor` passa a ser "nem
    `Concluida` nem `Cancelada`", com a mensagem "O revisor não pode ser trocado em atividade concluída ou cancelada."
- **Mensagens que citam "direcionada" como situação** passam a dizer "em andamento":
  - "Os responsáveis só podem ser alterados enquanto a atividade está criada, em andamento, em correção ou reaberta."
  - "A parte só pode ser concluída enquanto a atividade está em andamento, em correção ou reaberta."
  - A palavra "direcionamento" (a orientação dada a cada responsável) não muda: é outra coisa.

## 4. Casos de uso

### Novos (Application/Atividades), no molde de `ReabrirAtividade`

| Requisição | Campos | Observação |
|---|---|---|
| `SuspenderAtividade` | `Id`, `Motivo` | |
| `RetomarAtividade` | `Id`, `DataEntrega`, `Motivo` (anulável) | |
| `CancelarAtividade` | `Id`, `Motivo` | |
| `ReativarAtividade` | `Id`, `DataEntrega`, `Motivo` | |

Todas seguem o mesmo padrão:

- Sem Diretoria: `AcessoNegado` ("Acesso negado.").
- Atividade inexistente: `NaoEncontrado` (`AcessoAAtividade.NaoEncontrada`).
- `ExcecaoDeDominio` vira `Validacao` com a mensagem do domínio.
- `ExcecaoDeConflito` e `ExcecaoDeConcorrencia` viram `Conflito` (`AcessoAAtividade.Alterada`).
- Usam `IRelogio.AgoraUtc` e o ator como autor da linha do histórico.
- Não enviam a versão esperada, como `ReabrirAtividade`: a situação atual é conferida pelo domínio, e a gravação
  simultânea cai na concorrência da linha.
- Nenhuma delas é aberta ao cliente. O teste do portão do cliente já cobre isso, porque percorre todas as
  requisições.

### Mudanças nos que existem

- **`ObterAtividade` / `AcoesDaAtividade`**: entram quatro ações.
  - `Suspender` = Diretoria e atividade em aberto.
  - `Retomar` = Diretoria e `Suspensa`.
  - `Cancelar` = Diretoria e (em aberto ou `Suspensa`).
  - `Reativar` = Diretoria e `Cancelada`.
  - `TrocarRevisor` passa a usar o novo `PodeTrocarRevisor`.
  - `ConcluirMinhaParte` troca `Direcionada` por `EmAndamento`.
- **`ListarAtividades`**: a assinatura não muda (`StatusAtividade? Status`). O filtro por `Suspensa` e por `Cancelada`
  vem de graça.
- **`AtividadeRepositorio`**:
  - `SoAtrasadas` usa a regra "em aberto".
  - `ContarAsync`: o total do escopo continua contando todas as situações, inclusive canceladas; as atrasadas seguem a
    regra nova.
- **`ContadorDePendencias`** (o aviso ao inativar um usuário):
  - Partes pendentes contam em `EmAndamento`, `ParaCorrecao`, `Reaberta` **e `Suspensa`**. A suspensa vai voltar, e o
    responsável continua devendo a parte.
  - Revisões contam em toda situação, menos `Concluida` e `Cancelada`.
- **Andamento do portal** (`SituacaoDoAndamento`, `Andamento.SituacaoDe`, `ListarAndamentoAsync`): seção 5.
- **Situação da solicitação para o cliente** (`SolicitacaoRepositorio.ListarDoClienteAsync` e
  `ObterMinhaSolicitacao`): seção 5.
- **Produtividade**: nada muda. Só a `Concluida` conta, e a suspensa e a cancelada nunca contam.

## 5. Portal do cliente e o nome "Em andamento"

**O conflito de nomes.** Depois desta mudança, "Em andamento" passa a ter dois sentidos:

- **Na equipe** (Diretoria e Produção), é uma situação só: a antiga Direcionada.
- **No portal do cliente**, já é, desde a fase 8, o rosto simplificado de tudo que não está concluído: Criada,
  EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta e, agora, Suspensa.

**Por que dá para conviver.** O cliente nunca vê as situações internas, e a equipe não abre as páginas do portal (a
guarda de rotas as esconde). Nenhuma tela mostra os dois sentidos ao mesmo tempo. O dono do produto decidiu que a
suspensa continua "Em andamento" para o cliente, e isso confirma o sentido amplo no portal.

**O que fica escrito.** As duas specs registram a diferença, e o código mantém os dois enums separados:
`StatusAtividade.EmAndamento` (interno) e `SituacaoDoAndamento.EmAndamento` (portal). O comentário de
`SituacaoDoAndamento` diz que ela agrupa várias situações internas.

**Risco aceito.** Numa conversa entre o escritório e o cliente, o "em andamento" do cliente pode ser uma atividade
"Feita" ou "Suspensa" para a equipe.

Alternativa descartada: dar outro nome ao rosto do portal, como "Em aberto" ou "Em execução". Trocaria um texto que
os clientes já conhecem, sem pedido deles.

### Mudanças no portal

- **`SituacaoDoAndamento`** ganha `Cancelada = 3`. `Andamento.SituacaoDe` devolve `Concluida` para `Concluida`,
  `Cancelada` para `Cancelada` e `EmAndamento` para todas as outras, inclusive `Suspensa`.
- **`AndamentoDoCliente`** ganha o total `Canceladas`. O total `EmAndamento` passa a excluir as canceladas, e
  `Todas` = em andamento + concluídas + canceladas. A validação de `ListarMeuAndamento` ("Situação inválida.") passa a
  aceitar as três situações.
- **Ordem da lista**:
  1. As em andamento, da criação mais recente para a mais antiga.
  2. As concluídas, da conclusão mais recente para a mais antiga.
  3. As canceladas, da criação mais recente para a mais antiga.

  O desempate final continua pelo identificador. A data de conclusão só vai com `Concluída`. A cancelada não leva
  data: não há coluna de cancelamento, e o motivo e o histórico não chegam ao cliente.
- **Tela Andamento**:
  - O chip "Canceladas · N" aparece quando o cliente tem ao menos uma cancelada, ou quando esse filtro é o aplicado.
  - O subtítulo ganha " · N canceladas" só quando N > 0.
  - A etiqueta "Cancelada" usa a mesma classe neutra da solicitação cancelada no portal (`RotulosDeSolicitacao`), para
    o cliente ver uma "Cancelada" só.
  - O início do cliente continua com os dois totais (Em andamento e Concluídas).
- **Situação da solicitação para o cliente.** A precedência passa a ser:
  1. Atividade viva `Concluida`: "Concluída".
  2. Atividade viva `Cancelada`: "Cancelada".
  3. Outra atividade viva: "Em andamento".
  4. Sem atividade viva e com cancelamento do cliente: "Cancelada".
  5. Senão: "Aguardando análise".

  Isso vale na lista (a expressão no banco, em `SolicitacaoRepositorio`) e na ficha (`ObterMinhaSolicitacao`). A ficha
  continua mostrando o título da atividade vinculada. O filtro "Cancelada" das solicitações do cliente passa a incluir
  as de atividade cancelada.
- **Diretoria.** A solicitação cuja atividade foi cancelada continua "Distribuída": a situação `EmAtividade` não muda.

## 6. Telas

### Lista de atividades (`/atividades`)

- **Seletor "Situação"** (barra do desktop e painel de filtros), nesta ordem: Todas, Criada, Em andamento, Suspensa,
  Cancelada, Reaberta, Para correção, Corrigida, Feita, Concluída.
  - A ordem é a do Jonas, com Criada à frente, e vem de uma lista explícita: não segue mais a ordem do enum.
  - Os rótulos ficam no singular, iguais às etiquetas.
- **"Todas"** mostra todas as situações, inclusive suspensas e canceladas, como hoje mostra as concluídas.
- **Chips**:
  - Tablet: Em andamento, Feitas, Para correção, Corrigidas, Concluídas.
  - Mobile: Em andamento, Feitas, Para correção, Concluídas.

  É o "Direcionadas" de hoje com o nome novo. Criada, Suspensa, Cancelada e Reaberta ficam só no seletor do painel.
- **Rótulos.** `RotulosDeAtividade.Status` passa a dar `EmAndamento` → "Em andamento", `Suspensa` → "Suspensa" e
  `Cancelada` → "Cancelada". `SituacaoNoPlural` dá "Em andamento", "Suspensas" e "Canceladas".
- **Filtro pela URL** (`?situacao=`):
  - Valores: `criada`, `em-andamento`, `suspensa`, `cancelada`, `reaberta`, `para-correcao`, `corrigida`, `feita` e
    `concluida`.
  - Com um valor válido, a lista abre já filtrada por ele. O valor é gravado no filtro em edição e no aplicado: o
    seletor mostra a situação e o chip correspondente fica pressionado.
  - Sem o parâmetro, ou com valor desconhecido, abre com "Todas". O valor desconhecido não gera erro.
  - O parâmetro é lido ao abrir a página e de novo sempre que ele muda numa navegação para a mesma página (por
    exemplo, um atalho da #12 com a lista já aberta). Sem o parâmetro nessa navegação, a situação volta a "Todas".
    Busca, responsável, revisor e "só atrasadas" não são tocados pelo parâmetro.
  - A tela não reescreve a URL quando o usuário troca o filtro.
  - O mapeamento entre valor da URL e situação fica num lugar só, em `RotulosDeAtividade` ou num irmão, para a #12
    montar os links sem repetir os textos.
- **Contador.** O subtítulo ("N atividades · M atrasadas") continua contando o escopo. As atrasadas seguem a regra
  nova.

### Ficha da atividade

- **Ação principal.** Na `Suspensa`, é **Retomar** (`/atividades/{id}/retomar`). Na `Cancelada`, é **Reativar**
  (`/atividades/{id}/reativar`). Ficam no lugar e no estilo de "Reabrir" (botão secundário). As regras do servidor não
  deixam valer junto nenhuma outra ação principal.
- **Faixa de ações de cadastro.** Entram **Suspender** (`/atividades/{id}/suspender`) e **Cancelar atividade**
  (`/atividades/{id}/cancelar`), como botões fantasma depois de "Ver solicitação" e antes de Excluir.
  - No menu "Mais ações" do mobile, aparecem na mesma ordem, antes de Excluir.
  - O texto "Cancelar atividade" evita a confusão com os botões "Cancelar" das confirmações.
- **Etiqueta e histórico.** A etiqueta usa as classes novas. O histórico já mostra "Em andamento → Suspensa" e o
  motivo pela regra atual (`TextosDeAtividade.Mudanca` e `aj-historico__motivo`).

### Telas novas de motivo

- **Suspender e cancelar**: cabeçalho de detalhe com o título da atividade, um campo "Motivo" obrigatório e as barras
  de ação nas três visões, como em `MotivoComResponsaveis`. Não há escolha de responsáveis.
  - Botões: "Suspender" e "Cancelar atividade".
  - Ao gravar, volta para a ficha com recado de sucesso: "Atividade suspensa." e "Atividade cancelada.", no padrão
    dos recados que já existem.
- **Retomar e reativar**: os mesmos elementos, mais o campo "Data de entrega", já preenchido com a data atual.
  - A data é obrigatória quando a atividade tem responsáveis. O motivo é opcional ao retomar e obrigatório ao
    reativar.
  - Botões: "Retomar" e "Reativar".
  - Recados: "Atividade retomada." e "Atividade reativada."
- Se a atividade já não permite a ação, aparece o mesmo aviso de hoje: "Esta atividade não permite mais essa ação."
- Os parâmetros de volta `?de=` e `?produtor=` seguem o padrão das telas de devolver e reabrir.
- Quem implementa decide se generaliza `MotivoComResponsaveis` ou cria um componente irmão. O comportamento acima é o
  que vale.

### Etiquetas e cores (design system)

`tokens.css` e `componentes.css` são cópias geradas do artifact do design system: não se editam à mão. A mudança se
faz primeiro no artifact e depois é copiada, como em `8eefe94`.

- **Em andamento**: `ClasseDaEtiqueta(EmAndamento)` = `andamento`. É a classe `aj-etiqueta--andamento` que já existe,
  com as cores da antiga direcionada.
  - Entra `aj-historico__ponto--andamento`.
  - Saem `aj-etiqueta--direcionada` e `aj-historico__ponto--direcionada`.
  - Renomear os tokens `--situacao-direcionada-*` para `--situacao-andamento-*` fica a critério de quem implementa.
- **Suspensa**: tokens `--situacao-suspensa-fundo: #E5E9EC` e `--situacao-suspensa-texto: #3D4F5C` (ardósia, fria e
  calma, distinta do âmbar de "Para correção"). Classes `aj-etiqueta--suspensa` e `aj-historico__ponto--suspensa`.
- **Cancelada**: tokens `--situacao-cancelada-fundo: #ECE7E7` e `--situacao-cancelada-texto: #6B4B4B` (cinza
  avinhado e apagado, distinto do bege de "Criada" e do vermelho de "Atrasada"). Classes `aj-etiqueta--cancelada` e
  `aj-historico__ponto--cancelada`.
- As cores são proposta. O contraste do texto sobre o fundo precisa ficar em 4,5:1 ou mais, e quem implementa confere
  no artifact.

## 7. Persistência

- Não há migration. `Status`, `StatusAnterior` e `StatusNovo` são gravados como inteiro (`HasConversion<int>`). Os
  valores 8 e 9 são novos, e o 2 só muda de nome no código.
- O índice em `Status` continua servindo aos filtros por situação e à regra "em aberto" (`IN`).
- `ObterPorIdAsync` já carrega o histórico, que as ações de voltar precisam.

## 8. Auditoria

- As quatro ações alteram a atividade e entram na auditoria de alterações como qualquer gravação: `Status` e, no
  retomar e no reativar, `DataEntrega`. O histórico da atividade continua sendo o dado de negócio, com o motivo.
- `ListarAtividades` continua registrando `Listou` com a situação pedida em `Detalhe`. Os registros antigos ficam como
  foram gravados, e nada é reescrito.

## 9. Emendas às specs anteriores

### `2026-10-06-modelagem-dominio-design.md`, seção 8

- **Campos da atividade**:
  - `DataEntrega`: "Obrigatória sempre que a atividade tem responsáveis (a partir de `EmAndamento`); ao retomar ou
    reativar, é informada de novo."
  - `Status`: "Enum `StatusAtividade` (ver fluxo). Valores gravados: `Criada` 1, `EmAndamento` 2 (até 2026-12-14
    chamada `Direcionada`), `Feita` 3, `ParaCorrecao` 4, `Corrigida` 5, `Concluida` 6, `Reaberta` 7, `Suspensa` 8,
    `Cancelada` 9."
  - `RevisorId`: "obrigatório a partir de `EmAndamento`".
- **Fluxo de status**:
  - Trocar `Direcionada` por `EmAndamento` na tabela, no diagrama e nas regras.
  - Acrescentar as quatro transições da seção 3 desta spec e o diagrama novo.
- **Regras do fluxo**:
  - Substituir "Não existe status de cancelamento. Atividade criada por engano é excluída logicamente pela Diretoria."
    por: "A Diretoria suspende e cancela uma atividade em aberto (e cancela uma suspensa), com motivo, e a retoma ou
    reativa, voltando à situação anterior, lida no histórico, e informando a data de entrega. Excluir continua valendo
    para a atividade criada por engano."
  - Substituir a regra de "Atrasada" por: "'Atrasada' não é status. É uma condição calculada: `DataEntrega` anterior à
    data atual em atividade em aberto. Em aberto = `Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida` ou
    `Reaberta`; nunca `Concluida`, `Suspensa` ou `Cancelada`."
  - "Depois de direcionada" → "Depois de receber responsáveis".
- **Permissões** (tabela):
  - Acrescentar a linha "Suspender, retomar, cancelar e reativar | Diretoria".
  - "Incluir e remover responsáveis" passa a citar `EmAndamento`.
  - "Trocar revisor | Diretoria, em qualquer status exceto `Concluida` e `Cancelada` (...)".
- **Andamento**:
  - "A situação tem três faces: `Concluída` quando o status é `Concluida`; `Cancelada` quando é `Cancelada`; `Em
    andamento` em todos os demais (`Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida`, `Reaberta`,
    `Suspensa`). O `Em andamento` do portal agrupa várias situações internas e não é a situação `EmAndamento` da
    equipe."
  - Os totais passam a três.
  - A ordem ganha as canceladas por último.
- **Solicitações do cliente**: a frase dos quatro valores passa a dizer: "'Concluída' e 'Cancelada' vêm da atividade
  viva vinculada quando ela está concluída ou cancelada; com outra atividade viva, 'Em andamento'; sem atividade viva,
  vale a da própria solicitação. A Diretoria continua vendo 'Distribuída' com a atividade cancelada."

### `2026-10-08-portal-do-cliente-design.md`, seção 5

- A linha "Situação:" recebe a mesma redação das três faces.
- Os totais e a ordem mudam como acima.

## 10. Testes

- **Domínio (unitários)**:
  - Cada ação a partir de cada situação permitida e a recusa em cada uma das outras.
  - A volta à situação anterior a partir de cada situação em aberto.
  - A cadeia cancelar-a-suspensa → reativar → `Suspensa` → retomar.
  - O motivo obrigatório e o opcional, e o limite de tamanho.
  - A data obrigatória com responsáveis e opcional sem eles, e a troca da data ao voltar.
  - As partes e `VersaoDasPartes` intocadas. Nenhum avanço automático ao retomar.
  - `EstaAtrasada` falso na suspensa e na cancelada com data passada.
  - Editar uma atividade suspensa a partir de `Criada` sem data é aceito.
  - Trocar o revisor recusado na cancelada e aceito na suspensa.
  - As linhas do histórico com motivo e autor.
- **Aplicação (unitários)**:
  - Os quatro casos de uso: Produção recebe `AcessoNegado`, inexistente dá `NaoEncontrado`, situação errada dá
    `Validacao` e conflito dá `Conflito`.
  - `AcoesDaAtividade` em cada situação, para Diretoria e Produção.
  - `Andamento.SituacaoDe` com as nove situações.
  - `ListarMeuAndamento` aceita as três situações e recusa outro valor.
- **Integração (PostgreSQL real)**:
  - Filtro por `Suspensa` e por `Cancelada`.
  - Lista "só atrasadas" e contador de atrasadas sem suspensas e canceladas.
  - `ContadorDePendencias` com parte pendente em suspensa (conta) e em cancelada (não conta), e com revisões.
  - Andamento do portal com cancelada: situação, totais e ordem.
  - Situação da solicitação para o cliente com a atividade cancelada, na lista e na ficha, com o filtro "Cancelada"
    das solicitações.
  - Linha antiga com status 2 lida como `EmAndamento`.
- **Web (bUnit/integração de telas)**:
  - Seletor com as dez opções na ordem.
  - Chips do tablet e do mobile.
  - `?situacao=` válido (lista filtrada, seletor e chip marcados), desconhecido (Todas) e trocado com a página aberta.
  - A ficha com Suspender e Cancelar atividade na faixa e no menu do mobile, Retomar na suspensa e Reativar na
    cancelada, e nada disso para a Produção.
  - As quatro telas de motivo: campos, data preenchida, obrigatoriedade, recado e retorno.
  - O Andamento do portal com o chip "Canceladas".
  - Nenhum "Direcionada" na marcação.
- **Testes existentes.** A troca de `Direcionada` por `EmAndamento` nos testes (cerca de 400 ocorrências) é mecânica.
  As asserções de texto "Direcionada" passam a "Em andamento".

## 11. Relação com outras issues do épico

- **#12 (quadros da tela inicial)**: usa a regra "em aberto" do domínio e os links `?situacao=`. Se precisar de "só
  atrasadas" ou "prazo hoje" na URL, acrescenta no mesmo padrão. Também mexe em `Atividades.razor`, então há risco de
  conflito de merge.
- **#11 (lembretes)**: usa "em aberto" e "atrasada". Não lembra suspensas nem canceladas.
- **#10 (responsáveis e revisor na ficha)**: também mexe na faixa de ações de `AtividadeFicha.razor`. O risco de
  conflito é alto, e convém rodar uma depois da outra. A regra de quando se alteram responsáveis e o revisor é a da
  seção 3.
- **#6 (calendário de atividades)** e **#14 (relatório do cliente)**: mostram as situações novas pelos rótulos de
  `RotulosDeAtividade`. Se mostrarem canceladas, a decisão é delas.
- **#8 (produtividade)**: não é afetada.

## 12. Decisões minhas, para conferir na revisão

- O motivo é opcional ao retomar. Nas outras três ações é obrigatório.
- Reativar também pede a data de entrega, como retomar.
- Partes pendentes de atividade suspensa contam no aviso de inativação de usuário. Na rodada anterior eu tinha dito
  que não contariam; mudei porque a suspensa volta e o responsável continua devendo a parte.
- A data de entrega passa a ser obrigatória "com responsáveis", e não "fora de Criada".
- O chip "Canceladas" do portal só aparece quando há canceladas. O início do cliente fica com dois totais.
- No portal, a etiqueta da cancelada é a mesma da solicitação cancelada.
- O texto do botão é "Cancelar atividade", e não "Cancelar".
- As cores das etiquetas novas.
- A situação anterior é lida no histórico, sem coluna nova.
