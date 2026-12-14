# Consultas e atualizações do processo

Data: 2026-12-14
Estado: implementado (branch da issue #9); desenho aprovado pelo dono do produto, revisado (Fable 5.2, "aprovada com
ajustes") e ajustado; desvios da implementação na seção 11
Origem: issue #9 (épico #5, "Melhorias de dezembro"); pedido de Jonas em 17/11/2026, item 5 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`
Emenda: `2026-10-06-modelagem-dominio-design.md` (seções 3, 5, 6, 10 e 13; texto na seção 10 deste documento)
Relacionada: issue #8 (`2026-12-14-exportacao-da-produtividade-design.md`, seção 3.6), que também leva o fuso do
escritório para a Application pela mesma porta (seção 4.1)

## 1. Objetivo

O escritório consulta os processos toda semana no site do tribunal. Hoje o sistema só tem o campo Observações, um
texto único que se sobrescreve a cada edição. O pedido é um histórico: a cada consulta, quem consultou anota o
andamento encontrado, com a data e a hora da consulta e, se houver, a data da última movimentação no tribunal. A
ficha do processo mostra esse histórico. A lista de processos mostra quando cada um foi consultado pela última vez
e tem um filtro para achar os processos ativos sem consulta nos últimos 7 dias (janela móvel: hoje e os seis dias
anteriores).

> Na "aba" processos, quando você cria ou edita é possível acrescentar observações. Além disso, como fazemos as
> consulta semanais dos processos seria interessante um campo de "consultas e atualizações" indicando qual era a
> situação do processo quando foi consultado pela última vez, isso com data e horários da atualização e consulta.
> — Jonas, 17/11/2026

**Termo.** Neste documento, "consulta" é a consulta processual que a equipe faz no tribunal e anota no sistema. A
leitura de dados registrada pela auditoria (`IConsultaAuditavel`, `RegistroAcesso`) é chamada de "leitura
auditada", para não confundir.

### Critérios de sucesso

- Toda consulta registrada mostra quem a registrou, quando consultou e o que encontrou. Quando a data da consulta foi
  ajustada à mão, mostra também quando foi registrada.
- Uma consulta corrigida nunca perde o que dizia antes: as versões anteriores ficam visíveis na própria ficha, com
  quem escreveu cada uma e quando.
- Nenhuma consulta é apagada.
- Na lista de processos, a equipe vê a data da última consulta de cada processo e filtra os processos **ativos** sem
  consulta nos últimos 7 dias, com os nunca consultados e os consultados há mais tempo primeiro.
- Registrar ou corrigir uma consulta nunca muda a situação do processo, nem a sua última alteração, nem a versão da
  linha.

### Fora do escopo

- Apagar consulta (não existe por enquanto).
- Mudar a situação do processo (Ativo, Suspenso, Arquivado, Encerrado) a partir da consulta.
- Consulta automática ao tribunal.
- Importar o histórico do sistema antigo (o PDF "Relatório Processual"). Consequência: na entrada em produção, todos
  os processos aparecem com "Nunca" na coluna "Última consulta" e todos os ativos entram no filtro, até a equipe
  registrar a primeira rodada de consultas.
- Lembrete de consulta semanal (seria assunto da issue #11).
- Quadro de "processos sem consulta" na tela inicial (seria assunto da #12).
- Mostrar as consultas ao cliente. O portal mostra, na linha do andamento, só o número ou o título do processo da
  atividade (`Andamento.razor`); as consultas não chegam ao cliente.

## 2. Decisões

| Tema | Decisão | De quem |
|---|---|---|
| O que se anota | Texto livre com o andamento encontrado (ex.: "Concluso para sentença") | Dono do produto |
| Situação do processo | A consulta não a muda; o painel "Situação" continua o único lugar para isso | Dono do produto |
| Datas | Data e hora da consulta (vêm com o momento atual, corrigíveis) e data opcional da última movimentação no tribunal | Dono do produto |
| "Registrada em" | Mostrado quando difere da data e hora da consulta | Coordenador, pela sugestão do revisor |
| Quem registra | Toda a equipe: Diretoria e Produção | Dono do produto |
| Correção | Pode corrigir, guardando as versões anteriores, visíveis na ficha; corrigem o autor e a Diretoria | Dono do produto |
| Exclusão | Não existe | Dono do produto |
| Lista de processos | Coluna "Última consulta" e filtro "Sem consulta nos últimos 7 dias" | Dono do produto |
| Filtro | Só processos ativos; janela móvel de hoje e os seis dias anteriores, no fuso do escritório; nunca consultados e consultados há mais tempo primeiro | Dono do produto |
| Agregado | `ProcessoConsulta` é agregado próprio, fora de `Processo` (como `AtividadeComentario`) | Proposta |
| Versões anteriores | Tabela própria, somente de inserção, dentro do agregado `ProcessoConsulta` | Proposta |
| Limite do texto | 4.000 caracteres, o do comentário de atividade | Proposta |
| Precisão | Minuto: o domínio trunca a data e hora da consulta ao minuto | Proposta |
| Observações | Continua igual | Proposta |

### Abordagens consideradas para guardar as correções

1. **Registro atual + tabela de versões anteriores (escolhida).** `ProcessoConsulta` guarda sempre a versão
   vigente. Corrigir copia a versão vigente para `ProcessoConsultaVersao` (somente inserção) e aplica a nova. A
   lista, a coluna e o filtro leem só a tabela de consultas, sem saber de versões; as versões só são lidas quando
   alguém pede para vê-las.
2. **Cada correção é um registro novo que substitui o anterior.** Tudo numa tabela só, com um apontador para o
   registro substituído. Descartada: toda leitura da lista, da coluna e do filtro teria de excluir os substituídos,
   e "quem registrou" e "quando registrou" ficariam espalhados pela cadeia.
3. **Só a trilha de auditoria.** A auditoria já guarda o antes e o depois de cada alteração. Descartada pelo dono do
   produto: a trilha é só da Diretoria e não aparece na ficha; o histórico precisa ficar à vista de quem lê o
   processo.

Também descartado: pôr as consultas dentro do agregado `Processo`. Cada registro passaria a carregar o processo com
os vínculos de cliente (`ObterPorIdAsync` inclui `Clientes`). Gravar regravaria a linha do processo, carimbando a
última alteração dele (`AtualizadoEm`/`AtualizadoPor`) e mudando a versão da linha, sem que nenhum dado do processo
tivesse mudado, e a trilha de auditoria do processo se encheria de alterações vazias. Fora do agregado, registrar uma
consulta não toca no processo.

## 3. Domínio

### `ProcessoConsulta` (agregado novo, em `Domain/Cadastros`)

| Campo | Regra |
|---|---|
| `ProcessoId` | Obrigatório; não muda |
| `AutorId` | Obrigatório; o usuário que registrou; não muda. Decide quem pode corrigir |
| `RegistradaEm` | Momento do registro (UTC), pelo relógio do servidor; não muda |
| `ConsultadaEm` | Obrigatório. Data e hora da consulta (UTC), truncada ao minuto; não pode ser futura nem anterior a 01/01/2000 |
| `UltimaMovimentacaoEm` | Opcional. Data (sem hora) da última movimentação vista no tribunal; não pode ser anterior a 01/01/2000 nem posterior ao dia da consulta no fuso do escritório |
| `Texto` | Obrigatório; aparado; até 4.000 caracteres |
| `NumeroDaVersao` | 1 no registro; aumenta em 1 a cada correção |
| `VersaoEscritaPor`, `VersaoEscritaEm` | Quem escreveu a versão vigente e quando. No registro, iguais a `AutorId` e `RegistradaEm`; numa correção, quem corrigiu e o momento da correção |
| `Versao` | Versão da linha, mantida pelo banco (`xmin`, concorrência otimista, como em `Processo`); `[NaoAuditar]` |

Operações:

- `Registrar(processoId, autorId, consultadaEm, ultimaMovimentacaoEm, diaDaConsulta, texto, agoraUtc)`. O dia da
  consulta no fuso do escritório vem de quem chama (o domínio não conhece o fuso) e só serve para validar a data da
  movimentação. `consultadaEm` e `agoraUtc` precisam estar em UTC (`ArgumentException` se não, como em
  `AtividadeComentario`).
- `Corrigir(escritorId, consultadaEm, ultimaMovimentacaoEm, diaDaConsulta, texto, agoraUtc)`:
  1. Valida os campos novos como no registro.
  2. Se nada mudou (mesma data e hora já truncada, mesma movimentação, mesmo texto já aparado), não faz nada e
     devolve `false`. Nenhuma versão é criada.
  3. Senão, acrescenta uma `ProcessoConsultaVersao` com a versão vigente, aplica os campos novos, soma 1 a
     `NumeroDaVersao`, carimba `VersaoEscritaPor` e `VersaoEscritaEm` e devolve `true`.

Quem pode corrigir e a versão vista são conferidos no caso de uso (seção 4), no molde de `SalvarEvento`. O domínio
só guarda as regras dos dados e das versões.

Registrar e corrigir valem em qualquer situação do processo, inclusive arquivado e encerrado.

Mensagens do domínio (`ExcecaoDeDominio`):

| Caso | Mensagem |
|---|---|
| Texto vazio | "Escreva o andamento encontrado." |
| Texto acima de 4.000 caracteres | "O andamento deve ter até 4.000 caracteres." |
| Consulta futura | "A data da consulta não pode estar no futuro." |
| Consulta anterior a 2000 | "A data da consulta deve ser a partir do ano 2000." |
| Movimentação anterior a 2000 | "A data da última movimentação deve ser a partir do ano 2000." |
| Movimentação posterior ao dia da consulta | "A última movimentação não pode ser posterior à data da consulta." |

### `ProcessoConsultaVersao` (dentro do agregado `ProcessoConsulta`)

| Campo | Regra |
|---|---|
| `ConsultaId` | A consulta corrigida |
| `Numero` | O número que a versão tinha (1, 2, …); único por consulta |
| `ConsultadaEm`, `UltimaMovimentacaoEm`, `Texto` | Cópia exata da versão substituída |
| `EscritaPor`, `EscritaEm` | Quem escreveu essa versão e quando (copiados de `VersaoEscritaPor` e `VersaoEscritaEm`) |

- Herda de `Entidade`, como toda entidade mapeada (o interceptor de auditoria só enxerga `Entries<Entidade>()`, e o
  teste `Todo_tipo_mapeado_deriva_de_Entidade_e_nenhum_e_dependente` exige). Segue o molde de
  `AtividadeHistoricoStatus`: construtor interno, só criado por `ProcessoConsulta.Corrigir`, sem nenhum método que
  a altere.
- Somente inserção, garantido também na gravação: `GarantirSomenteInsercao` (no `AuditoriaInterceptor`) passa a
  recusar alteração ou exclusão de `ProcessoConsultaVersao`, como já recusa as de `RegistroAuditoria` e
  `RegistroAcesso`.
- Não é carregada para corrigir: a correção só acrescenta.

### `Processo`

Não muda. As consultas não fazem parte do agregado, não carimbam a última alteração do processo e não mudam a versão
da linha dele.

## 4. Casos de uso (em `Application/Cadastros`)

### 4.1 Fuso do escritório na Application

O caso de uso precisa do dia da consulta no fuso do escritório, e o filtro precisa do início de um dia em UTC. Hoje a
porta `ICalendarioDoEscritorio` só tem `Hoje`, e essas contas só existem na Web (`FusoDoEscritorio`).

A issue #8 (seção 3.6 da sua spec) estende a mesma porta, e esta spec usa os mesmos nomes:

- `ICalendarioDoEscritorio.ParaLocal(DateTime utc)`: a data e hora no fuso do escritório. O dia é
  `DateOnly.FromDateTime(ParaLocal(utc))`.
- `ICalendarioDoEscritorio.InicioDoDiaEmUtc(DateOnly dia)`: o instante UTC em que o dia começa no fuso do
  escritório, com a mesma política de horário de verão de `FusoDoEscritorio`.
- Uma só implementação, `CalendarioDoEscritorio` na Infrastructure. `FusoDoEscritorio`, da Web, delega esses dois
  cálculos a ela ou a uma função comum, para a regra não divergir.

Quem implementar primeiro (esta issue ou a #8) cria a extensão; a outra reaproveita. No merge, as duas devem
convergir para os mesmos membros.

### 4.2 Requisições

| Requisição | Quem | O que faz |
|---|---|---|
| `RegistrarConsultaDoProcesso(ProcessoId, ConsultadaEm, UltimaMovimentacaoEm?, Texto)` | Diretoria e Produção | Cria a consulta. Devolve o Id |
| `CorrigirConsultaDoProcesso(ConsultaId, NumeroDaVersaoVista, ConsultadaEm, UltimaMovimentacaoEm?, Texto)` | O autor e a Diretoria | Corrige a consulta, guardando a versão anterior. Devolve se houve mudança |
| `ListarConsultasDoProcesso(ProcessoId, Todas)` | Diretoria e Produção | As consultas do processo, da mais recente para a mais antiga. Sem `Todas`, as 10 primeiras; sempre com o total |
| `ListarVersoesDaConsulta(ConsultaId)` | Diretoria e Produção | As versões anteriores de uma consulta, da mais nova para a mais antiga (`Numero` decrescente) |
| `ListarProcessos(…, SemConsultaRecente)` | Como hoje | Ganha o filtro; cada item ganha `UltimaConsultaEm` |

Ordem da lista de consultas: `ConsultadaEm` decrescente, depois `RegistradaEm` decrescente, depois `Id` decrescente
(o desempate final pelo Id, como em `ComentarioRepositorio`).

### 4.3 Regras comuns

- Usuário de cliente não alcança nenhuma delas (não são marcadas como abertas ao cliente). Sem ator: `AcessoNegado`.
- Processo inexistente: `NaoEncontrado`, "Processo não encontrado." Consulta inexistente: `NaoEncontrado`, "Consulta
  não encontrada."
- `ConsultadaEm` chega em UTC; senão, `Validacao`, "A data da consulta deve estar em UTC." A tela converte do fuso do
  escritório. O caso de uso calcula o dia da consulta (`ICalendarioDoEscritorio.ParaLocal`) e o entrega ao domínio.
  O "agora" vem de `IRelogio`.
- Erro de domínio: `Validacao`, com a mensagem.
- `CorrigirConsultaDoProcesso` confere, nesta ordem:
  1. ator;
  2. existência da consulta;
  3. quem corrige: o autor ou a Diretoria. Senão, responde `Validacao`, "Só quem registrou a consulta e a Diretoria
     podem corrigi-la.", e registra à mão o evento de segurança `acesso_negado` (recurso `ProcessoConsulta`, com o Id
     da consulta e `{ requisicao = "CorrigirConsultaDoProcesso", resposta = "validacao" }`), no molde de
     `AcessoAAtividade.RegistrarNegadoAsync`. A Produção lê a consulta legitimamente, por isso a resposta não finge
     que ela não existe;
  4. versão vista: se `NumeroDaVersaoVista` difere de `NumeroDaVersao`, `Conflito`, "Esta consulta foi corrigida por
     outra pessoa. Confira a versão atual." Como no `SalvarEvento`, a comparação é no manipulador;
  5. os dados, pelo domínio. Gravação concorrente, pela `Versao` da linha (`ExcecaoDeConcorrencia`), responde o
     mesmo `Conflito`.
- Cada item da lista traz:
  - Id, `ConsultadaEm`, `UltimaMovimentacaoEm`, `Texto`, `RegistradaEm`, `NumeroDaVersao` e `VersaoEscritaEm`;
  - o nome do autor e o nome de quem escreveu a versão vigente;
  - `PodeCorrigir`: verdadeiro se o ator é o autor ou é da Diretoria.

  Cada versão anterior traz `Numero`, `ConsultadaEm`, `UltimaMovimentacaoEm`, `Texto`, `EscritaEm` e o nome de quem
  a escreveu. Os nomes são lidos ignorando a exclusão lógica do usuário, como nos comentários. Nome desconhecido vem
  nulo, e a tela escreve "Autor não identificado", tanto para o autor quanto para quem escreveu uma versão.

### 4.4 Filtro, coluna e ordem da lista de processos

- `ProcessoResumo` ganha `UltimaConsultaEm` (UTC, anulável): o maior `ConsultadaEm` das consultas do processo. Ele é
  calculado por uma só leitura agrupada, só para os Ids da página (junto das leituras de áreas e clientes que
  `ListarAsync` já faz). Vale para todos os usos de `ListarProcessos`: a lista de processos e as buscas dos
  formulários de atividade e de evento e da ficha do cliente, que ignoram o campo.
- `FiltroDeProcessos` e `ListarProcessos` ganham `SemConsultaRecente` (padrão falso). Ligado:
  - **Situação:** ficam só os processos `Ativo`. A situação pedida na requisição é ignorada.
  - **Janela:** ficam só os processos sem nenhuma consulta com `ConsultadaEm` maior ou igual a
    `ICalendarioDoEscritorio.InicioDoDiaEmUtc(Hoje − 6)`, ou seja, sem consulta hoje nem nos seis dias anteriores. O
    processo consultado na segunda-feira passada volta a aparecer nesta segunda. O nunca consultado sempre entra.
  - **Ordem:** primeiro os nunca consultados, depois por `UltimaConsultaEm` crescente (consultado há mais tempo
    primeiro), depois por título e Id.
  - A busca e o cliente continuam valendo.
- Desligado, a ordem continua por título e Id, como hoje.
- `TodasAsSituacoes` (o "Todas · N" dos chips e o subtítulo "N processos" da página) é contado com o mesmo filtro,
  sem a situação. Com o filtro ligado, ele coincide com o total, porque só entram ativos.
- O `Detalhe` da leitura auditada de `ListarProcessos` inclui `SemConsultaRecente`.
- Índice em `(processo_id, consultada_em)` para a coluna, o filtro e a ordem.

## 5. Telas

### 5.1 Ficha do processo: painel "Consultas e atualizações"

Um componente próprio, `ConsultasDoProcesso.razor` (em `Components/Processos/`), no molde de
`ComentariosDaAtividade.razor`. Ele carrega a sua lista, avisa a página de acesso encerrado e informa a contagem
para a aba do celular.

**Reestruturação da ficha.** Hoje `ProcessoFicha.razor` desenha cada painel duas vezes: um bloco só do desktop e
outro de tablet e celular. Um componente com estado não pode ser desenhado duas vezes. A ficha passa a seguir o molde
de `AtividadeFicha.razor`:

- `ConsultasDoProcesso` aparece uma vez só, num invólucro de aba (`aj-aba-painel`, id `consultas-do-processo`), com
  `@key` igual ao Id do processo.
- Os painéis sem estado (Clientes, Dados, Observações, Situação) continuam nos invólucros de visão, como hoje.
- Posições:
  - **Desktop:** coluna da esquerda, abaixo de "Observações". A coluna da direita continua com "Dados" e "Situação".
  - **Tablet** (todos os painéis empilhados, sem abas): Dados, Clientes do processo, Observações, Consultas e
    atualizações, Situação (só Diretoria).
  - **Celular**, com abas: Dados (com Observações), Clientes, Consultas (com a contagem total), Situação (só
    Diretoria).
- Aparece para Diretoria e Produção.

**Registrar.** No topo do painel, o botão "Registrar consulta" abre o formulário ali mesmo:

- "Data da consulta" e "Hora da consulta": dois campos, como no formulário de evento, ambos obrigatórios. Vêm
  preenchidos com o momento atual no fuso do escritório, na precisão do minuto.
- "Última movimentação no tribunal": data, opcional.
- "Andamento encontrado": texto, obrigatório, com `maxlength` de 4.000.
- Botões "Registrar" e "Cancelar". "Cancelar" fecha o formulário e descarta o texto.
- Sem data ou sem hora, a tela não envia e mostra "Informe a data e a hora da consulta.".
- Depois de registrar, o formulário fecha, aparece o aviso "Consulta registrada." e a lista recarrega.

**Cada consulta na lista**, da mais recente para a mais antiga:

```
12/12/2026 09:40 · Ana Souza · registrada em 14/12/2026 08:15        [Corrigir]
Última movimentação: 10/12/2026
Concluso para sentença desde 10/12.
Corrigida em 14/12/2026 11:05 por Carla Lima · Ver versões anteriores (1)
```

- Cabeça: data e hora da consulta (fuso do escritório) e o nome de quem registrou.
- "registrada em …" só quando `RegistradaEm` e `ConsultadaEm` diferem, comparadas ao minuto no fuso do escritório.
- "Última movimentação: …" só quando informada.
- O texto mantém as quebras de linha.
- Só nas corrigidas (`NumeroDaVersao > 1`): "Corrigida em … por …" (quem escreveu a versão vigente e quando) e o
  botão "Ver versões anteriores (N)", com N = `NumeroDaVersao − 1`.
- "Corrigir" só aparece quando `PodeCorrigir`.

**Versões anteriores.** "Ver versões anteriores" carrega as versões e as mostra logo abaixo da consulta, recuadas, da
mais nova para a mais antiga. Cada uma traz:

- "Versão N · escrita por <nome> em <data e hora>";
- a data e a hora da consulta;
- a movimentação, quando houver;
- o texto daquela versão.

O mesmo botão, agora "Ocultar versões anteriores", fecha a lista. Se a leitura falhar, no lugar das versões aparece
"Não foi possível carregar as versões anteriores." com "Tentar de novo".

**Corrigir.** A consulta é trocada, no mesmo lugar, pelo mesmo formulário do registro, preenchido com a versão
vigente, com os botões "Salvar correção" e "Cancelar". O formulário guarda o número da versão vista. Respostas:

| Resposta | O que a tela faz |
|---|---|
| Nada mudou | "Nada foi alterado." O formulário fecha |
| Mudou | "Consulta corrigida." O formulário fecha e a lista recarrega |
| Conflito | Ver abaixo |
| Validação ou outra falha | A mensagem do servidor. O formulário fica como está |

No conflito:

- a tela mostra "Esta consulta foi corrigida por outra pessoa. Confira a versão atual.";
- relê a lista e mostra a versão vigente da consulta, só leitura, logo acima do formulário;
- o formulário fica com o que a pessoa digitou;
- o número da versão vista **não** muda sozinho;
- os botões passam a ser "Salvar por cima" (envia a correção com o número da versão que acabou de ser mostrada) e
  "Descartar minha correção" (fecha o formulário). É o mesmo princípio do `EventoFormulario`: o formulário
  permanece com o que foi digitado.

**Regras da tela:**

- **Um formulário por vez.** Enquanto o formulário de registro ou de correção está aberto, "Registrar consulta" e os
  "Corrigir" das outras consultas ficam desabilitados.
- **Muitas consultas.** Mostra as 10 mais recentes. Abaixo, "Mostrar todas (N)" carrega o resto e a lista passa a
  mostrar todas. Esse modo continua depois de registrar ou corrigir: a recarga pede todas.
- **Versões abertas.** Depois de uma correção, as versões abertas daquela consulta são relidas e continuam abertas.
  As de outras consultas ficam como estavam.
- **Vazio:** "Nenhuma consulta registrada."

Mensagens de falha:

| Caso | Mensagem |
|---|---|
| Falha ao ler a lista | "Não foi possível carregar as consultas do processo." (usa `EstadoDaLista`, com "Tentar de novo"; nunca aparece como lista vazia) |
| Registrada, mas a recarga falhou | "Consulta registrada, mas não foi possível atualizar a lista." |
| Corrigida, mas a recarga falhou | "Consulta corrigida, mas não foi possível atualizar a lista." |
| Falha sem mensagem do servidor, ao registrar | "Não foi possível registrar a consulta." |
| Falha sem mensagem do servidor, ao corrigir | "Não foi possível corrigir a consulta." |
| Acesso encerrado | A página trata, como nos comentários |
| Processo sumiu (`NaoEncontrado`) | A página recarrega o processo |

### 5.2 Lista de processos

**Desktop:**

- Coluna "Última consulta" entre "Parte contrária" e "Situação", com a data (dd/MM/aaaa, no fuso do escritório) ou
  "Nunca".
- Na barra de filtros, a caixa de marcar "Sem consulta nos últimos 7 dias", aplicada pelo "Buscar", como o seletor
  de situação.
- Com a caixa marcada, o seletor de situação fica desabilitado mostrando "Ativo".

**Tablet e celular:**

- O chip de ligar e desligar "Sem consulta há 7 dias", separado do grupo de situação, aplicado ao toque. Ligado, os
  chips de situação ficam desabilitados, com "Ativos" marcado.
- Cada cartão ganha a linha "Última consulta: dd/MM/aaaa" ou "Nunca consultado".

O subtítulo "N processos" e o "Todas · N" respeitam o filtro (seção 4.4).

## 6. Persistência

- Tabelas `processos_consultas` e `processos_consultas_versoes`, numa migração nova.
- Chaves estrangeiras, todas sem cascata:
  - `processos_consultas.processo_id` → `processos`;
  - `processos_consultas.autor_id` e `processos_consultas.versao_escrita_por` → `usuarios`;
  - `processos_consultas_versoes.consulta_id` → `processos_consultas`;
  - `processos_consultas_versoes.escrita_por` → `usuarios`.
- Índices: `(processo_id, consultada_em)` em `processos_consultas`; único `(consulta_id, numero)` em
  `processos_consultas_versoes`.
- `Versao` como `xmin`, como em `Processo`.
- Outras issues do épico também criam migração. No merge, quem chegar depois regenera a sua sobre o snapshot
  atualizado.

## 7. Auditoria

- Registrar e corrigir entram na trilha pelo interceptor, como qualquer entidade:
  - criação da `ProcessoConsulta`;
  - alteração dela (de/para);
  - criação da `ProcessoConsultaVersao`.
- Propriedades auditadas:
  - `ProcessoConsulta`: `AutorId`, `ConsultadaEm`, `NumeroDaVersao`, `ProcessoId`, `RegistradaEm`, `Texto`,
    `UltimaMovimentacaoEm`, `VersaoEscritaEm` e `VersaoEscritaPor`. A `Versao` tem `[NaoAuditar]`.
  - `ProcessoConsultaVersao`: `ConsultaId`, `ConsultadaEm`, `EscritaEm`, `EscritaPor`, `Numero`, `Texto` e
    `UltimaMovimentacaoEm`.
- Leituras auditadas (`RecursoId` nulo em listagens, como manda a modelagem; os filtros vão em `Detalhe`, como em
  `ListarComentariosDaAtividade`):
  - `ListarConsultasDoProcesso`: `Listou` no recurso `ProcessoConsulta`, `Detalhe = { ProcessoId, Todas }`;
  - `ListarVersoesDaConsulta`: `Listou` no recurso `ProcessoConsultaVersao`, `Detalhe = { ConsultaId }`.
- Correção por quem não pode: evento `acesso_negado` registrado à mão (seção 4.3).

## 8. Testes

### Domínio (unitários, sem banco)

- **Registrar:**
  - texto vazio, só espaços, com 4.000 caracteres (passa), com 4.001 (recusa) e aparado;
  - consulta futura; anterior a 2000; truncada ao minuto;
  - movimentação posterior ao dia da consulta; no mesmo dia (passa); anterior a 2000;
  - `NumeroDaVersao` 1; `VersaoEscritaPor` e `VersaoEscritaEm` iguais a autor e registro.
- **Corrigir:**
  - sem mudança devolve `false` e não cria versão;
  - com mudança, a versão copiada tem os valores e o escritor da versão substituída, o número soma 1 e os carimbos
    são do corretor;
  - duas correções seguidas guardam as versões 1 e 2;
  - validações iguais às do registro, sem alterar nada quando recusa.

### Aplicação e integração (Postgres de teste, como os demais)

- **Acesso:**
  - registrar por Diretoria e por Produção;
  - usuário de cliente recusado em todas as requisições;
  - processo inexistente; consulta inexistente;
  - `ConsultadaEm` fora de UTC.
- **Correção:**
  - pelo autor da Produção; pela Diretoria em consulta de outro;
  - Produção corrigindo consulta alheia: `Validacao` com a mensagem, nada gravado e evento `acesso_negado`
    registrado;
  - conflito por versão vista diferente e por gravação concorrente (`xmin`).
- **Processo intacto:** depois de registrar e de corrigir, a situação, o `AtualizadoEm`/`AtualizadoPor` e o `xmin`
  do processo continuam os mesmos.
- **Lista:**
  - ordem, com o desempate por `RegistradaEm` e por Id;
  - corte em 10, com o total; `Todas`;
  - `PodeCorrigir` por ator;
  - nomes de autor e de escritor de versão, inclusive de usuário excluído logicamente;
  - versões em ordem decrescente.
- **Lista de processos:**
  - `UltimaConsultaEm`;
  - filtro `SemConsultaRecente`:
    - o nunca consultado entra;
    - consultado hoje ou há 6 dias sai; há 7 dias entra;
    - o limite do dia é o do fuso do escritório (consulta às 23h30 locais do sétimo dia anterior);
    - suspenso, arquivado ou encerrado nunca entra, mesmo com a situação pedida;
    - a ordem é dos nunca consultados para os consultados há mais tempo;
    - a paginação respeita filtro e ordem;
    - o `TodasAsSituacoes` respeita o filtro;
  - `Detalhe` com o filtro.
- **Auditoria:**
  - trilha de registrar (criação) e de corrigir (alteração da consulta e criação da versão);
  - leituras auditadas com `RecursoId` nulo e o `Detalhe` previsto;
  - `GarantirSomenteInsercao` recusa alterar ou excluir uma `ProcessoConsultaVersao`;
  - `PropriedadesAuditadasTests` ganha as duas entidades com as listas da seção 7, e a `Versao` fica de fora pelo
    `[NaoAuditar]`.
- **Porta do calendário:** `ParaLocal` e `InicioDoDiaEmUtc` em `CalendarioDoEscritorio`, com os mesmos casos de
  horário de verão já testados em `FusoDoEscritorio`.

### Tela (bUnit, como os testes de componente existentes)

- **Painel da ficha:**
  - o formulário de registro abre com a data e a hora atuais do escritório;
  - sem data ou hora, mostra a mensagem e não envia;
  - "Consulta registrada." e a recarga;
  - "Corrigir" só com `PodeCorrigir`;
  - "registrada em …" só quando difere;
  - "Corrigida em … por …" e "Ver versões anteriores (N)" só nas corrigidas;
  - versões abrem e fecham;
  - "Nada foi alterado.";
  - conflito mantém o texto digitado, mostra a versão atual e oferece "Salvar por cima", que envia o número novo;
  - "Mostrar todas (N)" e o modo mantido após registrar;
  - um formulário por vez;
  - "Nenhuma consulta registrada." e o erro de leitura.
- **Ficha:** o contador da aba "Consultas" e o componente desenhado uma vez só.
- **Lista de processos:**
  - coluna com data e com "Nunca";
  - caixa do desktop e chip do celular enviam `SemConsultaRecente`;
  - situação desabilitada com o filtro;
  - linha do cartão com data e com "Nunca consultado".

## 9. Para o construtor

- **Moldes:**
  - `AtividadeComentario` e `ComentarAtividade`: entidade fora do agregado e caso de uso;
  - `AtividadeHistoricoStatus`: entidade de inserção dentro do agregado;
  - `SalvarEvento`: versão vista conferida no manipulador;
  - `ComentariosDaAtividade.razor`: painel com lista, formulário e aviso;
  - `AtividadeFicha.razor`: componente com estado desenhado uma vez;
  - `EventoFormulario.razor`: data e hora separadas e formulário que sobrevive ao conflito.
- Rótulos e mensagens exatamente como nesta spec.

## 10. Emendas à `2026-10-06-modelagem-dominio-design.md`

A aplicar junto com a implementação.

**Seção 3, contextos**: na linha de Cadastros, os agregados passam a ser `Cliente`, `Processo`, `ProcessoConsulta`
e `AreaAtuacao`. No diagrama, três linhas novas:

```
    Processo ||--o{ ProcessoConsulta : registra
    ProcessoConsulta ||--o{ ProcessoConsultaVersao : guarda
    Usuario ||--o{ ProcessoConsulta : consulta
```

**Seção 5, matriz de acesso**: linha nova, depois de "Clientes e processos":

| Recurso | Diretoria | Produção | Cliente |
|---|---|---|---|
| Consultas processuais | Registra, lê e corrige todas | Registra e lê todas; corrige as que registrou | Sem acesso |

**Seção 6**: depois das regras de `Processo`, subseção nova:

> ### ProcessoConsulta
>
> A consulta processual: o registro que a equipe faz ao consultar o processo no tribunal, exibido na ficha em
> "Consultas e atualizações". É agregado próprio, fora de `Processo`. Registrar ou corrigir uma consulta não altera
> o processo, não carimba a última alteração dele, não muda a versão da linha nem a situação. O desenho completo está
> em `2026-12-14-consultas-do-processo-design.md`.
>
> | Campo | Regra |
> |---|---|
> | `ProcessoId`, `AutorId`, `RegistradaEm` | Fixados no registro |
> | `ConsultadaEm` | Obrigatório; truncado ao minuto; não futuro nem anterior a 2000 |
> | `UltimaMovimentacaoEm` | Data opcional; não anterior a 2000 nem posterior ao dia da consulta no fuso do escritório |
> | `Texto` | Obrigatório, até 4.000 caracteres, aparado |
> | `NumeroDaVersao`, `VersaoEscritaPor`, `VersaoEscritaEm` | A versão vigente e quem a escreveu |
>
> `ProcessoConsultaVersao` (dentro do agregado): cópia de cada versão substituída por uma correção, com quem a
> escreveu e quando. Somente inserção, garantida também na gravação.
>
> - Toda a equipe registra, em qualquer situação do processo. Corrigem o autor e a Diretoria; a correção por outro é
>   recusada com validação e registrada como acesso negado. Não há exclusão.
> - A correção envia o número da versão vista; se a consulta mudou nesse intervalo, é recusada ("Esta consulta foi
>   corrigida por outra pessoa. Confira a versão atual."). Correção sem mudança não cria versão.
> - A lista de processos mostra a última consulta de cada um. O filtro "Sem consulta nos últimos 7 dias" traz só
>   processos ativos sem consulta hoje nem nos seis dias anteriores (fuso do escritório), com os nunca consultados e
>   os consultados há mais tempo primeiro.

**Seção 10, `RegistroAcesso`**: item novo, junto dos outros recursos. Note que "consulta" aqui é a consulta
processual, não a leitura auditada que esta seção registra:

> - Nas consultas processuais (`ProcessoConsulta`): listar as consultas processuais de um processo registra
>   `Listou` no recurso `ProcessoConsulta`, com `{ ProcessoId, Todas }` em `Detalhe`; listar as versões anteriores
>   de uma consulta processual registra `Listou` no recurso `ProcessoConsultaVersao`, com `{ ConsultaId }` em
>   `Detalhe`. A correção recusada a quem não é o autor nem da Diretoria registra o evento `acesso_negado`.

**Seção 13, fora do escopo**: na lista do portal do cliente, depois de "processos e agenda para o cliente",
acrescentar "consultas processuais".

## 11. Desvios decididos na implementação

- **Correções simultâneas.** Duas correções da mesma versão podem esbarrar primeiro no índice único
  `(ConsultaId, Numero)` das versões, antes do controle por `xmin`. O caso de uso trata as duas recusas como
  `Conflito`, com a mesma mensagem.
- **Conflito com a consulta fora das 10 mais recentes.** Se a releitura do conflito não traz a consulta (ela saiu das
  10 mais recentes), o painel passa a mostrar todas, para a versão vigente aparecer acima do formulário.
- **Conflito com falha na releitura.** A lista anterior continua à vista, com o formulário e o texto digitado, e o
  aviso diz "Esta consulta foi corrigida por outra pessoa. Confira a versão atual. Não foi possível carregar a versão
  atual.". No conflito bem-sucedido, as versões abertas da consulta também são relidas.
- **Existência do processo.** Registrar e listar conferem só que o processo existe (`IProcessoRepositorio.ExisteAsync`),
  sem carregar o agregado.
- **Ficha.** A ficha do processo passou a usar `aj-lado-a-lado--painel-primeiro`, como a da atividade: Dados e
  Situação vêm primeiro na marcação e o CSS os leva para a direita no desktop.
- **Design system.** Peças novas, publicadas primeiro no `components/bundle.css` do artifact (versão
  `1797256949-0539`) e copiadas de lá para `componentes.css`: o balão da consulta sem avatar, as versões recuadas e o
  formulário (`aj-consulta`, `aj-consulta__formulario`, `aj-consulta__atual`, `aj-consulta__correcao`,
  `aj-consulta__anteriores`, `aj-consulta__versoes`), o destaque da cabeça de cada versão anterior
  (`aj-consulta__cabeca`) e da última movimentação (`aj-consulta__movimentacao`), e o chip desabilitado
  (`.aj-chip:disabled`). A cópia leva só estes dois trechos: o artifact já tem mudanças de outras frentes ainda sem
  merge (a situação Direcionada renomeada para Em andamento, as etiquetas Suspensa e Cancelada, o bloco de
  Produtores), que entram no repositório com elas.
