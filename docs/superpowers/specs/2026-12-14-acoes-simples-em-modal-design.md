# Ações simples em modal: devolver, reabrir e minha senha

Issue #15. Data: 14/12/2026. Situação: spec revisada, com os ajustes da revisão e as decisões do usuário de 14/12
(seção 16).

Depende da #7 (componente `Dialogo`) e da #10 (responsáveis no quadro da ficha). A implementação começa da `main` com
as duas já integradas (seção 14).

**Ajuste à `main` de 15/12/2026 (`4bb0099`, com a #7, a #10, a #6 e a #8).** O que a `main` já resolve, e esta spec
passa a usar pelos nomes de lá:

- **Contrato do `Dialogo` (seções 2.2 e 2.3): completo.** `DescritoPor` existe; o `cancel` é recusado e repassado
  (`PedirParaFechar`); o `close` do navegador reabre (`FechouPeloNavegador` e `reabrir`); e o voltar do aparelho fecha
  só o diálogo, por uma entrada no histórico com uma marca por abertura (`VoltouPeloHistorico`, e `soltar` ao fechar
  pelo componente). Nada disso entra na #15.
- **Trava combinada da #10:** `Travada => _ocupado || _editandoResponsaveis`. Os botões da #7 usam
  `disabled="@Travada"`; Devolver e Reabrir passam a fazer o mesmo (seção 6.1).
- **Aviso de atenção da #10:** `AvisarQueNaoPermiteMais()`, um `_recado` de atenção com `_revelarRecado`.
- **Quadro de responsáveis bloqueado** com diálogo aberto: o `Bloqueado` do `ResponsaveisDaAtividade` já inclui o
  `_mudando` da #7, e passa a incluir o diálogo de motivo.
- **Origem da ficha:** `OrigemDaAtividade.Ficha(Id, De, Produtor, Mes, Visao, Data)`, com a origem de Produtores (com
  o mês) e a do calendário (com a visão e a data). Os endereços antigos levam a origem inteira (seção 8.1), como o
  `AtividadeResponsaveis.razor`.
- **`/atividades/{id}/responsaveis`** já redireciona para a ficha: fora da #15.

## 1. Objetivo

Em 14/12/2026 o dono do produto declarou o princípio 1 da
[Constituição da aplicação](../../principios-da-aplicacao.md) (criada pela #7):

> **Ação simples abre um modal sobre a tela atual.** [...] A pessoa não perde de vista o que estava vendo e, ao
> fechar, volta ao mesmo ponto. **Tela nova só para cadastro amplo e específico.** [...] **Na dúvida, modal.**

A #7 já faz Suspender, Cancelar, Retomar e Reativar em modal. Esta issue leva para modal as três telas antigas de ação
simples:

| Tela de hoje | Rota de hoje | Passa a ser |
|---|---|---|
| Devolver para correção (`Pages/AtividadeDevolver.razor`) | `/atividades/{id}/devolver` | Modal sobre a ficha da atividade |
| Reabrir atividade (`Pages/AtividadeReabrir.razor`) | `/atividades/{id}/reabrir` | Modal sobre a ficha da atividade |
| Minha senha (`Pages/MinhaSenha.razor`) | `/minha-senha` | Modal sobre a tela atual, aberto pelos links "Minha senha" (confirmado pelo dono do produto em 14/12/2026) e pelo avatar "Minha conta" (extensão desta spec, seção 3.1), em todas as visões e para todos os perfis |

A tela de responsáveis (`/atividades/{id}/responsaveis`) sai na #10 (seção 14.2). Continuam como tela, por serem
cadastros amplos: atividade, cliente, processo, evento da agenda, usuário e solicitação do cliente.

### Critérios de sucesso

- Devolver, Reabrir e Minha senha abrem no `Dialogo` da #7, sem sair da tela atual e sem classe nova fora do artifact
  do design system.
- As regras do servidor, os casos de uso, o controle de concorrência e a auditoria das alterações não mudam.
  - Os textos também não mudam, salvo os ajustes da seção 3: "Cancelar" vira "Voltar", e o recado vira aviso na ficha.
  - As duas diferenças nos registros de consulta estão na seção 9, aceitas pelo usuário.
- O modal fecha com Esc, com "Voltar", com o botão de fechar e com o voltar do aparelho ou do navegador. O foco volta a
  quem o abriu. Um erro ou um conflito aparece dentro do modal, sem apagar o que foi digitado (a única exceção é a
  "Senha atual" depois de "A senha atual não confere.", decisão do usuário, seção 7.3). No celular, o modal ocupa a
  tela.
- Os endereços antigos deixam de ser tela.
  - Um favorito de devolver ou reabrir leva à ficha.
  - Um favorito de `/minha-senha` leva ao Início com o modal aberto.
- As telas saem das travas e dos testes que as tratavam como tela. Os testes passam a cobrir os modais e os
  redirecionamentos.

### Fora do escopo

- Mudar as regras de devolver, reabrir ou trocar a senha, os casos de uso (`DevolverAtividade`, `ReabrirAtividade`,
  `AlterarMinhaSenha`) ou a `PoliticaDeSenha`. A única mudança na Application é tirar o texto "A senha atual não
  confere." para uma constante pública, com o mesmo texto (seção 7.3).
- Mandar a versão da atividade no devolver e no reabrir. Hoje eles não mandam, e isso não muda.
- Abrir o modal de devolver ou reabrir por endereço. O favorito leva só à ficha.
- Outras telas candidatas a modal. Se surgirem, ficam para outra issue.
- A tarefa de segurança do login (seção 13 da spec da migração), salvo o que o modal de senha resolve de passagem
  (seção 7.5).
- Redesenhar no canvas os quadros `Devolver*` e `MinhaSenha*` (seção 10).

### Antiobjetivos

Mesmo que tudo funcione, a issue falha se:

- O modal abrir sobre dados velhos e mandar ao servidor uma lista de responsáveis que a atividade já não tem, ou que
  não tem alguém acrescentado depois (seção 6.2).
- Depois de fechar o modal de senha, as senhas sobreviverem. Verificável:
  - o `TrocaDeSenha` é desenhado sob `@if` e some ao fechar;
  - ele não tem estado persistente (`PersistentComponentState`, `[PersistentState]` ou serviço com escopo);
  - nenhum componente que continua vivo, o layout inclusive, guarda as senhas;
  - depois de fechar, o DOM não tem nenhum dos três campos.
- Um favorito antigo cair em "Página não encontrada".
- O cliente do portal passar a montar uma página interna (a trava de `RotasDoCliente` afrouxar).
- O Esc ou o voltar do aparelho com o modal aberto pelo menu do "Mais" fechar também o menu, ou sair da tela.

## 2. O componente Diálogo da #7

Lido no branch da #7 (`worktree-agent-a4a6be40c6765cf61`):

- o componente: `c947b01`;
- a ficha com os quatro diálogos: `83cb14c`;
- o desvio na spec: `470c922`;
- mudanças ainda não commitadas no módulo.

A #7 ainda está em andamento. Vale o contrato que entrar na `main`. A tarefa 1 do plano o confere.

### 2.1 O que já está commitado

- **Componente:** `Components/Layout/Dialogo.razor`, com o módulo `Components/Layout/Dialogo.razor.js`.
- **Parâmetros:** `Id`, `Titulo`, `Aberto`, `Ocupado`, `AoFechar` (`EventCallback`), `ChildContent` (o corpo) e
  `Rodape`.
- **Marcação:** `<dialog class="aj-dialogo" id="{Id}" aria-modal="true" aria-labelledby="{Id}-titulo">` com
  `.aj-dialogo__cabeca` (o `h2.aj-dialogo__titulo` e o botão de fechar, `aria-label="Fechar"`), `.aj-dialogo__corpo` e
  `.aj-dialogo__rodape`.
- **Comportamento:**
  - Fechado, não desenha nada.
  - Na passagem de fechado para aberto, o módulo faz o `showModal()` e leva o foco ao primeiro campo do corpo; sem
    campo, ao primeiro botão do rodapé. **Ponto 2 do contrato resolvido.**
  - Esc e o botão de fechar pedem `AoFechar`. Com `Ocupado`, nada fecha e o botão de fechar fica desabilitado.
  - O resto da página fica inerte e o foco fica preso na caixa.
- **Foco de volta: ponto 1 do contrato resolvido, por quem usa.** O `Dialogo` não devolve o foco: quem o abre decide
  para onde ele volta.
  - A ficha da #7 faz isso com `QuemAbriu(...)` e `_focoDeVolta`, que levam o foco à cópia à vista do botão que abriu.
  - A #15 faz o mesmo na ficha (seção 6.5) e no layout (seção 7.6).
- **A ficha da #7:**
  - `MudancaDeSituacao` fica sempre montado, com `Acao` nula quando fechado;
  - os campos `_mudando` e `_mudancaRecusada`;
  - os métodos `PedirMudanca`, `FecharMudancaAsync` e `SituacaoMudadaAsync`;
  - fechar depois de uma recusa relê a ficha;
  - os botões da ficha que abrem diálogo não levam `aria-haspopup`.
- **CSS** (design system `1797264676-fd5f`):
  - `aj-dialogo`, `__cabeca`, `__titulo`, `__corpo` e `__rodape`;
  - `.aj-dialogo__corpo>form{display:contents}`: o formulário filho do corpo segue o espaçamento dele. **Ponto 3 do
    contrato resolvido.**
  - No mobile, o diálogo ocupa a tela, e o rodapé vira grade de duas colunas.
- **Ordem do corpo no `MudancaDeSituacao`:** o aviso de erro, a ajuda (`<span class="aj-ajuda">` com o título da
  atividade) e o formulário.

### 2.2 O que foi pedido à #7 e ainda é contrato vindo dela

O coordenador pediu à #7 os itens abaixo. A #15 os usa como contrato. Se a #7 entrar na `main` sem algum deles, ele
vira **tarefa-portão** da #15: entra no `Dialogo` antes das tarefas que dependem dele.

1. **O módulo trata `cancel` e `close`.**
   - O `cancel` do navegador (Esc, com o foco em qualquer lugar da caixa, e o voltar do Android) é recusado e
     repassado ao componente, que pede `AoFechar` (ou não, com `Ocupado`).
   - O `close` feito pelo navegador (o Esc repetido, que ele não deixa recusar) reabre a caixa com `Ocupado`. Sem
     `Ocupado`, conta como pedido de fechar.
   - Já está no worktree da #7, sem commit (`PedirParaFechar`, `FechouPeloNavegador`, `reabrir`).
2. **O voltar do aparelho ou do navegador com o modal aberto fecha só o modal** (decisão A do usuário, 14/12). A tela
   não muda e o histórico volta ao que era antes de abrir.
   - A forma fica com a #7: por exemplo, uma entrada no histórico ao abrir, consumida ao fechar.
   - O que a #15 exige: o voltar não chega ao `AoNavegar` do layout como mudança de caminho (seção 7.7).
3. **A regra `.aj-dialogo__corpo>form` no artifact**, com o espaçamento do corpo. Já está copiada como
   `display:contents`.
4. **A ordem do corpo é aviso, ajuda e formulário**, com a ajuda em `<span class="aj-ajuda">`.

### 2.3 O que a #15 acrescenta ao Dialogo, se a #7 não tiver

- **`aria-describedby`.** O `Dialogo` ganha um parâmetro opcional com o id do elemento que descreve a caixa (por
  exemplo `DescritoPor`). Quando presente, a caixa leva `aria-describedby="{valor}"`.
  - A #15 o usa para a ajuda (o título da atividade, ou a frase da senha).
  - Combinar o nome com a #7. Se a #7 não tiver criado o parâmetro, ele entra na #15, com teste no
    `DialogoInterativoTests`.

## 3. Decisões

| Tema | Decisão |
|---|---|
| Onde mora o modal de devolver e reabrir | Na ficha da atividade, no molde do `MudancaDeSituacao` da #7. O conteúdo continua em `Components/Atividades/MotivoComResponsaveis.razor`, que perde a carga própria, o cabeçalho e as barras por visão e passa a desenhar o `Dialogo` |
| Dados ao abrir | **Releitura obrigatória** antes de abrir (seção 6.2), com o aviso "Esta atividade não permite mais essa ação." quando a ação deixou de valer. É diferença deliberada em relação aos modais da #7 (seção 6.2 e emenda na seção 13) |
| Onde mora o modal de senha | No `MainLayout`, fora das áreas que ficam inertes com o menu aberto. O conteúdo vai para `Components/Layout/TrocaDeSenha.razor`, desenhado sob `@if` |
| Quem abre o modal de senha | Os cinco pontos de hoje (seção 7.1). Continuam links `<a href="/minha-senha">`, com `@onclick`, `@onclick:preventDefault` e `aria-haspopup="dialog"` |
| `aria-haspopup` | Só nos links de Minha senha, que parecem navegar e não navegam. Os botões da ficha não levam, como os da #7 |
| Endereços antigos | Os três arquivos de página ficam só com a rota e o redirecionamento, que substitui a entrada no histórico (`replace: true`), no molde do `AtividadeResponsaveis.razor` da #10 |
| Favorito de devolver ou reabrir | Leva à ficha, com a origem de Produtores, se houver (`OrigemDaAtividade.Ficha`). Não abre o modal. Vale para qualquer perfil, inclusive a Produção (decisão C do usuário, seção 9) |
| Favorito de `/minha-senha` | Leva a `/?abrir=minha-senha`. O layout tira o parâmetro e abre o modal sobre o Início (seção 8.2) |
| Botão de saída | "Voltar", e não "Cancelar", como pede a issue e como nos modais da #7 |
| Sucesso de devolver e reabrir | O modal fecha, a ficha relê a atividade e mostra o aviso de sucesso com os textos de hoje ("Atividade devolvida para correção.", "Atividade reaberta."), como o `SituacaoMudadaAsync` da #7. Não há mais navegação, então o `Recados` sai desse caminho |
| Recusa do servidor | A mensagem aparece dentro do modal, e o motivo e as marcas ficam. Ao fechar depois de uma recusa, a ficha relê |
| Trava | Os botões Devolver e Reabrir, e a guarda de abrir, usam o estado combinado da ficha: `_ocupado` ou a edição de responsáveis da #10 aberta (seção 6.1) |
| Trava durante o envio | Os campos e os botões ficam desabilitados, e o `Dialogo` recebe `Ocupado`. No modal de senha isso é novo (seção 7.5) |
| Esc com texto digitado | Fecha e descarta, sem perguntar. Decisão desta spec: a issue só diz que o modal fecha com Esc (seção 3.1) |
| Senha atual recusada | Só o campo "Senha atual" volta vazio e recebe o foco. Nova senha e confirmação ficam (decisão B do usuário, seção 7.3) |

### 3.1 Desvios em relação ao texto da issue

- **"As rotas antigas saem."** As rotas não saem do roteador: viram redirecionamento. É o que faz o "endereço antigo
  salvo em favorito leva à ficha" do mesmo critério, e é o molde da #10. Como tela, elas saem.
- **"Minha senha [...] aberto pelo link 'Minha senha' do menu".** A confirmação do dono do produto cobre os links
  "Minha senha". O avatar "Minha conta", que hoje também leva a `/minha-senha`, abrir o mesmo modal é extensão desta
  spec: o destino dele era a mesma tela.
- **"Fecha com Esc e com 'Voltar'".** A issue não diz que o fechamento descarta sem perguntar. Isso é decisão desta
  spec, coerente com a #7.

### 3.2 Abordagens consideradas

1. **Componente de conteúdo na tela que abre, com as páginas antigas só redirecionando (escolhida).**
   - Segue o princípio: o modal abre sobre a tela atual, sem recarregar nada.
   - Segue o molde que a #10 usou para `/responsaveis`.
   - Mantém as travas de rota (login e portal) sem mudança, porque a rota continua existindo e protegida como hoje.
2. **Rota antiga que desenha a ficha com o modal aberto.** O endereço ficaria compartilhável, mas seriam duas páginas
   para a mesma ficha, com o `FocoNoTitulo` e a carga correndo a cada abrir e fechar. A issue também diz que o favorito
   leva à ficha, e não ao modal. Descartada.
3. **Estado do modal na consulta da ficha** (`/atividades/{id}?acao=devolver`). Abrir o modal criaria uma entrada no
   histórico, e a ação poderia já não valer quando o endereço fosse reaberto. Descartada para a ficha.
   - Para a senha, um parâmetro de consulta é o único jeito de atravessar o redirecionamento HTTP: o favorito não tem
     tela de origem. Por isso existe só o `?abrir=minha-senha`, de mão única: o layout o consome e o apaga.
4. **Redirecionamento no servidor** (`MapGet` ou reescrita de URL), em vez da página Razor. Tiraria os três `.razor` da
   trava, mas mudaria o caminho de autorização e o bloqueio do cliente, e se afastaria da #10. Descartada.
5. **Apagar as rotas, como a #7 fez com as dela.** As da #7 nunca chegaram à `main`. As da #15 estão em produção e
   podem estar em favoritos: apagá-las daria "Página não encontrada", contra a issue. Descartada.

## 4. Como funciona hoje (o que muda)

- **Devolver e reabrir.**
  - `AtividadeDevolver.razor` e `AtividadeReabrir.razor` só passam `Id`, `Reabrir` e a origem (`?de=`, `?produtor=`, `?mes=`, `?visao=` e `?data=`) ao
    `MotivoComResponsaveis`.
  - O componente:
    - carrega o perfil (`ObterMeuAcesso`) e a atividade (`ObterAtividade`);
    - confere a permissão (`Acoes.AprovarOuDevolver` ou `Acoes.Reabrir`);
    - mostra o Motivo e o conjunto "Responsáveis que voltam a ter a parte pendente", com todos marcados;
    - valida os dois juntos ("Informe o motivo." e "Marque ao menos um responsável.");
    - envia o motivo aparado e os responsáveis marcados, na ordem da atividade, sem versão;
    - no sucesso, deixa o recado e navega de volta à ficha.
  - Na ficha, Devolver é um link na faixa e na barra fixa do mobile (`BotaoDevolver`). Reabrir é um link na ação
    primária (`AcaoPrimaria`, faixa e barra).
- **Minha senha.**
  - Página com `CabecalhoDePagina` (subtítulo "Depois de alterar, você entra de novo com a nova senha.") e três campos.
  - Envia `AlterarMinhaSenha` e, no sucesso, faz `NavigateTo("/conta/entrar?aviso=senha-alterada", forceLoad: true)`.
  - Na recusa, mostra a mensagem do servidor (`MostrarErro`) com os três campos mantidos. O botão não trava durante o
    envio.
- **`/minha-senha` e os perfis.**
  - Está aberta ao cliente em `RotasDoCliente.Abertas` e não é exclusiva do portal.
  - Os links estão no `MainLayout`: item do menu do cliente, link do bloco do usuário, avatar do trilho e avatar da
    barra superior padrão.
  - O `CabecalhoDePagina` tem mais um link, no avatar da barra superior do mobile.

## 5. Contrato entre a ficha e o modal de devolver e reabrir

O `MotivoComResponsaveis` segue o molde do `MudancaDeSituacao`. Fica sempre montado na ficha e recebe:

- `Detalhe`: a atividade relida ao abrir (seção 6.2);
- `Acao`: um enum novo `{ Devolver, Reabrir }`, nulo quando fechado;
- os retornos de fechar, de concluir (com o texto do aviso), de recusa e de acesso perdido, com os mesmos nomes e
  formas da #7 (`AoFechar`, `AoConcluir`, `AoRecusar`, `AoPerderOAcesso`).

Ao passar de fechado para aberto, ele zera o formulário: motivo vazio, todos os responsáveis do `Detalhe` marcados, sem
aviso e sem erros de campo. É o mesmo cuidado do `_acaoAberta` da #7.

Ele deixa de receber `Id`, `Reabrir` e a origem (`De`, `Produtor`, `Mes`, `Visao` e `Data`), de injetar `NavigationManager` e `Recados` e de chamar `ObterMeuAcesso`.
Quem é da Diretoria a ficha já sabe, e o servidor continua recusando quem não é.

## 6. Devolver e reabrir em modal

### 6.1 Os botões na ficha

- **Devolver.** `BotaoDevolver` ganha a visão, como `AcaoPrimaria`. O link vira
  `<button type="button" class="aj-botao aj-botao--secundario aj-botao--com-icone" id="devolver-{visao}">` (`faixa` ou
  `barra`), com o ícone `devolver` e o texto "Devolver".
- **Reabrir.** Em `AcaoPrimaria`, o link vira `<button type="button" class="aj-botao aj-botao--secundario"
  id="reabrir-{visao}">Reabrir</button>`, como o Retomar e o Reativar da #7.
- **`disabled`:** os dois ficam desabilitados com o estado combinado da ficha, `_ocupado` ou a edição de responsáveis
  da #10 aberta: `disabled="@Travada"`, como o Suspender e o Cancelar da #7.
- **O quadro de responsáveis** fica `Bloqueado` com o diálogo de motivo aberto, como já fica com o da #7.
  - A seção 8 da #10 previa, para Devolver e Reabrir, links sem `href` e com `aria-disabled`. Como agora são botões,
    eles recebem `disabled` (emenda na seção 13).
- **Sem mudança:** quem vê cada botão (as ações que o servidor manda) e onde ele fica (faixa do desktop e do tablet,
  barra fixa do mobile).
- **Sem `aria-haspopup`**, como os botões da #7.

### 6.2 Abrir: releitura obrigatória

**Por que a releitura é obrigatória aqui e não nos modais da #7.** A #7 abre os dela com o `_detalhe` que a ficha já
tem e tirou o aviso de ação que não vale mais. No devolver e no reabrir, isso não serve, por dois motivos:

- **As duas ações não mandam versão.** O servidor não percebe que a pessoa decidiu sobre uma lista velha.
- **`ReabrirPartes` aceita qualquer subconjunto dos responsáveis atuais.**
  - Um responsável acrescentado depois que a ficha carregou não aparece nas caixas e não tem a parte reaberta, sem
    erro nenhum.
  - Um responsável retirado dá erro ("Responsável selecionado não faz parte da atividade.").

Por isso a ficha relê a atividade antes de abrir, como a tela fazia ao carregar e como a #10 faz ao abrir a edição de
responsáveis.

Ao clicar:

1. **Guarda.** Se a ficha está travada (`_ocupado` ou a edição da #10 aberta) ou sem atividade, nada acontece.
2. **Limpeza.** Saem o recado, a mensagem do topo e a confirmação aberta (Concluir, Aprovar ou Excluir), como o
   `PedirMudanca` da #7.
3. **Releitura.** A ficha fica ocupada (`_ocupado`): os botões ficam desabilitados, e um segundo clique não faz outra
   releitura. Ela relê a atividade com a `RecarregarAsync` de hoje, sem mudança:
   - **Acesso negado:** `EncerrarAcesso` ("Seu acesso foi encerrado. Entre novamente.").
   - **Não encontrada:** a ficha mostra "Atividade não encontrada.".
   - **Falha:** a ficha mostra o erro com "Tentar de novo" (o `EstadoDaLista`), como em qualquer releitura.
   - **Sucesso:** a ficha passa a mostrar a atividade relida.
4. **Decisão.** A ficha deixa de estar ocupada.
   - Se a releitura falhou, o modal não abre.
   - Se a ação deixou de valer na atividade relida (`AprovarOuDevolver` ou `Reabrir` falso), o modal não abre. A ficha
     mostra no topo o aviso de atenção "Esta atividade não permite mais essa ação.", que se revela (leva o foco a si).
     É o mesmo texto e o mesmo caminho que a #10 usa ao abrir a edição de responsáveis (seção 7 dela). A forma de a
     ficha mostrar um aviso de atenção é a que a #10 criar, e a #15 a reusa.
   - Senão, o modal abre com a atividade relida.

### 6.3 O modal

- **Diálogo:**
  - `Id`: "devolver" ou "reabrir";
  - `Titulo`: "Devolver para correção" ou "Reabrir atividade";
  - `DescritoPor`: o id da ajuda (seção 2.3).
- **Corpo, nesta ordem (a do `MudancaDeSituacao`):**
  1. O aviso de erro do servidor, quando houver: `<Aviso @key="_versaoDoErro" Tipo="TipoDeAviso.Erro"
     Revelar="true">@_mensagem</Aviso>`, com o `MostrarErro` de hoje (trava `ErrosDeGravacaoTests`).
  2. A ajuda com o título da atividade: `<span class="aj-ajuda" id="{Id}-ajuda">`, o mesmo elemento da #7. Era o
     subtítulo do cabeçalho de detalhe, e no mobile já era essa ajuda.
  3. O formulário (`EditForm`, `id="formulario-do-motivo"`):
     - "Motivo": `InputTextArea`, 4 linhas, `maxlength` `AtividadeHistoricoStatus.TamanhoMaximoMotivo`, `aj-campo`;
     - o conjunto "Responsáveis que voltam a ter a parte pendente": `fieldset.aj-conjunto`, uma `aj-opcao` por
       responsável, com `aria-invalid`, `aria-describedby` e `aj-rotulo--erro` no erro, como hoje.
- **Rodapé:**
  - "Voltar" (`aj-botao aj-botao--secundario`, `type="button"`), que pede para fechar;
  - o envio (`aj-botao aj-botao--primario aj-botao--com-icone`, `type="submit"`, `form="formulario-do-motivo"`), com o
    ícone `devolver` e "Devolver" ou "Reabrir".
- **Foco:** vai ao Motivo ao abrir, pelo módulo do `Dialogo`.

### 6.4 Validação e envio

Os campos, a ordem e as regras de hoje:

- **Erros na tela.** Os dois erros aparecem juntos, cada um no seu campo, e nada é enviado: "Informe o motivo." (o
  `Required` recusa também o motivo só com espaços) e "Marque ao menos um responsável.".
- **O que vai ao servidor.** O motivo vai aparado, e os responsáveis marcados vão na ordem da atividade. O caso de uso é
  `DevolverAtividade` ou `ReabrirAtividade`, sem versão.
- **Durante o envio** ficam desabilitados o Motivo, as caixas, "Voltar", o envio e o botão de fechar (`Ocupado`). Esc e
  o voltar do aparelho não fecham. Um segundo clique não envia de novo.
- **Acesso negado:** `AoPerderOAcesso`. A ficha faz `EncerrarAcesso`, o que fecha o modal.
- **Qualquer outra recusa:** validação do domínio, "Atividade não encontrada." ou o conflito de concorrência
  (`AcessoAAtividade.Alterada`: "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.").
  - A mensagem aparece no aviso de erro do modal e recebe o foco, a cada tentativa.
  - O motivo e as marcas ficam como estão, e os botões voltam a funcionar.
  - `AoRecusar` avisa a ficha, que relerá ao fechar.
  - A pessoa pode tentar de novo ou fechar. Como não há versão no pedido, tentar de novo é seguro: o servidor relê a
    atividade.
- **Sucesso** (`AoConcluir` com o texto):
  - os botões ficam travados até o modal sumir;
  - a ficha fecha o modal, relê a atividade (`RecarregarAsync`) e mostra o aviso de sucesso no topo (`Avisar`, que se
    revela): "Atividade devolvida para correção." ou "Atividade reaberta.";
  - se a releitura falhar, aparece o aviso de hoje no `ExecutarAsync`: "Atividade devolvida para correção, mas não foi
    possível atualizar a ficha.";
  - não há navegação: o endereço da ficha, com a origem (de Produtores ou do calendário), fica como está.

### 6.5 Fechar

- Esc, "Voltar", o botão de fechar e o voltar do aparelho ou do navegador fecham sem enviar.
  - O que foi digitado se perde.
  - Na próxima abertura, o motivo volta vazio e todos os responsáveis voltam marcados.
- **Foco:** volta ao botão que abriu, na cópia à vista, pelo `QuemAbriu` e `_focoDeVolta` da ficha:
  `#devolver-faixa, #devolver-barra` ou `#reabrir-faixa, #reabrir-barra`.
  - Se o botão não existe mais (a releitura depois de uma recusa o tirou), o módulo de foco não acha nenhum à vista, e
    a rede de foco (`vigiarFoco`) leva o foco ao título.
- **Depois de uma recusa,** fechar relê a atividade (`RecarregarAsync`), para os botões acompanharem o servidor. Sem
  recusa, fechar não relê (decisão D, seção 9).
- **O modal também fecha, sem foco de volta, quando a ficha sai de cena:**
  - `CarregarAsync` (o "Tentar de novo" e a troca de `Id` na mesma página);
  - `EncerrarAcesso`.
  - São os mesmos pontos em que a #7 zera o `_mudando`.

### 6.6 Celular

- O diálogo ocupa a tela, pelo CSS da #7.
- O rodapé tem "Voltar" e o envio lado a lado, nas duas colunas.
- **Teclado virtual:** com ele aberto, o corpo do diálogo rola (`overflow:auto` do `aj-dialogo__corpo`), e o rodapé
  continua alcançável. A seção 15 confere.
- As três barras por visão do componente (`aj-so-desktop`, `aj-so-tablet` e `aj-so-mobile` com `aj-acoes--medio` e
  `aj-acoes--fixa`) saem: o rodapé do diálogo serve às três visões.

### 6.7 Produção e cliente

- **Produção:** não vê Devolver nem Reabrir, como hoje, então o modal não abre para ela. O servidor continua recusando
  com acesso negado.
  - O favorito antigo de devolver ou reabrir a leva à ficha (decisão C, seções 8.1 e 9).
- **Cliente:** não monta a ficha nem o redirecionamento (`RotasDoCliente`), como hoje.

## 7. Minha senha em modal

### 7.1 Onde abre

São cinco pontos, que continuam `<a href="/minha-senha">`:

| Ponto | Arquivo | Visão | Seletor do foco de volta |
|---|---|---|---|
| Item "Minha senha" do menu do portal | `MainLayout.razor` (era `NavLink`) | Menu lateral (desktop) e menu do "Mais" (tablet e mobile), só para o cliente | `#menu-principal a.aj-menu__item[href="/minha-senha"]` |
| Link "Minha senha" do bloco do usuário, no pé do menu | `MainLayout.razor` (era `NavLink`) | Menu lateral e menu do "Mais", todos os perfis | `.aj-usuario a[href="/minha-senha"]` |
| Avatar "Minha conta" do trilho | `MainLayout.razor` | Tablet | `.aj-trilho .aj-avatar` |
| Avatar "Minha conta" da barra superior padrão | `MainLayout.razor` | Mobile, telas sem cabeçalho próprio | `.aj-barra-superior .aj-avatar` |
| Avatar "Minha conta" da barra superior da tela | `CabecalhoDePagina.razor` | Mobile | `.aj-barra-superior .aj-avatar` |

- **Os dois avatares da barra superior** usam o mesmo seletor. Uma tela com cabeçalho próprio põe a barra dela no lugar
  da padrão, e o módulo de foco escolhe a primeira à vista.
- **A marcação de cada ponto:**
  - os dois `NavLink` viram `<a>` simples, com as mesmas classes (`aj-menu__item` no item do portal): o
    `@onclick:preventDefault` não vale em componente, e o destino não é mais página, então nunca fica "atual";
  - cada link ganha `@onclick` (abrir o modal), `@onclick:preventDefault` e `aria-haspopup="dialog"`, depois dos
    atributos que já existem, para não mudar o começo da marcação que os testes recortam.
- **O `href` continua, e isto é o que cada clique faz:**
  - o clique simples, inclusive com Ctrl, Cmd ou Shift, abre o modal. O `preventDefault` vale para qualquer clique, e
    nenhum deles abre nova aba;
  - o clique do meio (`auxclick`, que o `@onclick` não recebe) e o "Abrir em nova aba" do menu de contexto abrem
    `/minha-senha` numa aba nova;
  - o clique antes de o circuito conectar navega para `/minha-senha`;
  - esses caminhos passam pelo redirecionamento da seção 8.2 e também abrem o modal.
- **O avatar do `CabecalhoDePagina`** abre o modal pelo `ContextoDoLayout`, que ganha um terceiro membro:
  `EventCallback AbrirMinhaSenha`, ao lado de `AlternarMenu`.
- **Aberto pelo menu do "Mais"** (tablet e mobile):
  - o menu continua aberto por baixo, e o modal abre por cima;
  - ao fechar, o foco volta ao link, dentro do menu;
  - o `<dialog>` fica fora do `aside` do menu, então o Esc do modal não chega ao `@onkeydown` do menu e não o fecha;
  - a volta no histórico que consome a entrada do modal (o `history.back()` do `Dialogo` ao fechar, ou o voltar do
    aparelho, que pode chegar antes ou depois do fechamento) chega ao layout como troca de endereço na mesma tela; o
    `AoNavegar` não a trata como "escolher no menu a tela em que já se está" e não fecha o menu (achado da revisão de
    código, conferido no navegador em 15/12);
  - o `<dialog>` também fica fora da `.aj-app__coluna` e das navegações, que recebem `inert` com o menu aberto: ele é o
    último filho de `.aj-app`, depois do véu. Um diálogo dentro de um ancestral `inert` também ficaria inerte.

### 7.2 O modal

- **Diálogo:**
  - `Id`: "minha-senha";
  - `Titulo`: "Minha senha";
  - `DescritoPor`: "minha-senha-ajuda".
- **Corpo, nesta ordem:**
  1. o aviso de erro (`<Aviso @key="_versaoDoErro" ...>` com `MostrarErro`, trava `ErrosDeGravacaoTests`);
  2. a ajuda `<span class="aj-ajuda" id="minha-senha-ajuda">Depois de alterar, você entra de novo com a nova
     senha.</span>` (era o subtítulo da página);
  3. o formulário (`EditForm`, `id="formulario-da-senha"`), com três `RotuloDeCampo`:
     - "Senha atual": `type="password"`, `autocomplete="current-password"`;
     - "Nova senha": `type="password"`, `autocomplete="new-password"`;
     - "Confirme a nova senha": `type="password"`, `autocomplete="new-password"`.
- **Rodapé:** "Voltar" (secundário) e "Alterar senha" (primário, `type="submit"`, `form="formulario-da-senha"`).
- **Foco:** vai à "Senha atual" ao abrir, pelo módulo do `Dialogo`.

### 7.3 Regras e mensagens

- **Na tela**, por campo, como hoje:
  - "Informe a senha atual.";
  - "Informe a nova senha.";
  - "A confirmação não confere com a nova senha." (`Compare`).
- **No servidor** (`AlterarMinhaSenha`, sem mudança de regra):
  - sem ator ou sem usuário: "Acesso negado.";
  - senha atual errada: "A senha atual não confere.". O texto passa a uma constante pública, por exemplo
    `AlterarMinhaSenha.SenhaAtualNaoConfere`, que o manipulador e o modal usam;
  - `PoliticaDeSenha`: "A senha deve ter ao menos 8 caracteres." ou "A senha deve ter até 128 caracteres.";
  - no sucesso: `Usuario.DefinirSenha` grava o hash, renova a `VersaoDeSessao` e anota `EventosDeSeguranca.SenhaAlterada`.
- **As recusas do servidor**, inclusive "Acesso negado.", aparecem no aviso de erro do modal, como hoje na página.
- **"A senha atual não confere."** (decisão B do usuário, 14/12):
  - o aviso aparece, com a troca de chave de sempre;
  - o campo "Senha atual" volta vazio e o foco termina nele, depois da revelação do aviso;
  - "Nova senha" e "Confirme a nova senha" ficam preenchidas.
- **As outras recusas:** os três campos ficam como foram digitados, e o foco vai ao aviso a cada tentativa.
- **Sem conflito de versão.** A troca de senha não tem versão, e isso não muda.

### 7.4 Sessão

Nada muda no servidor:

- **Ao gravar,** a `VersaoDeSessao` nova derruba todas as sessões do usuário, inclusive a atual:
  - **cookie:** `ValidacaoDeSessao` o recusa na próxima requisição HTTP;
  - **circuito aberto:** `ContextoDeAcesso` devolve nulo na próxima operação, em outra aba ou outro aparelho.
- **No sucesso,** o modal faz o que a página faz hoje:
  `NavigateTo("/conta/entrar?aviso=senha-alterada", forceLoad: true)`.
  - É uma carga inteira: a página de entrar é estática, o cookie velho é recusado e limpo, e aparece "Senha alterada.
    Entre novamente com a nova senha.".
  - Os botões ficam travados até a navegação, para um clique tardio não enviar de novo.

### 7.5 Envio

Durante o envio, os três campos, "Voltar", "Alterar senha" e o botão de fechar ficam desabilitados (`Ocupado`). Esc e o
voltar do aparelho não fecham, e um segundo envio não manda outro pedido.

Na página de hoje o botão não trava. É a parte de Minha senha da tarefa de segurança da spec da migração, resolvida de
passagem (emenda na seção 13). O login continua na tarefa própria.

### 7.6 Fechar e o foco de volta

- Esc, "Voltar", o botão de fechar e o voltar do aparelho ou do navegador fecham o modal.
- **O que se apaga.** O layout tira o `TrocaDeSenha` da árvore (`@if`).
  - A próxima abertura começa com os campos vazios e sem aviso.
  - Nada da senha fica no layout (antiobjetivo da seção 1).
- **Foco de volta.**
  - Ao abrir por um dos cinco pontos, o layout guarda o seletor dele (tabela da seção 7.1).
  - Ao fechar, pede o foco a esse seletor pelo `_focoPendente` que já existe.
  - **Aberto pelo `?abrir=minha-senha`:** não há quem abriu. O foco vai ao título da tela (`Foco.FocarTituloVisivelAsync`,
    como a rede de foco).

### 7.7 Navegação com o modal aberto

O `AoNavegar` do layout (seção 8.2 para o parâmetro) segue esta ordem:

1. **Mudança de caminho** (o `_caminho` muda) fecha o modal de senha e descarta o `TrocaDeSenha`, sem foco de volta. A
   tela nova leva o foco ao título (`FocoNoTitulo`).
   - Com o resto da página inerte, isso só acontece por navegação de programa, ou por outra aba que mude o circuito.
2. **Troca que não muda o caminho** não fecha nem reabre o modal. É, por exemplo, a que só tira o `?abrir=minha-senha`,
   ou a entrada de histórico que o `Dialogo` usar para o voltar do aparelho.
3. **O voltar do aparelho ou do navegador** fecha só o modal, pelo `Dialogo` (decisão A, seção 2.2). A tela fica.

### 7.8 Celular

- O diálogo ocupa a tela, com "Voltar" e "Alterar senha" no rodapé, lado a lado.
- O bloco `aj-so-mobile` com a ajuda e a barra fixa `aj-acoes--fixa` da página saem.
- **Teclado virtual e gerenciador de senhas:** os `autocomplete` ficam como hoje, e a seção 15 confere os dois no
  aparelho.

## 8. Endereços antigos

### 8.1 Devolver e reabrir

- `AtividadeDevolver.razor` e `AtividadeReabrir.razor` ficam só com:
  - a rota;
  - os parâmetros `Id`, `De`, `Produtor`, `Mes`, `Visao` e `Data`;
  - em `OnInitialized`, `Navegacao.NavigateTo(OrigemDaAtividade.Ficha(Id, De, Produtor, Mes, Visao, Data), replace: true)`.
  É o molde do `AtividadeResponsaveis.razor` da #10.
- **Com `BlazorDisableThrowNavigationException=true`:**
  - na pré-renderização, a navegação não lança exceção, e o .NET 10 responde `302 Found` com `Location` igual ao
    endereço da ficha (`/atividades/{id}`, com a consulta de origem, se houver);
  - dentro do circuito, a mesma chamada troca de tela e substitui a entrada do histórico (`ReplaceHistoryEntry`).
  - Os arquivos não desenham marcação.
- **Para qualquer perfil interno** (decisão C do usuário, 14/12):
  - o arquivo não consulta nada e só redireciona;
  - a Produção que abre um favorito antigo cai na ficha, como qualquer outra pessoa, e a ficha mostra o que ela pode
    ver.
  - Hoje a tela de devolver mostrava "Acesso negado." à Produção sem consultar a atividade. A diferença na auditoria
    está na seção 9.
- **A proteção continua a de hoje**, porque a rota continua existindo:
  - quem não entrou vai ao login (`AutenticacaoWebTests`);
  - o cliente não monta a página e vê "Página não encontrada", sem consultar nada (`PortalDoClienteWebTests`).
- **O comentário de `OrigemDaAtividade`** deixa de citar devolver e reabrir como telas de ação.

### 8.2 Minha senha

- `MinhaSenha.razor` fica só com a rota e, em `OnInitialized`, `Navegacao.NavigateTo("/?abrir=minha-senha", replace:
  true)`. Na pré-renderização, é `302 Found` com `Location: /?abrir=minha-senha`.
- **O parâmetro:**
  - o nome e o valor ficam numa constante compartilhada com o layout; o lugar fica com quem implementa;
  - o `ReturnUrl=/minha-senha` do login passa por `UrlLocal.Normalizar` sem mudança;
  - o `/?abrir=minha-senha` também passaria, se alguém o usasse como `ReturnUrl`.
- **`RotasDoCliente` não muda.** `minha-senha` continua em `Abertas` e fora de `SoDoPortal`, para o cliente montar o
  redirecionamento. O `""` do Início já é aberto.
- **Quando o pedido vale.** Só no Início (caminho `""`) e só com o valor exato `minha-senha` (comparação ordinal).
  - Em outra tela, ou com outro valor, o parâmetro é ignorado e fica no endereço.
  - Outros parâmetros de consulta do Início também valem.
- **Quando o layout lê o pedido:**
  - na inicialização (o endereço com que o layout nasceu);
  - em `AoNavegar`, quando uma navegação dentro do circuito chega ao Início com o parâmetro.
- **Quando consome o pedido.** Depois que o ator é conhecido e o desenho é interativo: num `OnAfterRenderAsync` com o
  pedido pendente e `_ator` não nulo, e não no `firstRender` em si. O ator pode chegar depois do primeiro desenho,
  quando não veio da pré-renderização. A ordem:
  1. Trocar o endereço pelo mesmo sem `abrir`, preservando os outros parâmetros, com `replace: true`. Essa troca não
     muda o caminho, então o `AoNavegar` não fecha nem reabre nada (seção 7.7).
  2. Abrir o modal, sem seletor de volta (o foco de volta vai ao título).
- **Sem ator** (acesso encerrado) ou com a página não montada (`PaginaMontada` falso), o pedido é descartado sem abrir
  e sem mexer no endereço. A tela segue com o que já mostra.
  - O cliente monta o Início, então isso não acontece nos perfis de hoje.
- **A troca é para a mesma página.** O `FocoNoTitulo` não move o foco, porque o tipo da página é o mesmo, e o Início
  não é recriado. Ele não lê o parâmetro e não precisa saber dele.
- **Caminhos que passam por aqui:**
  - favorito;
  - nova aba (clique do meio ou menu de contexto);
  - clique antes de o circuito conectar;
  - `ReturnUrl=/minha-senha` depois do login. O `AutenticacaoWebTests.ReturnUrl_local_e_respeitado` continua valendo:
    o login devolve `/minha-senha`, e daí vem o redirecionamento.

## 9. Auditoria

As alterações e os eventos de segurança não mudam, porque os casos de uso e os pedidos enviados são os mesmos:

- **Devolver e reabrir:** a transição e o motivo no histórico da atividade (`AtividadeHistoricoStatus`), as partes que
  voltam a pendentes e os registros de alteração do `AuditoriaInterceptor`.
- **Senha:** `EventosDeSeguranca.SenhaAlterada` ("Usuario", id do usuário). A senha não entra em registro nenhum.
- **Acesso negado nas ações:** os mesmos caminhos registram `AcessoNegado`.

Os registros de consulta mudam nestes casos, todos aceitos pelo usuário em 14/12:

| Caminho | Hoje | Com o modal | Aceito por |
|---|---|---|---|
| Abrir devolver ou reabrir | 1 "Visualizou" (a tela carrega a atividade) | 1 "Visualizou" (a ficha relê antes de abrir) | Sem diferença |
| Gravar com sucesso | 1 "Visualizou" (a ficha carrega de novo depois da navegação) | 1 "Visualizou" (a ficha relê) | Sem diferença |
| Desistir sem recusa | 1 "Visualizou" (o "Cancelar" leva à ficha, que carrega) | Nenhum (o modal fecha e a ficha fica) | Decisão D |
| Desistir depois de uma recusa | 1 "Visualizou" | 1 "Visualizou" (a ficha relê ao fechar) | Sem diferença |
| Produção num favorito de devolver ou reabrir | Nenhum: a tela checava o perfil e mostrava "Acesso negado." sem consultar | A ficha carrega: "Visualizou" se ela vê a atividade, ou o `AcessoNegado` de `AcessoAAtividade.RegistrarNegadoAsync` se não vê | Decisão C |
| Favorito de `/minha-senha` | Nenhum: a página não consulta | As consultas de abrir o Início, as mesmas de qualquer abertura do Início | Consequência do redirecionamento ao Início (seção 8.2) |

## 10. Design system

- **Nenhuma classe nova** fora do artifact (https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS). `tokens.css` e
  `componentes.css` não são editados à mão.
- **O que os modais usam:**
  - as classes do Diálogo e a regra `.aj-dialogo__corpo>form`, que a #7 copiou;
  - `aj-ajuda`, `aj-rotulo`, `aj-rotulo--erro`, `aj-campo`, `aj-campo-erro`, `aj-conjunto`, `aj-opcao`,
    `aj-opcao__caixa`;
  - `aj-botao` com `--primario`, `--secundario` e `--com-icone`;
  - as classes do `Aviso`.
- **O que fica sem uso nas telas:**
  - `aj-acoes--medio`, que só o devolver e o reabrir usavam desde a #10;
  - talvez `aj-painel--estreito`, se nenhuma outra tela o usar.
  Ficam no CSS: limpar é decisão do design system, fora desta issue.
- **O canvas** ainda mostra os quadros `Devolver*` e `MinhaSenha*` como telas, e o reabrir como "a tela de devolver",
  como a #10 deixou anotado para `Responsaveis*`. Redesenhá-los como modal é pendência do design system e não bloqueia
  a issue.

## 11. Arquivos

| Arquivo | Mudança |
|---|---|
| `Components/Layout/Dialogo.razor` (da #7) | Só se a #7 não trouxer: `DescritoPor` (2.3) e os itens da 2.2 que faltarem (tarefa-portão) |
| `Components/Atividades/MotivoComResponsaveis.razor` | Vira o conteúdo do modal (seções 5 e 6). Sai a carga, o cabeçalho de detalhe, o `CargaDoFormulario`, as barras por visão, a navegação e o `Recados` |
| `Components/Pages/AtividadeFicha.razor` | Botões Devolver e Reabrir; abrir com releitura e trava combinada; o campo do diálogo aberto e o de recusa; sucesso, recusa e foco de volta; fechar em `CarregarAsync` e `EncerrarAcesso` |
| `Components/Pages/AtividadeDevolver.razor`, `AtividadeReabrir.razor` | Só o redirecionamento (8.1) |
| `Components/Layout/TrocaDeSenha.razor` | **Novo:** o conteúdo do modal de senha (seção 7) |
| `Components/Pages/MinhaSenha.razor` | Só o redirecionamento (8.2) |
| `Components/Layout/MainLayout.razor` | Os quatro links, o modal no fim de `.aj-app`, o seletor de volta, o `?abrir=minha-senha`, o `AoNavegar`, o `ContextoDoLayout` com o callback novo e o comentário do topo |
| `Components/Layout/ContextoDoLayout.cs` | `EventCallback AbrirMinhaSenha` |
| `Components/Layout/CabecalhoDePagina.razor` | O avatar abre o modal pelo contexto |
| `Components/Atividades/OrigemDaAtividade.cs` | Só o comentário |
| `Application/Identidade/AlterarMinhaSenha.cs` | Só a constante do texto "A senha atual não confere." |
| `docs/principios-da-aplicacao.md` (da #7) | Se tiver lista de telas em modal, ganha devolver, reabrir e Minha senha. Nenhum princípio novo: princípio só o usuário declara |

## 12. Testes

A lista abaixo é o que o plano precisa cobrir.

### 12.1 Testes existentes que quebram

| Arquivo | Casos | O que acontece |
|---|---|---|
| `AtividadeDevolucaoInterativaTests` | Os 12 | Reescritos para o modal (12.2). Saem as asserções de navegação e de recado, que viram aviso na ficha. `Producao_ve_acesso_negado_sem_consultar_a_atividade` sai, porque o componente não consulta mais o perfil (o servidor continua recusando, coberto nos testes de aplicação). `Sem_a_permissao_avisa...` passa para a abertura pela ficha |
| `AtividadeDevolucaoWebTests` | Os 5 (pré-renderização das telas) | Dão lugar aos testes de redirecionamento (12.3) |
| `MinhaSenhaInterativaTests` | `Senha_atual_recusada_leva_o_foco_ao_aviso_de_erro_a_cada_tentativa` | Passa a desenhar o `TrocaDeSenha`, e o foco final passa a ser o campo "Senha atual" (decisão B). O formulário deixa de ser `form.aj-painel` |
| `MinhaSenhaWebTests` | `Minha_senha_tem_o_painel_o_voltar_do_mobile_e_um_botao_por_visao` | Sai. No lugar, o redirecionamento e os links (12.3) |
| `AtividadeFichaInterativaTests` | `Vindo_de_produtores_os_links_de_acao_levam_a_origem_adiante`, `Vindo_de_produtores_o_reabrir_leva_a_origem_adiante`, `Fora_de_produtores_os_links_de_acao_vao_sem_query` | Saem `/devolver` e `/reabrir` dos links esperados. O de reabrir passa a conferir que a origem fica no endereço depois de reabrir. A #10 mexe nas mesmas listas (tira `/responsaveis`) |
| `AtividadeFichaWebTests` | `Caso_A_...` (linha 277 hoje) e `Caso_D_...` (linha 333 hoje) | O `<a href=".../devolver">` e o `<a href=".../reabrir">` viram os `<button>` da seção 6.1 |
| `LayoutWebTests` | `Minha_senha_e_pagina_nao_encontrada_nao_acendem_nada` e `Toda_tela_da_equipe_abre_o_conteudo_com_um_bloco_do_design_system` | Sai o `InlineData("/minha-senha")` dos dois (agora é redirecionamento). `Avatar_da_barra_superior_traz_as_iniciais` continua passando (o atributo novo vem depois) |
| `PaginasProtegidasTests` | `Qualquer_usuario_autenticado_abre_a_troca_de_senha` | Passa a conferir o redirecionamento para `/?abrir=minha-senha` |
| `PortalDoClienteWebTests` | `Cliente_abre_a_troca_de_senha` | Idem, para o cliente |
| `ComponentesDoDesignSystemTests` | As duas expressões das linhas 552 e 558 (`aria-label="Minha conta">`) | Aceitam o `aria-haspopup="dialog"` depois do `aria-label` |
| `ErrosDeGravacaoTests` | Lista `Formularios` | `Components/Pages/MinhaSenha.razor` dá lugar a `Components/Layout/TrocaDeSenha.razor`. `MotivoComResponsaveis.razor` fica |
| `TelasNoDesignSystemTests` | Lista `Migradas` | Entra `Components/Layout/TrocaDeSenha.razor`. `AtividadeDevolver.razor`, `AtividadeReabrir.razor`, `MinhaSenha.razor` e `MotivoComResponsaveis.razor` ficam: a trava recursiva exige todo `.razor` numa das listas, e os três primeiros agora só redirecionam (como o `AtividadeResponsaveis.razor` na #10) |

Continuam como estão e precisam passar:

- `AutenticacaoWebTests`: o anônimo vai ao login em `/minha-senha`, `/devolver` e `/reabrir`, e o `ReturnUrl` para
  `/minha-senha` é respeitado.
- `PortalDoClienteWebTests`:
  - os destinos do menu, do trilho e da barra, com `/minha-senha` (o `href` fica);
  - o cliente em `/devolver` e `/reabrir` vê "Página não encontrada".
- `SolicitacoesWebTests.Menu_do_cliente_e_da_diretoria_tem_solicitacoes` (linhas 133 a 137): os destinos do menu
  lateral e do trilho do cliente terminam em `/minha-senha`.
- `RotasDoClienteTests` (em `TelasPurasTests.cs`): `minha-senha` continua permitida e não exclusiva.
- `AgendaWebTests` (linha 158) e `InicioWebTests` (linha 47).
- `SenhaTests`, `EventosDeSegurancaTests`, `ConsultaDeAuditoriaTests`, `PortalDoClienteTests` e os testes de domínio e
  de aplicação de devolver e reabrir: os casos de uso não mudam.

### 12.2 Testes novos (bUnit)

**Ficha: devolver e reabrir** (reescrita de `AtividadeDevolucaoInterativaTests`, desenhando a `AtividadeFicha`).

- **Botões:**
  - Devolver na faixa e na barra são `button` com `id` `devolver-faixa` e `devolver-barra`;
  - Reabrir também, com `reabrir-faixa` e `reabrir-barra`;
  - nenhum dos dois tem `aria-haspopup`;
  - nenhum link `/devolver` ou `/reabrir` na ficha;
  - com a edição de responsáveis da #10 aberta, Devolver e Reabrir ficam `disabled`, e o clique não relê nem abre;
  - com `_ocupado` (durante a releitura), também.
- **Abrir:**
  - manda um `ObterAtividade` a mais e abre o `dialog#devolver` com:
    - o título "Devolver para correção";
    - a ordem do corpo: aviso, ajuda e formulário;
    - a ajuda com o título da atividade relida e o `aria-describedby` apontando para ela;
    - o motivo vazio e todos os responsáveis da atividade relida marcados, inclusive um que não estava na ficha antes;
  - com reabrir, o mesmo com "Reabrir atividade" e o botão "Reabrir";
  - dois cliques seguidos fazem uma releitura só;
  - abrir fecha a confirmação aberta (Aprovar, por exemplo) e tira o recado e a mensagem do topo;
  - releitura que tira a permissão: sem diálogo, aviso de atenção "Esta atividade não permite mais essa ação." com o
    foco pedido a ele, e o botão some;
  - releitura que falha: o erro com "Tentar de novo" e nenhum diálogo;
  - releitura não encontrada: "Atividade não encontrada.";
  - releitura com acesso negado: "Seu acesso foi encerrado. Entre novamente.".
- **Validação:** sem motivo, sem responsável e os dois juntos. Nada é enviado, e o `aria-invalid` e o
  `aria-describedby` do conjunto aparecem.
- **Envio:**
  - desmarcar um envia só o outro, com o motivo aparado e na ordem da atividade;
  - no sucesso, o diálogo some, a ficha relê, aparece o aviso de sucesso com o foco pedido a ele, e o endereço não muda
    (inclusive com a origem de Produtores ou do calendário);
  - no sucesso com releitura que falha: "Atividade devolvida para correção, mas não foi possível atualizar a ficha.".
- **Recusa:** validação do domínio e `TipoErro.Conflito` com `AcessoAAtividade.Alterada`.
  - A mensagem fica no diálogo, o motivo e as marcas ficam, e o foco vai ao aviso a cada tentativa.
  - Fechar depois relê a ficha.
- **Ocupado:**
  - durante o envio, Esc e "Voltar" não fecham, e os campos ficam desabilitados;
  - um segundo envio não dispara outro pedido;
  - depois do sucesso, nenhum envio tardio.
- **Fechar:**
  - Esc, "Voltar" e o botão de fechar fecham sem enviar, e o foco é pedido a `#devolver-faixa, #devolver-barra`;
  - reabrir o modal traz o motivo vazio e todos marcados;
  - fechar sem recusa não relê.
- **A ficha sai de cena:**
  - "Tentar de novo" (`CarregarAsync`) com o diálogo aberto o fecha;
  - `EncerrarAcesso` o fecha;
  - a troca de `Id` na mesma página o fecha.
- **Acesso negado no envio:** o diálogo some e a ficha mostra o acesso encerrado.

**Redirecionamentos dentro do circuito** (bUnit, `BunitNavigationManager`):

- `AtividadeDevolver` e `AtividadeReabrir`:
  - o último destino é `/atividades/{Id}`, com `NavigationOptions.ReplaceHistoryEntry` verdadeiro;
  - `?de=produtores&produtor={id}&mes=AAAA-MM` e `?de=calendario&visao=semana&data=AAAA-MM-DD` seguem adiante;
  - produtor inválido deixa só `?de=produtores`.
- `MinhaSenha`: o destino é `/?abrir=minha-senha`, com `ReplaceHistoryEntry`.

**Layout: Minha senha** (em `MainLayoutInterativoTests`).

- **Abrir pelos cinco pontos.** Cada um abre o `dialog#minha-senha` sem navegar e leva `aria-haspopup="dialog"` e
  `href="/minha-senha"`:
  - o item do menu do cliente;
  - o link do bloco do usuário;
  - o avatar do trilho;
  - o avatar da barra superior padrão;
  - o avatar do `CabecalhoDePagina`, pelo contexto.
- **Fechar:**
  - Esc, "Voltar" e o botão de fechar fecham;
  - o foco é pedido ao seletor de quem abriu, um caso por ponto, pela tabela da seção 7.1;
  - aberto pelo `?abrir`, o foco vai ao título.
- **Pelo menu do "Mais":**
  - o menu continua aberto;
  - o `dialog` não é descendente de um elemento com `inert`;
  - o Esc no diálogo não fecha o menu.
- **Navegação com o modal aberto:**
  - uma navegação para outro caminho fecha o modal e tira o `TrocaDeSenha` da árvore;
  - uma troca só de consulta não fecha;
  - o voltar do aparelho, pelo mecanismo do `Dialogo` da #7, fecha só o modal e não muda a tela.
- **O parâmetro `?abrir=minha-senha`:**
  - com o ator já conhecido, abre o modal e troca o endereço pelo mesmo sem o parâmetro (`replace`);
  - a troca preserva os outros parâmetros (`/?x=1&abrir=minha-senha` vira `/?x=1`);
  - a troca não fecha o modal que acabou de abrir, e ele não reabre;
  - um valor diferente (`abrir=outra`, `abrir=Minha-Senha`) não abre;
  - em outra tela (`/atividades?abrir=minha-senha`) não abre;
  - o cliente do portal abre;
  - com o ator chegando depois do primeiro desenho (sem estado persistido), abre só depois que o ator chega;
  - sem ator, não abre e não mexe no endereço;
  - uma navegação no circuito para `/?abrir=minha-senha` abre.
- **Descarte:** fechar e reabrir traz os campos vazios e sem aviso. Depois de fechar, a marcação não tem nenhum
  `input[type=password]`.

**`TrocaDeSenha`** (reescrita de `MinhaSenhaInterativaTests`):

- **Senha atual recusada** (`AlterarMinhaSenha.SenhaAtualNaoConfere`):
  - o aviso aparece;
  - "Senha atual" fica vazia e é o último foco pedido;
  - "Nova senha" e "Confirme a nova senha" continuam preenchidas;
  - a cada tentativa.
- **Outra recusa** (a mensagem da política): os três campos ficam, e o foco vai ao aviso a cada tentativa.
- **Validação:** as três mensagens de campo, e nada é enviado.
- **Sucesso:**
  - `NavigateTo("/conta/entrar?aviso=senha-alterada")` com `forceLoad` verdadeiro;
  - os botões ficam travados;
  - um segundo envio não manda outro `AlterarMinhaSenha`.
- **Durante o envio:** os campos e os botões ficam desabilitados, e Esc não fecha.

**`UrlLocal`:** `Normalizar("/minha-senha")` e `Normalizar("/?abrir=minha-senha")` devolvem o mesmo endereço.

### 12.3 Testes novos (aplicação de teste com banco)

- **Devolver e reabrir:**
  - Diretoria logada em `/atividades/{id}/devolver` e `/reabrir` recebe `302` com `Location` exatamente
    `/atividades/{id}`;
  - com `?de=produtores&produtor={id}&mes=AAAA-MM`, `Location` é `/atividades/{id}?de=produtores&produtor={id}&mes=AAAA-MM`; com `?de=calendario&visao=semana&data=AAAA-MM-DD`, a mesma consulta segue;
  - com produtor que não é id, `Location` é `/atividades/{id}?de=produtores`.
- **Produção num favorito** (decisão C):
  - em `/atividades/{id}/devolver`, recebe o mesmo `302`;
  - seguindo para a ficha, a ficha pré-renderizada mostra a atividade que ela vê, sem Devolver;
  - fica o registro de consulta da ficha. Numa atividade que ela não vê, fica o `AcessoNegado`.
- **Minha senha:** equipe e cliente logados em `/minha-senha` recebem `302` com `Location` exatamente
  `/?abrir=minha-senha`.
- **Ficha pré-renderizada:**
  - os botões Devolver e Reabrir com a marcação da seção 6.1;
  - nenhum `href=".../devolver"` nem `href=".../reabrir"`.
- **Pré-renderização sem diálogo:** o Início pré-renderizado (inclusive com `?abrir=minha-senha`) e a ficha não trazem
  `dialog`.

## 13. Emendas às specs anteriores

Cada emenda leva a nota "(emenda de 2026-12-14, issue #15)". Os números de linha são os da `main` de hoje; a emenda da
#7 no topo da spec da migração desloca as linhas dela em duas.

### `2026-10-10-migracao-para-o-design-system-design.md`

- **Linhas 154 e 155 (rotas):**
  - "Devolver para correção | `/atividades/{id}/devolver`" passa a "Devolver para correção | modal na ficha;
    `/atividades/{id}/devolver` só redireciona para a ficha";
  - o mesmo para "Reabrir atividade".
- **Linha 194 (quadro Minha senha):** "Modal (`Layout/TrocaDeSenha.razor`) aberto pelos links 'Minha senha' e pelo
  avatar; `/minha-senha` só redireciona ao Início com o modal aberto".
- **Linha 242 (quadro Devolver):** "Modal sobre a ficha (`Atividades/MotivoComResponsaveis.razor`); o canvas ainda
  mostra a tela antiga".
- **Linha 270 (Reabrir):** "O modal de devolver, com título e botão 'Reabrir'".
- **Linha 625:** "Devolver e reabrir: o `form` fica no corpo do diálogo; os erros de motivo e de responsáveis aparecem
  juntos [...]".
- **Linhas 649 e 842:** acrescentar que o devolver e o reabrir deixaram de ser tela. A barra `aj-acoes--medio` e a
  barra "não fixa" do devolver não existem mais.
- **Linhas 432 e 471 (tarefa de segurança):** acrescentar que o botão de Minha senha passou a travar durante o envio,
  no modal. O login continua na tarefa.
- **Linha 789** ("a tarefa de segurança do login e de Minha senha (senha devolvida no HTML da resposta, campo de senha
  preenchido depois do erro, botões de envio sem trava)"): acrescentar que a parte de Minha senha foi resolvida na
  #15.
  - O botão trava durante o envio.
  - Depois de "A senha atual não confere.", o campo "Senha atual" volta vazio e recebe o foco. "Nova senha" e
    "Confirme a nova senha" ficam preenchidas, por decisão do usuário de 14/12.
  - Nas outras recusas, os campos ficam.
  - O login continua na tarefa.
- **A emenda da #7 no topo** ("As telas de motivo que já existem (devolver, reabrir) seguem como estão até serem
  mexidas."): acrescentar "Passaram a modal na issue #15, e Minha senha também".

### `2026-11-12-barra-de-acoes-como-rodape-design.md`

- **Linhas 41 a 43:** "Devolver e reabrir têm, no desktop, uma barra não fixa sob o painel e não mudam; as fichas e
  Minha senha só têm a barra fixa em tablet ou mobile" passa a "As fichas só têm a barra fixa em tablet ou mobile",
  com a nota "(devolver, reabrir e Minha senha viraram modal em 2026-12-14, issue #15)".

### `2026-10-08-portal-do-cliente-design.md`

- **Linhas 206 e 211:** "Minha senha" continua no menu do cliente e no avatar do trilho, mas abre um modal sobre a
  tela atual, e não uma página.

### `2026-12-14-situacoes-da-atividade-design.md` (#7)

- **No desvio "Telas novas de motivo", item "Sem aviso de ação que não vale mais":** acrescentar que o devolver e o
  reabrir (#15), como a edição de responsáveis (#10), mantêm a releitura ao abrir e esse aviso, de propósito.
  - As duas ações não mandam versão.
  - `ReabrirPartes` ignora em silêncio um responsável acrescentado depois da carga.
  - A ficha passa a ter os dois modos: os diálogos de situação abrem com o `_detalhe`, e os de responsáveis com
    releitura.
- **Se a versão integrada ainda disser** que os parâmetros `?de=` e `?produtor=` "seguem o padrão das telas de devolver
  e reabrir", a frase passa a citar o padrão dos endereços antigos (seção 8.1 desta spec).

### `2026-12-14-responsaveis-e-revisor-na-ficha-design.md` (#10)

- **Seção 7, "A atividade relida não permite mais a ação aberta":** acrescentar que o devolver e o reabrir (#15) usam o
  mesmo aviso de atenção ("Esta atividade não permite mais essa ação.") pelo mesmo caminho da ficha.
- **Seção 8 ("Como se trava"):** Devolver e Reabrir deixam de ser links. Passam a `<button>` com `disabled` pelo estado
  combinado, e saem da regra dos links sem `href` com `aria-disabled`.
- **Seção 12, emenda da linha 649 da migração:** "A barra `aj-acoes--medio` continua só no devolver e no reabrir" fica
  superada pela #15. Basta a emenda acima, na spec da migração.

## 14. Relação com outras issues

### 14.1 #7 (situações da atividade)

- **Dependência dura:** o `Dialogo` (seção 2) e o `docs/principios-da-aplicacao.md` vêm da #7. A #15 começa depois que
  a #7 estiver na `main`.
- **Mesmo arquivo:** `AtividadeFicha.razor`.
  - A #15 segue o molde da #7 para o diálogo aberto, a recusa, o fechar e o foco de volta (`QuemAbriu`,
    `_focoDeVolta`).
  - **Diferença deliberada:** a releitura antes de abrir, obrigatória em devolver e reabrir (seção 6.2), com a emenda
    ao desvio da #7 (seção 13).
- **Contrato pedido à #7** (seção 2.2): `cancel` e `close` no módulo, o voltar do aparelho fecha só o modal, a regra
  do `form` no corpo e a ordem do corpo.
  - Se a #7 entrar sem algum deles, ele vira tarefa-portão da #15 (tarefa 1 do plano).
  - O `DescritoPor` (seção 2.3) é combinado com a #7. Se ela não tiver, entra na #15.
- **`AtividadeDevolucaoInterativaTests`:** a #7 mexe em 7 linhas dele. A #15 o reescreve depois.

### 14.2 #10 (responsáveis e revisor na ficha)

- **Confirmado no branch `worktree-agent-a026bfab3ee163319`** (spec `358697b` e plano `4ca55ec`, só documentos por
  enquanto): `/atividades/{id}/responsaveis` deixa de ser tela.
  - `AtividadeResponsaveis.razor` fica só com o redirecionamento para a ficha (`OrigemDaAtividade.Ficha`,
    `replace: true`).
  - A rota mantém a proteção, e o arquivo continua em `Migradas`.
  - Saem os links `Rota("responsaveis")` da faixa e do "Mais ações".
  - A rota não é removida: vira redirecionamento. A #15 segue o mesmo molde.
- **Mesmos lugares:**
  - `FaixaDeAcoes` e `MaisAcoes` da ficha;
  - o estado combinado que trava as ações (seção 8 da #10);
  - o aviso "não permite mais";
  - os testes de origem de Produtores em `AtividadeFichaInterativaTests` (linhas 617 a 661);
  - a emenda da linha 649 da spec da migração.
- **Ordem:** a #15 entra depois da #10.

### 14.3 #11 (notificações de prazo)

O plano da #11 (branch `issue-11-notificacoes-de-prazo`, Task 6) mexe no `MainLayout.razor`:

- item "Notificações" no menu;
- selo no Início do trilho e da barra;
- `ContadorDeLembretes` assinado no `OnAfterRenderAsync`, no `AoNavegar` e no `DisposeAsync`;
- listas de destinos e comentário do topo.

A #15 mexe nos mesmos três métodos (o `?abrir=minha-senha`, o fechar ao mudar de caminho), no comentário do topo e nos
links "Minha senha" e "Minha conta". O conflito de merge é certo, mas pequeno.

- Quem entrar depois refaz o seu trecho sobre o do outro.
- No `AoNavegar`, os dois reagem à mudança de caminho já calculada em `_caminho`, e a ordem entre eles não importa.
- O item "Notificações" e o selo não tocam os links de senha.
- O `MainLayoutInterativoTests` ganha casos das duas.

### 14.4 Outras

- **#6 (calendário de atividades):** também põe `@onclick` em links do `MainLayout` ("Atividades"). O conflito é só
  textual, no mesmo arquivo: não há regra em comum.
- **#12 e #13 (quadros do Início):** o modal de senha pode abrir sobre o Início (`/?abrir=minha-senha`). O `Home.razor`
  não lê esse parâmetro e não precisa saber dele.
- **Redesenho de Produtores** (branch `produtores-redesenho`): pode mudar o voltar da ficha e o `OrigemDaAtividade`. O
  redirecionamento da seção 8.1 usa o `OrigemDaAtividade.Ficha` que existir na hora.

## 15. Verificação no navegador

No ambiente descartável, nas três larguras (1440, 834 e 390), e num celular de verdade para os itens de aparelho.

- **Diretoria revisora, atividade feita:**
  - Devolver pela faixa e pela barra do mobile abre o modal com os responsáveis marcados;
  - erro de motivo e de responsável juntos;
  - devolver mostra o aviso na ficha;
  - Esc fecha e devolve o foco ao Devolver;
  - no mobile, o modal ocupa a tela.
- **Atividade concluída:** Reabrir.
- **Concorrência:**
  - devolver em outra aba e tentar na primeira: a mensagem aparece no modal, com o texto mantido, e ao fechar a ficha
    mostra a situação nova;
  - acrescentar um responsável em outra aba e depois abrir o Devolver na primeira: ele aparece marcado.
- **Com a edição de responsáveis da #10 aberta:** Devolver e Reabrir travados.
- **Minha senha:**
  - pelo bloco do usuário (desktop), pelo avatar do trilho (tablet), pelo avatar do mobile e pelo menu do "Mais";
  - o foco volta a cada ponto;
  - o Esc no modal aberto pelo "Mais" não fecha o menu;
  - senha atual errada: só ela volta vazia, com o foco;
  - sucesso leva ao login com o aviso;
  - outra aba aberta perde o acesso na ação seguinte.
- **No aparelho:**
  - **teclado virtual:** com o teclado aberto no Motivo e nos campos de senha, o campo focado fica à vista e o rodapé é
    alcançável rolando o corpo;
  - **voltar do aparelho (Android) e voltar do navegador:** com o modal aberto, fecham só o modal, e a tela fica;
  - **gerenciador de senhas:** o do navegador e o do aparelho preenchem a "Senha atual" e oferecem salvar a nova
    depois do sucesso;
  - **queda e reconexão do circuito com o modal aberto:**
    - reconectando no mesmo circuito, o modal continua;
    - com circuito novo (recarga), a tela volta sem modal e sem as senhas;
    - nada fica travado na tela.
- **Cliente:** Minha senha pelo menu do portal e pelo avatar.
- **Endereços antigos:**
  - `/atividades/{id}/devolver?de=produtores&produtor={id}` leva à ficha com a origem, e o voltar do navegador não
    volta ao endereço antigo;
  - a Produção num favorito de devolver cai na ficha;
  - `/minha-senha` abre o Início com o modal, e F5 depois não reabre.

## 16. Decisões

### Do usuário, 14/12/2026

- **A.** O voltar do aparelho ou do navegador com o modal aberto fecha só o modal. Fica no `Dialogo` da #7. A #15 usa e
  testa no modal de senha do layout (seções 2.2 e 7.7).
- **B.** Depois de "A senha atual não confere.", só o campo "Senha atual" volta vazio e recebe o foco. Nova senha e
  confirmação ficam (seção 7.3 e emenda da linha 789).
- **C.** Um favorito antigo de devolver ou reabrir aberto pela Produção cai na ficha, com o "Visualizou" ou a tentativa
  negada na auditoria (seções 8.1 e 9).
- **D.** Desistir do devolver ou do reabrir sem gravar: aceita-se um "Visualizou" a menos (seção 9).

### Desta spec, para conferir

- A releitura obrigatória antes de abrir o devolver e o reabrir (6.2), com o aviso "não permite mais".
- A ajuda com o título da atividade no corpo, nas três visões, com `aria-describedby`.
- O sucesso vira aviso na ficha, e não recado com navegação.
- O modal de senha trava os botões durante o envio (7.5).
- `aria-haspopup="dialog"` só nos cinco links de Minha senha.
- O favorito de `/minha-senha` abre o modal sobre o Início, pelo `?abrir=minha-senha` de mão única, que vale só no
  Início e só com o valor exato.
- O modal aberto pelo menu do "Mais" deixa o menu aberto por baixo.
- Os arquivos das três páginas antigas ficam como redirecionamento, na lista `Migradas`, como na #10.
- O avatar "Minha conta" também abre o modal (3.1).
- Esc descarta sem perguntar (3.1).

## 17. O que fica para quem implementa

- Os nomes finais:
  - do enum de ação e dos campos de diálogo aberto e de recusa na ficha (seguindo a #7);
  - do parâmetro `DescritoPor`, combinado com a #7;
  - da constante do `?abrir=minha-senha` e de `AlterarMinhaSenha.SenhaAtualNaoConfere`.
- Como o foco termina na "Senha atual" depois da revelação do aviso. A ordem dos `OnAfterRenderAsync` do `Aviso` e do
  `TrocaDeSenha` decide: por exemplo, pedir o foco ao campo depois do desenho em que o aviso apareceu.
- Como a ficha mostra o aviso de atenção: resolvido pela `main`, `AvisarQueNaoPermiteMais()` (ajuste de 15/12, no
  topo).
