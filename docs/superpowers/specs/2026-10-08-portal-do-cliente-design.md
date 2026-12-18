# Portal do Cliente — perfil Cliente e documentos visíveis ao cliente

Data: 2026-10-08
Estado: aguardando revisão
Emenda: `2026-10-06-modelagem-dominio-design.md`, seções 5, 6, 7, 8, 10, 12 e 13
Emendada por: `2026-11-13-solicitacoes-do-cliente-design.md`, nas seções 1, 2, 3, 4, 6, 7, 9, 10, 11 e 12

## 1. Objetivo

O cliente do escritório passa a ser um agente do sistema. Ele faz login para baixar os documentos que o escritório disponibiliza a ele e para acompanhar, de forma macro, o andamento das atividades ligadas a ele. Não altera nada além da própria senha e, desde as solicitações, do que ele mesmo pediu ao escritório (`2026-11-13-solicitacoes-do-cliente-design.md`).

Entram duas áreas de documentos:

- **Documentos do cliente**: arquivos de um cliente, lidos por ele e pela Diretoria.
- **Documentos comuns**: arquivos lidos por todos os clientes e pela Diretoria.

### Critérios de sucesso

- Um usuário de perfil Cliente não alcança nenhum dado interno: cadastros, processos, agenda, fichas de atividade, auditoria, Documentos Gerais, Contratos de Honorários, Documentos de Atividades.
- Um cliente nunca lê documento ou atividade de outro cliente.
- Um usuário de Produção nunca lê as duas áreas novas.
- Nenhum arquivo entra em Documentos comuns sem que o diretor confirme o aviso de que ele fica visível a todos os clientes.
- Um caso de uso criado no futuro nasce fechado para o perfil Cliente, sem que alguém precise lembrar de fechá-lo.

## 2. Decisões

| Tema | Decisão |
|---|---|
| Identidade do cliente | Usuário comum, com um terceiro tipo de perfil. Não há tabela, login ou cookie próprios |
| Vínculo | Cada usuário-cliente pertence a exatamente um cliente; um cliente pode ter vários usuários |
| Isolamento | Portão central no executor de requisições: o perfil Cliente só roda o que está marcado como aberto a ele |
| Andamento | Lista de atividades com situação simplificada: "Em andamento", "Concluída" ou "Cancelada" (a terceira desde 2026-12-14) |
| Documentos | Duas categorias novas do agregado `Documento`, sem lista de acesso (as solicitações trouxeram uma terceira, `DocumentoDaSolicitacao`) |
| Alerta dos Documentos comuns | Confirmação antes do envio, exigida também pelo caso de uso |
| Cliente inativo | Os usuários dele perdem o acesso até a reativação |

Alternativas descartadas: negar o perfil Cliente caso de uso por caso de uso (a proteção dependeria de ninguém esquecer, agora e nas fases futuras) e manter o cliente como identidade separada (duplicaria login, bloqueio, sessão, política de senha e o vínculo da auditoria com o usuário).

## 3. Identidade

### Perfil

`TipoPerfil` ganha o valor `Cliente`.

- Existe um único perfil desse tipo, "Cliente", criado pelo semeador: junto dos outros dois em banco vazio e, num banco que já existe, na primeira inicialização depois da atualização. A gravação passa pelos interceptores, como qualquer outra. Se já houver um perfil com o nome "Cliente", o novo nasce como "Cliente (portal)".
- A criação de perfil continua aceitando só `Diretoria` e `Producao`. Dois perfis de cliente não teriam diferença entre si, porque o perfil Cliente não participa de listas de acesso.
- O perfil "Cliente" pode ser renomeado. Inativá-lo segue a regra de hoje: só sem usuário ativo.
- Criar o perfil "Cliente" não o inclui em Documento Geral nenhum.

### Usuario

| Campo | Regra |
|---|---|
| `ClienteId` | Preenchido se e somente se o perfil do usuário é do tipo `Cliente` |

Regras:

- Só a Diretoria cria e edita usuários-cliente, na tela de Usuários. Ao escolher o perfil "Cliente", a busca de cliente aparece e é obrigatória. O cliente escolhido precisa existir e estar ativo.
- Um usuário não troca entre o tipo `Cliente` e os tipos internos. A edição que tentar é recusada como validação.
- A Diretoria pode trocar o cliente vinculado, para corrigir um engano. A troca renova a `VersaoDeSessao` do usuário e gera o evento `usuario_cliente_alterado`.
- `NumeroOab` não se aplica a usuário-cliente e fica nulo.
- Usuário-cliente não é responsável nem revisor de atividade, não participa de evento e não entra em lista de acesso de documento. A lista de nomes usada para escolher participantes de evento traz só a equipe; as telas que escolhem responsáveis e filtram por pessoa deixam os usuários de cliente de fora; a lista de usuários da Diretoria (`ListarUsuarios`) continua completa, porque a auditoria filtra por qualquer usuário; e o domínio recusa a inclusão em qualquer caso.
- A regra do último diretor não muda: usuário-cliente não conta como diretor.
- A ficha do cliente mostra à Diretoria, só para leitura, os usuários vinculados a ele, com nome, e-mail e se estão ativos.

### Cliente inativo

- O usuário de um cliente inativo não tem acesso. O login recusado responde como uma senha errada: mensagem de credenciais inválidas e evento `login_falha`; na tentativa que aciona o bloqueio, mensagem de bloqueio e `login_bloqueado`. A tentativa conta para o bloqueio, e o evento leva `motivo`: `cliente_inativo` (cliente inativo ou inexistente) ou `vinculo_incoerente` (perfil `Cliente` sem cliente, ou perfil interno com cliente). Uma sessão aberta é recusada na operação seguinte: o cookie é rejeitado na próxima requisição HTTP, e uma tela já aberta recebe acesso negado.
- Reativar o cliente devolve o acesso, sem mexer nos usuários. O cookie já rejeitado não revive: o acesso volta no próximo login.
- O estado do cliente é lido do banco a cada operação, como já se faz com o perfil e o estado do usuário.

### Portão do cliente

`UsuarioAutenticado` passa a carregar `ClienteId` e `EhCliente`.

O executor de requisições consulta o ator antes de chamar o caso de uso:

- Sem ator (sem usuário autenticado, como no login, ou autenticado sem acesso: usuário inativo, sessão invalidada pela troca da versão de sessão, perfil que não existe mais, par perfil/cliente incoerente ou cliente inativo), o portão não age; cada caso de uso mantém a verificação que já faz.
- Ator de tipo `Diretoria` ou `Producao`: nada muda.
- Ator de tipo `Cliente`: a requisição só segue se estiver marcada com `IRequisicaoAbertaAoCliente`. Caso contrário, o executor responde `AcessoNegado` sem chamar o caso de uso, e a tentativa gera o evento `acesso_negado` com o nome da requisição.

Requisições abertas ao cliente (catorze; as sete últimas são as das solicitações):

| Requisição | Para quê |
|---|---|
| `AutenticarUsuario` | Entrar. Não usa o ator; sem a marca, quem tem uma sessão de cliente aberta no navegador não conseguiria entrar de novo |
| `ObterMeuAcesso` | A interface saber quem é o usuário |
| `AlterarMinhaSenha` | Trocar a própria senha |
| `BaixarDocumento` | Baixar; quem decide é a regra de acesso do documento |
| `ListarMeusDocumentos` | Documentos do cliente do usuário |
| `ListarDocumentosComuns` | Documentos comuns |
| `ListarMeuAndamento` | Andamento das atividades do cliente do usuário |
| `AbrirSolicitacao` | Abrir uma solicitação, com os documentos dela |
| `ListarMinhasSolicitacoes` | Solicitações do cliente do usuário |
| `ObterMinhaSolicitacao` | A ficha de uma solicitação do cliente do usuário |
| `AlterarMinhaSolicitacao` | Alterar a descrição e a urgência (só quem abriu, só aguardando) |
| `AnexarDocumentoASolicitacao` | Anexar um documento (só quem abriu, só aguardando) |
| `RemoverDocumentoDaSolicitacao` | Remover um documento anexado (só quem abriu, só aguardando) |
| `CancelarMinhaSolicitacao` | Cancelar (só quem abriu, só aguardando) |

Regras:

- Abrir mais uma requisição ao cliente é marcar o tipo dela e acrescentá-la à lista fixada em teste. As duas mudanças aparecem na revisão.
- As requisições do portal não recebem Id de cliente: usam o `ClienteId` do ator, lido do banco. Não há como pedir dados de outro cliente alterando a requisição. A solicitação de outro cliente responde `NaoEncontrado`.
- Toda requisição não marcada responde com `Resultado`, para o portão poder negá-la. `ObterMeuAcesso` é a única que responde outro tipo e está marcada.
- O portão custa uma leitura a mais de usuário e perfil por requisição.

### Matriz de acesso

A matriz da seção 5 da modelagem ganha uma coluna e duas linhas (e, com as solicitações, mais duas: "Documentos da solicitação" e "Solicitações"):

| Recurso | Diretoria | Produção | Cliente |
|---|---|---|---|
| Usuários e perfis | Tudo | Sem acesso | Sem acesso |
| Áreas de atuação | Tudo | Lê os nomes | Sem acesso |
| Clientes e processos | Tudo | Somente leitura | Sem acesso |
| Documentos Gerais | Tudo | Leitura conforme lista de acesso | Sem acesso |
| Contratos de Honorários | Tudo | Sem acesso | Sem acesso |
| Documentos de Atividades | Tudo | Os das atividades em que é responsável | Sem acesso |
| Documentos do cliente | Tudo | Sem acesso | Leitura dos do próprio cliente |
| Documentos comuns | Tudo | Sem acesso | Leitura |
| Documentos da solicitação | Tudo | Sem acesso | Leitura dos das solicitações do próprio cliente |
| Solicitações | Lê todas | Sem acesso | Abre e lê as do próprio cliente; altera e cancela as que abriu |
| Atividades | Tudo | Somente as em que é responsável | Andamento das do próprio cliente (seção 5) |
| Agenda | Todos os eventos | Os seus | Sem acesso |
| Auditoria | Consulta | Sem acesso | Sem acesso |

## 4. Documentos

### Categorias novas

`CategoriaDocumento` ganha dois valores (e um terceiro, `DocumentoDaSolicitacao`, com as solicitações):

| Categoria | `ClienteId` | `AtividadeId` | Lista de acesso | Quem lê | Quem envia, renomeia e exclui |
|---|---|---|---|---|---|
| `DocumentoDoCliente` | Obrigatório | Nulo | Não há | Diretoria e os usuários daquele cliente | Diretoria |
| `DocumentoComum` | Nulo | Nulo | Não há | Diretoria e todo usuário de perfil `Cliente` | Diretoria |
| `DocumentoDaSolicitacao` (com `SolicitacaoId` obrigatório) | Obrigatório | Nulo | Não há | Diretoria e os usuários daquele cliente | Quem abriu a solicitação, pela abertura ou pelo anexo; só ele remove, e só enquanto ela aguarda |

Armazenamento, limite de 50 MB, recusa de arquivo vazio, download como anexo com tipo neutro, exclusão lógica e ausência de versionamento valem como nas categorias existentes.

### Regra de acesso

Continua sendo uma única função de domínio. Ela passa a receber o cliente do usuário (nulo para quem não é do tipo `Cliente`) e decide nesta ordem:

1. Perfil de tipo `Diretoria` acessa sempre.
2. Perfil de tipo `Cliente` acessa `DocumentoDoCliente` e `DocumentoDaSolicitacao` cujo `ClienteId` é o seu e `DocumentoComum`. Não acessa nenhuma outra categoria, ainda que o usuário ou o perfil conste em alguma lista.
3. `DocumentoDoCliente`, `DocumentoComum` e `DocumentoDaSolicitacao` nunca são acessados por perfil de tipo `Producao`.
4. Contrato de Honorários, Documento de Atividade e Documento Geral seguem as regras atuais.

Complementos:

- As categorias postas para o cliente não têm lista de acesso. Definir acesso nelas é recusado pelo domínio, como já ocorre no documento de atividade.
- O domínio recusa perfil de tipo `Cliente` e usuário de perfil `Cliente` em qualquer lista de acesso, de qualquer categoria.
- Baixar um documento sem ter acesso responde como não encontrado e gera `acesso_negado` com o documento, como hoje.

### Mudança nos Documentos Gerais

Um Documento Geral nasce liberado para todos os perfis **internos** ativos (tipos `Diretoria` e `Producao`), e não mais para todos os perfis ativos. O texto da seção 7 da modelagem é corrigido nesse ponto.

### Envio

- `DocumentoDoCliente` é enviado pelo caso de uso de envio que já existe, que passa a aceitar essa categoria. O cliente precisa existir; cliente inativo continua recebendo documentos.
- `DocumentoComum` tem um caso de uso próprio, `EnviarDocumentoComum`, sem cliente. A requisição leva o campo `ConfirmouVisibilidade`; sem ele verdadeiro, o envio é recusado como validação, com a mensagem "Confirme que o documento ficará visível para todos os clientes."
- Renomear e excluir usam os casos de uso atuais, que já operam por Id e são da Diretoria.
- `DocumentoDaSolicitacao` não é enviado por esse caso de uso, que responde "Categoria inválida para envio.": nasce pela abertura de uma solicitação ou pelo anexo a ela, e o cliente o remove pela própria solicitação (spec das solicitações, seção 4).

### Listagens

| Consulta | Quem | O que traz |
|---|---|---|
| `ListarDocumentosDoCliente` com a categoria `DocumentoDoCliente` | Diretoria; Produção recebe `AcessoNegado` | Os documentos do cliente pedido |
| `ListarMeusDocumentos` | Perfil `Cliente`; os demais recebem `AcessoNegado` | Os `DocumentoDoCliente` do cliente do ator |
| `ListarDocumentosComuns` | Diretoria e perfil `Cliente`; Produção recebe `AcessoNegado` | Todos os `DocumentoComum` |

- `ListarDocumentosDoCliente` com a categoria `DocumentoComum` responde `Validacao` ("Categoria inválida para esta consulta."): o documento comum não é de cliente e tem consulta própria. O mesmo vale para `DocumentoDaSolicitacao`: ele não tem listagem, aparece na ficha da solicitação.
- As três são paginadas, do mais recente para o mais antigo, como as listagens atuais. As duas do portal desempatam pelo Id.
- O cliente recebe de cada documento o Id (para o download), o nome, o tamanho e a data de envio. Não recebe o nome do arquivo enviado, a categoria nem o nome de quem enviou. O tamanho é mostrado em português do Brasil, qualquer que seja a cultura do servidor.
- Para a Diretoria, as listagens continuam trazendo quem enviou.
- As telas voltam à última página quando a página pedida deixou de existir.

## 5. Andamento

`ListarMeuAndamento` é a única visão de atividades do perfil `Cliente`.

- Traz as atividades vivas cujo `ClienteId` é o do ator. Atividade avulsa não aparece; atividade excluída não aparece.
- Aparece desde a criação, em qualquer status.
- Campos de cada linha: título, nome da área de atuação, processo (número CNJ; na falta dele, o título do processo; vazio sem processo), situação e data de conclusão. A linha não leva identificador: o cliente não tem ficha da atividade nem precisa de um.
- Situação (três faces desde 2026-12-14): `Concluída` quando o status é `Concluida`; `Cancelada` quando é `Cancelada`; `Em andamento` nas não encerradas (`Criada`, `EmAndamento`, `Feita`, `ParaCorrecao`, `Corrigida`, `Reaberta`, `Suspensa`). O `Em andamento` do portal agrupa várias situações internas e não é a situação `EmAndamento` da equipe. Uma atividade reaberta volta a `Em andamento` e perde a data de conclusão; a cancelada não leva data.
- A resposta traz os três totais do cliente: em andamento, concluídas e canceladas. Eles não dependem do filtro de situação. O início do cliente mostra só os dois primeiros.
- Filtro por situação; um valor fora das três situações responde `Validacao` ("Situação inválida."). Paginada. Ordem: em andamento primeiro, pela criação mais recente; depois as concluídas, da conclusão mais recente para a mais antiga; por último as canceladas, pela criação mais recente; o desempate final é pelo identificador.
- O ator de perfil `Cliente` sem cliente vinculado recebe `AcessoNegado`.

Não chegam ao cliente: descrição, data de entrega, condição de atrasada, responsáveis, revisor, direcionamentos, comentários, histórico de status, motivos de devolução, reabertura, suspensão, retomada, cancelamento e reativação e documentos da atividade. Não há ficha da atividade para o cliente.

Consequência: o título de toda atividade com cliente passa a ser lido por esse cliente. O formulário de atividade mostra, quando há cliente selecionado, o lembrete "O título aparece para o cliente no portal." Não há opção de ocultar uma atividade do cliente.

## 6. Telas

### Menu por tipo de perfil

| Tipo | Itens |
|---|---|
| `Diretoria` | Os atuais, mais "Documentos comuns" e "Solicitações" |
| `Producao` | Os atuais |
| `Cliente` | Início, Andamento, Solicitações, Meus documentos, Documentos comuns, Minha senha |

O layout tem três navegações, e cada item fica assim nelas:

- Menu lateral (desktop): o cliente tem o grupo "Portal" com os seis itens, "Solicitações" depois de Andamento. A Diretoria tem "Documentos comuns" no grupo "Cadastros", depois de Processos, e "Solicitações" depois de Atividades; a Produção não ganha nenhum dos dois itens.
- Trilho (tablet): o cliente tem Início, Andamento, Solicitações, Meus documentos e Documentos comuns, mais "Mais". Minha senha fica no avatar do rodapé.
- Minha senha continua no menu do cliente e no avatar do trilho, mas abre um modal sobre a tela atual, e não uma página (emenda de 2026-12-14, issue #15).
- Barra inferior (mobile): o cliente tem Início, Andamento e "Documentos" (Meus documentos), mais "Mais". O restante, "Solicitações" inclusive, abre em "Mais", que mostra o menu completo.
- No trilho e na barra inferior, a Diretoria chega a "Documentos comuns" e a "Solicitações" por "Mais".

Uma página interna aberta por um usuário-cliente mostra "Página não encontrada" e não é montada: não chega a consultar nada. O cookie de um usuário de perfil `Cliente` leva uma marca de portal (`atividades:portal`), que serve só para o layout saber, sem esperar consulta, que não deve montar páginas internas. A marca não autoriza nada: perfil, estado ativo e cliente continuam lidos do banco a cada operação, e quem nega é o portão. Como o usuário não troca entre o tipo `Cliente` e os internos, a marca não envelhece.

A guarda vale nos dois sentidos e compara o endereço já decodificado:

- `/andamento` e `/meus-documentos` são só do portal: abertas pela equipe, mostram "Página não encontrada" e não são montadas. O mesmo vale para as quatro rotas das solicitações do cliente: `/minhas-solicitacoes`, `/minhas-solicitacoes/nova`, `/minhas-solicitacoes/{id}` e `/minhas-solicitacoes/{id}/editar`. O trecho do Id vale quando é um Guid para `Guid.TryParse`, o mesmo critério da restrição `{Id:guid}` do roteador. As rotas da Diretoria (`/solicitacoes` e `/solicitacoes/{id}`) são internas: fechadas ao cliente pela guarda, e "Página não encontrada" para a Produção pela própria página.
- `/documentos-comuns` é compartilhada com a Diretoria e por isso o layout a monta para a equipe: para a Produção, a própria página mostra "Página não encontrada".
- A resposta é sempre 200 (seção 11).

### Páginas

| Rota | Quem | Conteúdo |
|---|---|---|
| `/` | Todos | Para o cliente: saudação, os dois totais do andamento e quatro atalhos, para as três áreas e para "Nova solicitação" (a troca de senha fica no menu, sem atalho). Para os demais, os blocos da tela inicial da equipe: notificações (#11), quadros-resumo de atividades (#12) e quadro da semana (#13) (emenda de 2026-12-14). Para o cliente, o início faz uma consulta só, a do andamento, e usa apenas os totais; se ela responder acesso negado, o início mostra "Seu acesso foi encerrado. Entre novamente." e não mostra os atalhos; nas demais falhas, os atalhos continuam e a mensagem do erro ocupa o lugar dos totais |
| `/andamento` | Cliente | A lista da seção 5, com os totais no topo e o filtro por situação. Falha na consulta mostra o erro no lugar da lista, com "Tentar de novo"; sem atividades, "Nenhuma atividade." |
| `/meus-documentos` | Cliente | Documentos do cliente, com download; sem documentos, "Nenhum documento." |
| `/documentos-comuns` | Cliente e Diretoria | Documentos comuns. O cliente só baixa; a Diretoria envia, renomeia e exclui |
| `/minhas-solicitacoes`, `/minhas-solicitacoes/nova`, `/minhas-solicitacoes/{id}` e `/minhas-solicitacoes/{id}/editar` | Cliente | A lista, a abertura, a ficha e a edição das solicitações do cliente. Ver `2026-11-13-solicitacoes-do-cliente-design.md`, seção 6 |
| `/solicitacoes` e `/solicitacoes/{id}` | Diretoria | A lista e a ficha de todas as solicitações. A Produção recebe "Página não encontrada" pela própria página |

### Ficha do cliente (Diretoria)

- Quarta área de documentos, "Documentos do cliente (visíveis ao cliente)", com envio, renomear e excluir, sem editor de acesso. Não aparece para a Produção.
- Lista de leitura "Usuários do cliente".
- Inativar o cliente avisa quantos usuários do portal ficaram sem acesso, contando os usuários **ativos** do cliente, consultados depois de a inativação dar certo: "Cliente inativado.", "Cliente inativado. 1 usuário do portal ficou sem acesso." ou "Cliente inativado. N usuários do portal ficaram sem acesso.". Se a consulta falhar, a mensagem é só "Cliente inativado.".
- O formulário de atividade mostra, com cliente selecionado, o lembrete da seção 5.

### Confirmação dos Documentos comuns

Ao clicar em Enviar, o arquivo não sobe. A tela mostra o aviso:

> Documentos desta área ficam visíveis para todos os clientes do escritório. Não envie aqui arquivos de um cliente específico.

com os botões "Confirmar envio" e "Cancelar". Só a confirmação envia a requisição, com `ConfirmouVisibilidade` verdadeiro. Cancelar mantém o arquivo escolhido e não envia nada.

- O aviso recebe o foco ao abrir.
- Só abre para um envio que pode seguir: o arquivo acima do limite de tamanho é recusado antes do aviso.
- Com o aviso aberto, o botão de enviar fica desabilitado.
- Trocar o arquivo escolhido fecha o aviso.
- O aviso vale para um envio só: depois de um envio, com sucesso ou com falha, o próximo avisa de novo.

### Usuários (Diretoria)

- O formulário mostra a busca de cliente quando o perfil escolhido é o "Cliente" e esconde o campo da OAB.
- A lista mostra o cliente do usuário-cliente.

## 7. Auditoria

Não há tabela nova.

- Login, falha, bloqueio, logout e troca de senha de usuário-cliente geram os eventos de segurança existentes.
- O login recusado por causa do cliente gera `login_falha`, ou `login_bloqueado` na tentativa que aciona o bloqueio, com `motivo` `cliente_inativo` ou `vinculo_incoerente` (seção 3).
- `usuario_cliente_alterado`: evento de segurança no usuário, com o cliente anterior e o novo, na mesma transação da troca.
- `ListarMeusDocumentos` e `ListarDocumentosComuns` registram `Listou` no recurso `Documento`. `ListarMeuAndamento` registra `Listou` no recurso `Atividade`. O download registra `Baixou`, como hoje.
- A criação, a renomeação e a exclusão de documentos das categorias novas aparecem pelos registros do próprio documento.
- `ListarMinhasSolicitacoes` registra `Listou`, e `ObterMinhaSolicitacao`, `Visualizou`, no recurso `Solicitacao`. A solicitação de outro cliente, pedida pelo Id, responde `NaoEncontrado`, e essa resposta não gera evento de acesso negado; das respostas `NaoEncontrado` do portal, só a do download de documento registra `acesso_negado` (se isso muda, é decisão em aberto na spec das solicitações). As respostas `AcessoNegado` registram `acesso_negado`, como em toda requisição: a do portão (abaixo) e a do ator que não é cliente.
- A requisição barrada pelo portão gera `acesso_negado` com o nome da requisição.
- A consulta de auditoria continua exclusiva da Diretoria e filtra pelos usuários-cliente como por qualquer outro usuário.

## 8. Tratamento de erros

- Requisição não aberta ao cliente: `AcessoNegado`.
- Documento de outro cliente, ou de categoria interna, pedido por um cliente: `NaoEncontrado`, com o evento de acesso negado.
- Envio de Documento comum sem a confirmação: `Validacao`.
- Usuário com perfil `Cliente` sem cliente, ou com cliente e perfil interno: `Validacao`; o domínio recusa.

## 9. Persistência

- `usuarios.cliente_id`: nulo, chave estrangeira para `clientes` sem cascata, com índice.
- O banco não garante sozinho o par perfil–cliente, porque o tipo fica na tabela de perfis; quem garante é o domínio, com teste de integração.
- Restrições de `documentos` reescritas: `cliente_id` é obrigatório nas categorias Documento Geral, Contrato de Honorários e Documento do cliente, e nulo no Documento comum; `atividade_id` continua existindo só no Documento de Atividade.
- Não há migration de dados: o perfil "Cliente" é garantido pelo semeador (seção 3).
- A migration das solicitações reescreveu de novo a restrição de `cliente_id` (a categoria `DocumentoDaSolicitacao` também o exige) e acrescentou `documentos.solicitacao_id`, só na categoria nova (spec das solicitações, seção 8).
- A migration `AtividadeDaSolicitacao`, da fase B das solicitações, acrescentou `atividades.solicitacao_id` e trocou o índice único de `documentos.chave_armazenamento` por um índice comum: o documento da solicitação levado para a atividade compartilha o arquivo (spec das solicitações, seções 3 e 8).

## 10. Testes

Unitários no `Domain`:

- Regra de acesso a documentos: a matriz completa de três tipos de perfil por seis categorias (cinco, antes das solicitações), incluindo cliente diferente do dono do documento e usuário-cliente que conste em lista.
- Invariante do `ClienteId` do usuário e recusa da troca entre tipo `Cliente` e tipos internos.
- Recusa de usuário-cliente como responsável, revisor e participante, e de perfil ou usuário-cliente em lista de acesso.
- Documento comum sem cliente; Documento do cliente exige cliente.

Unitários na `Application`:

- O portão: para cada requisição existente, descoberta por reflexão, um ator de tipo `Cliente` recebe `AcessoNegado` quando ela não está marcada, e o caso de uso não é chamado.
- A lista das requisições marcadas é exatamente a da seção 3 (catorze, com as das solicitações).
- Toda requisição não marcada responde com `Resultado`.
- `EnviarDocumentoComum` recusa sem a confirmação.
- A situação do andamento para cada um dos sete status.

De integração, com PostgreSQL real:

- Usuário do cliente A não lista nem baixa documento do cliente B, nem vê atividade do cliente B.
- Produção não lista nem baixa `DocumentoDoCliente` e `DocumentoComum`.
- Documento Geral enviado depois da criação do perfil "Cliente" não o tem na lista de acesso.
- Usuário de cliente inativo não faz login e tem a sessão recusada; reativar devolve o acesso.
- Trocar o cliente do usuário derruba a sessão e gera o evento.
- Andamento: avulsas e excluídas fora; totais e ordem.

De interface:

- Páginas internas fechadas ao cliente; páginas só do portal (Andamento, Meus documentos e as quatro das solicitações) fechadas a quem não é cliente; Documentos comuns aberta ao cliente e à Diretoria, e "não encontrada" para a Produção pela própria página.
- Menu por tipo de perfil.
- O envio de Documento comum só acontece depois da confirmação.

## 11. Fases

A fase 7 é a de complexidade e produtividade (`2026-10-08-complexidade-e-produtividade-design.md`). O portal é a fase 8, em dois planos de implementação:

- **8A — Perfil Cliente e portão.** Tipo de perfil, vínculo do usuário com o cliente, cliente inativo, portão no executor, recusas do domínio, mudança dos Documentos Gerais, tela de Usuários e a lista "Usuários do cliente". Ao fim, um cliente faz login, vê um início vazio, troca a senha e não alcança nada interno. Nesta fase o portão abre só `AutenticarUsuario`, `ObterMeuAcesso` e `AlterarMinhaSenha`.
- **8B — Documentos e andamento.** As duas categorias, os casos de uso e as consultas do portal, a quarta área na ficha do cliente, a página de Documentos comuns com a confirmação, Meus documentos, Andamento e o início do cliente. O portão passa a abrir também `BaixarDocumento` e as três consultas do portal.

As duas fases 7 e 8 mexem no menu, no formulário de atividade, na modelagem de domínio e criam migration. A que for integrada por último refaz a sua migration sobre a outra e resolve o menu.

A modelagem de domínio é emendada ao fim de cada fase com as regras fixadas, como nas fases anteriores.

**Implantação.** Na primeira subida da versão nova o semeador cria o perfil "Cliente", que passa a aparecer em Perfis e no seletor de Usuários. Depois de existir usuário de cliente, **voltar para uma versão anterior ao portão não é seguro**: a versão antiga trata o tipo Cliente como Produção, e o cliente leria clientes e processos. Antes de reverter, inativar todos os usuários vinculados a cliente.

Reverter o esquema da 8B também exige cuidado. Desfazer a migration `DocumentosDoPortal` volta a restrição antiga do banco, e ela falha se existir qualquer Documento comum, mesmo excluído logicamente: categoria sem cliente viola a restrição anterior. Antes de reverter o esquema, remova esses registros. Voltar só o binário para a versão da 8A, mantendo o esquema novo, é seguro para os dados: os documentos das duas categorias novas somem das telas. Com o binário da 8A, a Diretoria continua lendo qualquer documento pelo endereço; quem não passa a lê-los é o cliente e a Produção.

A fase 8B está concluída, e a modelagem de domínio foi emendada com as regras dela.

**Registrado na revisão da 8A, para o plano da 8B: o que foi feito.**

- Feito na 8B: ao abrir `BaixarDocumento` ao cliente, o acesso dele sai só da regra de acesso do documento. O filtro das listagens internas, por perfil e por usuário, não conhece o tipo do perfil e não é reaproveitado: o cliente tem consultas próprias no repositório.
- Feito na 8B: a lista das requisições abertas ao cliente, agora com sete, mudou nos quatro lugares: o teste que a fixa, a seção 3 desta spec e os dois pontos da modelagem de domínio (seções 5 e 12).
- Feito na 8B: a guarda inversa no layout (página do portal fechada a quem não é cliente), com teste, junto com a guarda do cliente em página interna; as duas comparam o endereço decodificado. `/documentos-comuns`, a primeira rota compartilhada entre cliente e Diretoria, fica de fora da guarda inversa e é negada à Produção pela própria página.
- Feito na 8B: o teste de arquitetura da camada Web. Ela só chega aos dados pelo despachante ou pelo executor; a única exceção declarada é a validação do cookie. O portão só protege o que passa por ele.
- Feito na 8B: a porta que inclui um perfil novo em todos os Documentos Gerais por SQL ganhou a guarda própria e não grava nada para o perfil do tipo Cliente.
- Feito na 8B: o aviso de inativação do cliente diz quantos usuários ativos do portal ficaram sem acesso.
- Decisão: o cliente que abre uma página interna recebe "não encontrada" com status 200. A revisão sugeriu 404; o plano da 8B decidiu manter o 200: ele só revela que a rota existe, e trocar o status depende de como o Blazor trata a resposta no meio da renderização.
- Decisão: o custo do contexto de acesso não foi medido, porque o início do cliente faz uma consulta só (a do andamento).
- Feito na 8B: a guarda contra dois envios seguidos na busca de cliente da tela de usuários e a redação dos três trechos da modelagem ("Bloqueio de login", "reativar o cliente devolve o acesso" e o termo "sem ator").
- Feito na 8B: as asserções mais estritas em dois testes do portal. O teste dos casos de uso internos passou a consultar o processo real da própria cliente e a conferir "sem valor" de forma estrita; o teste de download negado passou a conferir também o contrato da cliente, ao lado do Documento Geral.

**Registrado na fase A das solicitações (`2026-11-13-solicitacoes-do-cliente-design.md`): o que mudou no portal.**

- Feito na fase A das solicitações: a lista das requisições abertas ao cliente, agora com catorze, mudou nos mesmos quatro lugares: o teste que a fixa, a seção 3 desta spec e os dois pontos da modelagem de domínio (seções 5 e 12). As sete novas são `AbrirSolicitacao`, `AlterarMinhaSolicitacao`, `AnexarDocumentoASolicitacao`, `CancelarMinhaSolicitacao`, `ListarMinhasSolicitacoes`, `ObterMinhaSolicitacao` e `RemoverDocumentoDaSolicitacao`.
- Feito na fase A das solicitações: a guarda de rotas ganhou as quatro rotas do portal, duas delas com Id. O Id vale pelo mesmo critério do roteador (`Guid.TryParse`), e não por uma expressão de formato; as quatro entram nas duas guardas (abertas ao cliente e só do portal).
- Feito na fase A das solicitações: o menu e o início do cliente ganharam "Solicitações" e o atalho "Nova solicitação" (seção 6); a Diretoria ganhou "Solicitações" no menu lateral.
- Feito na fase A das solicitações: o documento da solicitação é a terceira categoria visível ao cliente. A matriz de acesso e a regra de acesso do documento (seções 3 e 4) o cobrem, e a Produção nunca o alcança.
- Decisão: "Envio de arquivos pelo cliente" saiu do fora do escopo (seção 12), mas o cliente só envia como anexo de uma solicitação. O envio às áreas "Meus documentos" e "Documentos comuns" continua exclusivo da Diretoria.
- Em aberto: se o cliente que pede pelo Id a solicitação de outro cliente, ou que pede `RemoverDocumentoDaSolicitacao` com o Id de um documento de outro cliente, deve deixar um registro `acesso_negado`. Hoje esses pedidos respondem `NaoEncontrado` sem registro; das respostas `NaoEncontrado`, só a do download de documento registra (seção 7). As respostas `AcessoNegado`, a do portão inclusive, registram sempre.

**Registrado na fase B das solicitações (`2026-11-13-solicitacoes-do-cliente-design.md`): o que mudou no portal.**

- Feito na fase B das solicitações: a lista das requisições abertas ao cliente não mudou e continua com catorze. `CriarAtividadeDaSolicitacao` é da Diretoria e não é marcada: o portão a nega ao cliente (`AcessoNegado`, com o evento `acesso_negado`), sem chamar o caso de uso. O `TipoErro.ConfirmacaoNecessaria`, que ela devolve quando a solicitação está cancelada e o diretor ainda não confirmou, nunca chega ao cliente.
- Feito na fase B das solicitações: `Atividade.SolicitacaoId` não chega ao portal. O Andamento continua sem identificadores, e `ObterAtividade` só o devolve à Diretoria. A atividade criada a partir de uma solicitação aparece no Andamento como qualquer atividade com cliente, e o cliente dela é sempre o da solicitação: o domínio recusa trocá-lo ("O cliente de uma atividade criada a partir de uma solicitação não pode ser trocado."). O título que a Diretoria lhe dá é lido pelo cliente, como o lembrete do formulário já diz.
- Feito na fase B das solicitações: `SolicitacaoDoCliente.VincularAtividade` recusa uma atividade de outro cliente no domínio. Sem isso, o cliente leria, na ficha da solicitação, o título de uma atividade que não é dele (critério de sucesso da seção 1).
- Feito na fase B das solicitações: excluir a atividade devolve a solicitação, e o cliente a vê de novo como "Aguardando análise" ou "Cancelada".
- Feito na fase B das solicitações: o documento da solicitação levado para a atividade (`Documento.LevarParaAtividade`) é um `DocumentoAtividade` novo que aponta para o mesmo arquivo. A regra de acesso (seção 4) não mudou: o cliente continua lendo o original, `DocumentoDaSolicitacao`, e não alcança o levado, que é de categoria interna; a Produção responsável baixa o levado e nunca o da solicitação. Como um arquivo passa a ter mais de um documento, a garantia de um documento por chave de armazenamento, que era do índice único, vira regra de código: só `LevarParaAtividade` cria documento com a chave de outro, e qualquer remoção física futura procura pela chave todos os documentos que usam o arquivo (spec das solicitações, seção 3). Um teste varre `src` e fixa o único caminho.

## 12. Fora do escopo

Aviso ao cliente por e-mail ou mensagem; cadastro do usuário pelo próprio cliente e recuperação de senha por e-mail; um usuário representando mais de um cliente; ocultar uma atividade do cliente; ficha, comentários ou anexos de atividade para o cliente; processos e agenda para o cliente; publicar um Documento Geral existente na área do cliente; versionamento de documentos.

"Portal do cliente" sai da lista de fora do escopo da modelagem de domínio.

"Envio de arquivos pelo cliente" saiu desta lista com as solicitações: o cliente envia arquivos, mas só como anexo de uma solicitação (`2026-11-13-solicitacoes-do-cliente-design.md`). Enviar documento às áreas "Meus documentos" e "Documentos comuns" continua fora do escopo do portal: é da Diretoria.
