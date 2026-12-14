# Consultas e atualizações do processo

Data: 2026-12-14
Estado: desenho aprovado nas respostas do dono do produto; aguardando revisão
Origem: issue #9 (épico #5, "Melhorias de dezembro"); pedido de Jonas em 17/11/2026, item 5 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`
Emenda: `2026-10-06-modelagem-dominio-design.md` (seções 5, 6 e 10; texto na seção 9 deste documento)

## 1. Objetivo

O escritório consulta os processos toda semana no site do tribunal. Hoje o sistema só tem o campo Observações, um
texto único que se sobrescreve a cada edição. O pedido é um histórico: a cada consulta, quem consultou anota o
andamento encontrado, com a data e a hora da consulta e, se houver, a data da última movimentação no tribunal. A
ficha do processo mostra esse histórico, e a lista de processos mostra quando cada um foi consultado pela última vez,
com um filtro para achar os que ainda não foram consultados na semana.

> Na "aba" processos, quando você cria ou edita é possível acrescentar observações. Além disso, como fazemos as
> consulta semanais dos processos seria interessante um campo de "consultas e atualizações" indicando qual era a
> situação do processo quando foi consultado pela última vez, isso com data e horários da atualização e consulta.
> — Jonas, 17/11/2026

### Critérios de sucesso

- Toda consulta registrada mostra quem a registrou, quando consultou e o que encontrou.
- Uma consulta corrigida nunca perde o que dizia antes: as versões anteriores ficam visíveis na própria ficha, com
  quem escreveu cada uma e quando.
- Nenhuma consulta é apagada.
- Na lista de processos, a equipe vê a data da última consulta de cada processo e filtra os que estão sem consulta
  nos últimos 7 dias.
- Registrar ou corrigir uma consulta nunca entra em conflito com quem está editando os dados do processo, e nunca
  muda a situação do processo.

### Fora do escopo

Apagar consulta (não existe por enquanto); mudar a situação do processo (Ativo, Suspenso, Arquivado, Encerrado) a
partir da consulta; consulta automática ao tribunal; importar o histórico do sistema antigo (o PDF "Relatório
Processual"); lembrete de consulta semanal (seria assunto da issue #11); quadro de "processos sem consulta" na tela
inicial (seria assunto da #12); mostrar as consultas ao cliente no portal (o portal não mostra processos).

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| O que se anota | Texto livre com o andamento encontrado (ex.: "Concluso para sentença") | Dono do produto |
| Situação do processo | A consulta não a muda; o painel "Situação" continua o único lugar para isso | Dono do produto |
| Datas | Data e hora da consulta (vem com o momento atual, corrigível) e data opcional da última movimentação no tribunal | Dono do produto |
| Quem registra | Toda a equipe: Diretoria e Produção | Dono do produto |
| Correção | Pode corrigir, guardando as versões anteriores, visíveis na ficha; quem corrige: o autor e a Diretoria | Dono do produto (quem corrige: sugestão aceita) |
| Exclusão | Não existe | Dono do produto |
| Lista de processos | Coluna "Última consulta" e filtro "Sem consulta nos últimos 7 dias" | Dono do produto |
| Agregado | `ProcessoConsulta` é agregado próprio, fora de `Processo` (como `AtividadeComentario`) | Proposta |
| Versões anteriores | Tabela própria, somente de inserção, dentro do agregado `ProcessoConsulta` | Proposta |
| Limite do texto | 4.000 caracteres, o do comentário de atividade | Proposta |
| Observações | Continua igual | Proposta |

### Abordagens consideradas para guardar as correções

1. **Registro atual + tabela de versões anteriores (escolhida).** `ProcessoConsulta` guarda sempre a versão
   vigente. Corrigir copia a versão vigente para `ProcessoConsultaVersao` (somente inserção) e aplica a nova. A
   lista, a coluna e o filtro leem só a tabela de consultas, sem saber de versões; as versões só são lidas quando
   alguém pede para vê-las.
2. **Cada correção é um registro novo que substitui o anterior.** Tudo numa tabela só, com um apontador para o
   registro substituído. Descartada: toda consulta da lista, da coluna e do filtro teria de excluir os substituídos,
   e "quem registrou" e "quando registrou" ficariam espalhados pela cadeia.
3. **Só a trilha de auditoria.** A auditoria já guarda o antes e o depois de cada alteração. Descartada pelo dono do
   produto: a trilha é só da Diretoria e não aparece na ficha; o histórico precisa ficar à vista de quem lê o
   processo.

Também descartado: pôr as consultas dentro do agregado `Processo`. Registrar uma consulta regravaria o processo e
bateria no controle de concorrência dele ("O processo foi alterado por outra pessoa…") enquanto um diretor edita os
dados. Fora do agregado, as duas coisas não se tocam.

## 3. Domínio

### `ProcessoConsulta` (agregado novo, em `Domain/Cadastros`)

| Campo | Regra |
|---|---|
| `ProcessoId` | Obrigatório; não muda |
| `AutorId` | Obrigatório; o usuário que registrou; não muda. Decide quem pode corrigir |
| `RegistradaEm` | Momento do registro (UTC), pelo relógio do servidor; não muda |
| `ConsultadaEm` | Obrigatório. Data e hora da consulta (UTC); não pode ser futura nem anterior a 2000 |
| `UltimaMovimentacaoEm` | Opcional. Data (sem hora) da última movimentação vista no tribunal; não pode ser anterior a 2000 nem posterior ao dia da consulta no fuso do escritório |
| `Texto` | Obrigatório; aparado; até 4.000 caracteres. Mensagem: "Escreva o andamento encontrado." |
| `NumeroDaVersao` | 1 no registro; aumenta em 1 a cada correção |
| `VersaoEscritaPor`, `VersaoEscritaEm` | Quem escreveu a versão vigente e quando. No registro, iguais a `AutorId` e `RegistradaEm`; numa correção, quem corrigiu e o momento da correção |
| `Versao` | Versão da linha, mantida pelo banco (concorrência otimista, como em `Processo`); `[NaoAuditar]` |

Operações:

- `Registrar(processoId, autorId, consultadaEm, ultimaMovimentacaoEm, diaDaConsulta, texto, agoraUtc)`. O dia da
  consulta no fuso do escritório vem de quem chama (o domínio não conhece o fuso) e só serve para validar a data da
  movimentação.
- `Corrigir(usuarioId, podeCorrigirQualquer, numeroDaVersaoVista, consultadaEm, ultimaMovimentacaoEm, diaDaConsulta,
  texto, agoraUtc)`, nesta ordem:
  1. Recusa quem não é o autor, a menos que `podeCorrigirQualquer` (Diretoria): "Só quem registrou a consulta e a
     Diretoria podem corrigi-la."
  2. Recusa se `numeroDaVersaoVista` difere de `NumeroDaVersao`: exceção de conflito, que vira "Esta consulta foi
     corrigida por outra pessoa. Recarregue e tente novamente."
  3. Valida os campos novos como no registro.
  4. Se nada mudou (mesma data e hora, mesma movimentação, mesmo texto já aparado), não faz nada e devolve que não
     houve mudança. Nenhuma versão é criada.
  5. Senão, acrescenta uma `ProcessoConsultaVersao` com a versão vigente, aplica os campos novos, soma 1 a
     `NumeroDaVersao` e carimba `VersaoEscritaPor` e `VersaoEscritaEm`.

Registrar e corrigir valem em qualquer situação do processo, inclusive arquivado e encerrado.

### `ProcessoConsultaVersao` (dentro do agregado `ProcessoConsulta`)

| Campo | Regra |
|---|---|
| `ConsultaId` | A consulta corrigida |
| `Numero` | O número que a versão tinha (1, 2, …); único por consulta |
| `ConsultadaEm`, `UltimaMovimentacaoEm`, `Texto` | Cópia exata da versão substituída |
| `EscritaPor`, `EscritaEm` | Quem escreveu essa versão e quando (copiados de `VersaoEscritaPor` e `VersaoEscritaEm`) |

- Somente inserção: nunca é alterada nem excluída. O código não oferece operação para isso.
- Não é carregada para corrigir: a correção só acrescenta.

### `Processo`

Não muda. As consultas não fazem parte do agregado e não carimbam a última alteração do processo.

## 4. Casos de uso (em `Application/Cadastros`)

| Requisição | Quem | O que faz |
|---|---|---|
| `RegistrarConsultaDoProcesso(ProcessoId, ConsultadaEm, UltimaMovimentacaoEm?, Texto)` | Diretoria e Produção | Cria a consulta. Devolve o Id |
| `CorrigirConsultaDoProcesso(ConsultaId, NumeroDaVersaoVista, ConsultadaEm, UltimaMovimentacaoEm?, Texto)` | O autor e a Diretoria | Corrige a consulta, guardando a versão anterior. Devolve se houve mudança |
| `ListarConsultasDoProcesso(ProcessoId, Todas)` | Diretoria e Produção | As consultas do processo, da mais recente para a mais antiga (por `ConsultadaEm`, depois `RegistradaEm`). Sem `Todas`, as 10 primeiras; sempre com o total |
| `ListarVersoesDaConsulta(ConsultaId)` | Diretoria e Produção | As versões anteriores de uma consulta, da mais nova para a mais antiga |
| `ListarProcessos(…, SemConsultaRecente)` | Como hoje | Ganha o filtro; cada item ganha `UltimaConsultaEm` |

Regras comuns:

- Usuário de cliente não alcança nenhuma delas (não são marcadas como abertas ao cliente). Sem ator: `AcessoNegado`.
- Processo inexistente: `NaoEncontrado`, "Processo não encontrado." Consulta inexistente: `NaoEncontrado`, "Consulta
  não encontrada."
- `ConsultadaEm` chega em UTC (`Kind = Utc`); a tela converte do fuso do escritório. O caso de uso calcula o dia da
  consulta no fuso do escritório e o entrega ao domínio. O limite de "não futura" usa `IRelogio`.
- Erro de domínio: `Validacao`, com a mensagem. Versão vista diferente ou gravação concorrente (a `Versao` da linha):
  `Conflito`, "Esta consulta foi corrigida por outra pessoa. Recarregue e tente novamente."
- Cada item da lista traz: Id, `ConsultadaEm`, `UltimaMovimentacaoEm`, `Texto`, nome do autor, `RegistradaEm`,
  `NumeroDaVersao`, nome de quem escreveu a versão vigente e `VersaoEscritaEm`, e se o ator pode corrigir (autor ou
  Diretoria). Autor de nome desconhecido aparece como "Autor não identificado", como nos comentários.

### Filtro e coluna da lista de processos

- `ProcessoResumo` ganha `UltimaConsultaEm` (UTC, anulável): o maior `ConsultadaEm` das consultas do processo. As
  outras telas que usam `ProcessoResumo` (formulários de atividade e de evento, ficha do cliente) ignoram o campo.
- `FiltroDeProcessos` e `ListarProcessos` ganham `SemConsultaRecente` (padrão falso). Ligado, ficam só os processos
  sem nenhuma consulta com `ConsultadaEm` a partir do início, no fuso do escritório, do dia `hoje − 6`. Ou seja,
  "últimos 7 dias" são hoje e os seis dias anteriores. Assim, quem consulta toda segunda vê, na segunda seguinte,
  os processos consultados na segunda anterior como pendentes. Processo nunca consultado sempre entra.
- O filtro combina com a busca, o cliente e a situação. A contagem "Todas · N" (os processos em qualquer situação)
  passa a respeitar também esse filtro.
- O `Detalhe` da auditoria de `ListarProcessos` inclui `SemConsultaRecente`.
- Índice em `(processo_id, consultada_em)` para a coluna e o filtro.

## 5. Telas

### Ficha do processo: painel "Consultas e atualizações"

Um componente próprio, `ConsultasDoProcesso.razor` (em `Components/Processos/`), no molde de
`ComentariosDaAtividade.razor`: carrega a sua lista, avisa a página de acesso encerrado e informa a contagem para a
aba.

- **Onde.** Desktop: coluna da esquerda, abaixo de "Observações". Tablet e celular: aba nova "Consultas", com a
  contagem total, entre "Clientes" e "Situação". Aparece para Diretoria e Produção.
- **Registrar.** No topo do painel, o botão "Registrar consulta" abre o formulário ali mesmo:
  - "Consultado em": data e hora (minuto), preenchida com o momento atual no fuso do escritório;
  - "Última movimentação no tribunal": data, opcional;
  - "Andamento encontrado": texto, obrigatório, com o limite de 4.000 caracteres no campo;
  - botões "Registrar" e "Cancelar". Depois de registrar, a lista recarrega, o formulário fecha e aparece o aviso
    "Consulta registrada.".
- **Cada consulta na lista**, da mais recente para a mais antiga:

  ```
  12/12/2026 09:40 · Ana Souza                                      [Corrigir]
  Última movimentação: 10/12/2026
  Concluso para sentença desde 10/12.
  Corrigida em 12/12/2026 11:05 por Carla Lima · Ver versões anteriores (1)
  ```

  - Cabeça: data e hora da consulta (fuso do escritório) e o nome de quem registrou.
  - "Última movimentação: …" só quando informada.
  - O texto mantém as quebras de linha.
  - Só nas corrigidas (`NumeroDaVersao > 1`): "Corrigida em … por …" (quem escreveu a versão vigente e quando) e o
    botão "Ver versões anteriores (N)", com N = `NumeroDaVersao − 1`.
  - "Corrigir" só aparece para quem pode corrigir.
- **Versões anteriores.** "Ver versões anteriores" carrega as versões e as mostra logo abaixo da consulta, recuadas,
  da mais nova para a mais antiga, cada uma com "Versão N · escrita por <nome> em <data e hora>", a data da consulta,
  a movimentação e o texto daquela versão. O mesmo botão, agora "Ocultar versões anteriores", fecha a lista.
- **Corrigir.** Troca a consulta, no lugar, pelo mesmo formulário do registro, preenchido com a versão vigente, com
  "Salvar correção" e "Cancelar". O formulário leva o número da versão vista. Se nada mudou: "Nada foi alterado." e
  o formulário fecha. Se mudou: a lista recarrega e aparece "Consulta corrigida.". Conflito: mostra a mensagem e
  recarrega a lista.
- **Muitas consultas.** Mostra as 10 mais recentes; abaixo, "Mostrar todas (N)" carrega o resto.
- **Vazio**: "Nenhuma consulta registrada." Erro de consulta nunca aparece como lista vazia (usa `EstadoDaLista`).

### Lista de processos

- Desktop: coluna "Última consulta" entre "Parte contrária" e "Situação", com a data (dd/MM/aaaa, no fuso do
  escritório) ou "Nunca". Na barra de filtros, uma caixa de marcar "Sem consulta nos últimos 7 dias", aplicada pelo
  "Buscar", como o seletor de situação.
- Tablet e celular: um chip de ligar e desligar "Sem consulta há 7 dias", separado do grupo de situação, aplicado ao
  toque. Cada cartão ganha a linha "Última consulta: dd/MM/aaaa" ou "Nunca consultado".

## 6. Auditoria

- Registrar e corrigir entram na trilha pelo interceptor, como qualquer entidade: criação da `ProcessoConsulta`,
  alteração dela (de/para) e criação da `ProcessoConsultaVersao`.
- `ListarConsultasDoProcesso` registra `Listou` no recurso `ProcessoConsulta`, com o processo em `RecursoId` e
  `Todas` em `Detalhe`.
- `ListarVersoesDaConsulta` registra `Listou` no recurso `ProcessoConsultaVersao`, com a consulta em `RecursoId`.
- Produção que tenta corrigir consulta alheia recebe `Validacao`. A tela nem mostra o botão, então isso só acontece
  com uma requisição forjada ou com uma tela desatualizada. Não gera evento de acesso negado, porque a Produção lê a
  consulta legitimamente.

## 7. Testes

- **Domínio, sem banco.**
  - Registrar: texto vazio, longo demais e aparado; consulta futura e anterior a 2000; movimentação posterior ao dia
    da consulta e anterior a 2000.
  - Corrigir: pelo autor; pela Diretoria; recusa de outro usuário; versão vista diferente; correção sem mudança (não
    cria versão); correção com mudança (versão copiada com os valores e o autor da versão substituída, número
    somado, carimbos novos); duas correções seguidas (versões 1 e 2 guardadas).
- **Aplicação e integração (Postgres de teste, como os demais).**
  - Registrar e corrigir por Diretoria e Produção.
  - Usuário de cliente recusado.
  - Processo e consulta inexistentes.
  - Conflito por versão vista e por gravação concorrente.
  - Ordem da lista; corte em 10, com o total.
  - Versões em ordem.
  - `UltimaConsultaEm` na lista de processos.
  - Filtro `SemConsultaRecente`: nunca consultado entra; consultado hoje e há 6 dias sai; consultado há 7 dias
    entra; limite do dia no fuso do escritório; combinação com situação; contagem "Todas".
  - Registros de auditoria das listagens.
- **Tela (bUnit, onde o projeto já testa componentes).**
  - Botão "Corrigir" só para autor e Diretoria.
  - "Corrigida em … por …" e "Ver versões anteriores (N)" só nas corrigidas.
  - Aviso de lista vazia e de erro.

## 8. Para o construtor

- Seguir os moldes existentes: `AtividadeComentario` e `ComentarAtividade` (entidade fora do agregado e caso de
  uso), `ComentariosDaAtividade.razor` (painel com lista, formulário e aviso), `Evento` (versão vista enviada pela
  tela).
- Migração nova com as duas tabelas (nomes no padrão das existentes, por exemplo `processo_consultas` e
  `processo_consulta_versoes`), chaves estrangeiras sem cascata e índice único `(consulta_id, numero)`. Outras
  issues do épico também criam migração: no merge, quem chegar depois regenera a sua sobre o snapshot atualizado.
- O cálculo do início do dia `hoje − 6` no fuso do escritório fica na infraestrutura (o fuso está lá, em
  `CalendarioDoEscritorio`). Como entregar esse instante ao repositório é escolha do construtor.
- Rótulos e mensagens exatamente como nesta spec.

## 9. Emendas à `2026-10-06-modelagem-dominio-design.md`

A aplicar junto com a implementação.

**Seção 5, matriz de acesso**: linha nova, depois de "Clientes e processos":

| Recurso | Diretoria | Produção | Cliente |
|---|---|---|---|
| Consultas do processo | Registra, lê e corrige todas | Registra e lê todas; corrige as que registrou | Sem acesso |

**Seção 6**: depois das regras de `Processo`, subseção nova:

> ### ProcessoConsulta
>
> O histórico de "Consultas e atualizações" do processo. É agregado próprio, fora de `Processo`: registrar ou
> corrigir uma consulta não altera o processo, não carimba a última alteração dele nem muda a situação. O desenho
> completo está em `2026-12-14-consultas-do-processo-design.md`.
>
> | Campo | Regra |
> |---|---|
> | `ProcessoId`, `AutorId`, `RegistradaEm` | Fixados no registro |
> | `ConsultadaEm` | Obrigatório; não futuro nem anterior a 2000 |
> | `UltimaMovimentacaoEm` | Data opcional; não anterior a 2000 nem posterior ao dia da consulta no fuso do escritório |
> | `Texto` | Obrigatório, até 4.000 caracteres, aparado |
> | `NumeroDaVersao`, `VersaoEscritaPor`, `VersaoEscritaEm` | A versão vigente e quem a escreveu |
>
> `ProcessoConsultaVersao` (dentro do agregado): cópia de cada versão substituída por uma correção, com quem a
> escreveu e quando. Somente inserção.
>
> - Toda a equipe registra, em qualquer situação do processo. Corrigem o autor e a Diretoria. Não há exclusão.
> - A correção envia o número da versão vista; se a consulta mudou nesse intervalo, é recusada ("Esta consulta foi
>   corrigida por outra pessoa. Recarregue e tente novamente."). Correção sem mudança não cria versão.
> - A lista de processos mostra a última consulta de cada um e filtra os sem consulta nos últimos 7 dias (hoje e os
>   seis dias anteriores, no fuso do escritório).

**Seção 10, consultas registradas**: item novo:

> - Em consultas do processo: listar as consultas de um processo registra `Listou` no recurso `ProcessoConsulta`,
>   com o processo em `RecursoId`; listar as versões anteriores de uma consulta registra `Listou` no recurso
>   `ProcessoConsultaVersao`, com a consulta em `RecursoId`.

**Seção de fora do escopo do portal**: as consultas do processo também não chegam ao cliente, como os processos.
