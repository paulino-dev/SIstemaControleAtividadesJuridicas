# Ações simples em modal: devolver, reabrir e minha senha

Issue #15. Data: 14/12/2026. Situação: spec para revisão; plano e código depois da revisão.

Depende da #7 (componente Diálogo) e da #10 (responsáveis no quadro da ficha). A implementação começa da `main` com as
duas já integradas (seção 14).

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
| Minha senha (`Pages/MinhaSenha.razor`) | `/minha-senha` | Modal sobre a tela atual, aberto pelos links "Minha senha" e pelo avatar "Minha conta", em todas as visões e para todos os perfis (confirmado pelo dono do produto em 14/12/2026) |

A tela de responsáveis (`/atividades/{id}/responsaveis`) sai na #10 (seção 14.2). Continuam como tela, por serem
cadastros amplos: atividade, cliente, processo, evento da agenda, usuário e solicitação do cliente.

### Critérios de sucesso

- Devolver, Reabrir e Minha senha abrem no Diálogo da #7, sem sair da tela atual e sem classe nova fora do artifact
  do design system.
- As regras do servidor, os casos de uso, o controle de concorrência e a auditoria das alterações não mudam. Os textos
  também não mudam, salvo os três ajustes da seção 3: "Cancelar" vira "Voltar", o recado vira aviso na ficha e "Não
  foi possível consultar a atividade." aparece também como aviso.
- O modal fecha com Esc, com "Voltar" e com o botão de fechar. O foco volta a quem o abriu. Um erro ou um conflito
  aparece dentro do modal, sem apagar o que foi digitado. No celular, o modal ocupa a tela.
- Os endereços antigos deixam de ser tela. Um favorito de devolver ou reabrir leva à ficha, e um favorito de
  `/minha-senha` leva ao Início com o modal aberto.
- As telas saem das travas e dos testes que as tratavam como tela. Os testes passam a cobrir os modais e os
  redirecionamentos.

### Fora do escopo

- Mudar as regras de devolver, reabrir ou trocar a senha, os casos de uso (`DevolverAtividade`, `ReabrirAtividade`,
  `AlterarMinhaSenha`) ou a `PoliticaDeSenha`.
- Mandar a versão da atividade no devolver e no reabrir. Hoje eles não mandam, e isso não muda.
- Abrir o modal de devolver ou reabrir por endereço. O favorito leva só à ficha.
- Outras telas candidatas a modal. Se surgirem, ficam para outra issue.
- A tarefa de segurança do login (seção 13 da spec da migração), salvo o que o modal de senha resolve de passagem
  (seção 7.5).
- Redesenhar no canvas os quadros `Devolver*` e `MinhaSenha*` (seção 10).

### Antiobjetivos

Mesmo que tudo funcione, a issue falha se:

- O modal abrir sobre dados velhos e mandar ao servidor responsáveis que a atividade já não tem.
- Fechar o modal de senha deixar a senha digitada na página ou na memória do circuito.
- Um favorito antigo cair em "Página não encontrada".
- O cliente do portal passar a montar uma página interna (a trava de `RotasDoCliente` afrouxar).
- O Esc do modal aberto pelo menu do "Mais" fechar também o menu.

## 2. O componente Diálogo da #7

Lido no worktree da #7 (branch `worktree-agent-a4a6be40c6765cf61`, commits `cc8d683` e `4114256`, mais o teste ainda
não commitado `DialogoInterativoTests.cs`). A #7 ainda está mexendo nele. Esta spec usa o contrato abaixo. Se ele mudar
até a integração, vale o da #7, desde que o comportamento das seções 6 e 7 continue valendo.

- **Componente:** `Components/Layout/Dialogo.razor`, com o módulo `Components/Layout/Dialogo.razor.js` (`abrir(elemento)`
  faz o `showModal()`).
- **Parâmetros:** `Id`, `Titulo`, `Aberto`, `Ocupado`, `AoFechar` (`EventCallback`), `ChildContent` (o corpo) e
  `Rodape` (os botões).
- **Marcação:** `<dialog class="aj-dialogo" id="{Id}" aria-modal="true" aria-labelledby="{Id}-titulo">` com
  `.aj-dialogo__cabeca` (o `h2.aj-dialogo__titulo` e o botão de fechar, `aria-label="Fechar"`), `.aj-dialogo__corpo` e
  `.aj-dialogo__rodape`.
- **Comportamento:**
  - Fechado, não desenha nada.
  - Esc e o botão de fechar pedem `AoFechar`. Com `Ocupado`, nada fecha e o botão de fechar fica desabilitado.
  - O resto da página fica inerte e o foco fica preso na caixa (o `showModal()`).
- **Princípio** (constituição, item 1):
  - o foco vai ao primeiro campo ao abrir;
  - Esc, "Voltar" e o botão de fechar fecham;
  - o foco volta ao botão que abriu;
  - erro e conflito aparecem dentro do modal, sem apagar o que foi digitado;
  - no celular o modal ocupa a tela, com os botões no rodapé.
- **CSS:** `aj-dialogo`, `aj-dialogo__cabeca`, `aj-dialogo__titulo`, `aj-dialogo__corpo` e `aj-dialogo__rodape`, já
  copiados do design system (versão `1797264106-c9b5`).
  - No mobile, o diálogo ocupa a tela, e o rodapé vira grade de duas colunas (um botão sozinho ocupa as duas).

Três pontos do contrato que esta spec precisa e que a #7 decide. Se a #7 não tiver resolvido algum deles quando esta
issue começar, ele entra na #15 (seção 14.1):

1. **Devolver o foco ao botão que abriu.** O componente faz isso quando o diálogo some, ou a tela que o abriu pede o
   foco depois (o molde do `QuemAbriu` da ficha).
2. **Foco no primeiro campo.** O primeiro campo é o Motivo ou a Senha atual.
3. **Formulário dentro do corpo.** Os quatro modais da #7 também têm formulário, então o problema é o mesmo. O `<form>`
   dentro do `aj-dialogo__corpo` precisa espaçar os campos. Hoje quem faz isso é `aj-painel` no form, que não serve
   dentro do diálogo. Se a solução da #7 for uma regra nova do design system, ela já estará no `componentes.css`.

## 3. Decisões

| Tema | Decisão |
|---|---|
| Onde mora o modal de devolver e reabrir | Na ficha da atividade. O conteúdo continua em `Components/Atividades/MotivoComResponsaveis.razor`, que deixa de ter carga própria, cabeçalho e barras por visão e passa a desenhar o `Dialogo` |
| Dados ao abrir | A ficha relê a atividade (`ObterAtividade`) antes de abrir. O modal recebe a atividade relida, como a tela recebia ao carregar |
| Onde mora o modal de senha | No `MainLayout`, o único lugar presente em todas as telas, fora das áreas que ficam inertes com o menu aberto. O conteúdo vai para um componente novo, `Components/Layout/TrocaDeSenha.razor` |
| Quem abre o modal de senha | Os cinco pontos de hoje (seção 7.1). Continuam links `<a href="/minha-senha">`, com `@onclick` e `@onclick:preventDefault` e com `aria-haspopup="dialog"` |
| Endereços antigos | Os três arquivos de página ficam só com a rota e o redirecionamento, que substitui a entrada no histórico (`replace: true`), no molde do `AtividadeResponsaveis.razor` da #10 |
| Favorito de devolver ou reabrir | Leva à ficha, com a origem de Produtores, se houver (`OrigemDaAtividade.Ficha`). Não abre o modal |
| Favorito de `/minha-senha` | Leva a `/?abrir=minha-senha`. O layout abre o modal sobre o Início e tira o parâmetro do endereço (seção 8.2) |
| Botão de saída | "Voltar", e não "Cancelar", como pede a issue e como nos modais da #7 |
| Sucesso de devolver e reabrir | O modal fecha, a ficha relê a atividade e mostra o aviso de sucesso com os textos de hoje ("Atividade devolvida para correção.", "Atividade reaberta."), no molde do `ExecutarAsync` da ficha. Não há mais navegação, então o `Recados` sai desse caminho |
| Recusa do servidor | A mensagem aparece dentro do modal, e o motivo e as marcas ficam. Ao fechar depois de uma recusa, a ficha relê a atividade |
| Trava durante o envio | Os campos e os botões ficam desabilitados, e o `Dialogo` recebe `Ocupado`. No modal de senha isso é novo: hoje o botão não trava (seção 7.5) |
| Esc com texto digitado | Fecha e descarta, sem perguntar, como diz a issue. O clique fora da caixa segue o que a #7 fizer; se ficar para cá, não fecha |

### Abordagens consideradas

1. **Componente de conteúdo na tela que abre e páginas antigas só com o redirecionamento (escolhida).**
   - Segue o princípio: o modal abre sobre a tela atual, sem recarregar nada.
   - Segue o molde que a #10 usou para `/responsaveis`.
   - Mantém as travas de rota (login e portal) sem mudança, porque a rota continua existindo e protegida como hoje.
2. **Rota antiga que desenha a ficha com o modal aberto.** O endereço ficaria compartilhável, e o voltar do navegador
   fecharia o modal. Mas seriam duas páginas para a mesma ficha, com o `FocoNoTitulo` e a carga correndo a cada abrir e
   fechar. A issue também diz que o favorito leva à ficha, e não ao modal. Descartada.
3. **Estado do modal na consulta da ficha** (`/atividades/{id}?acao=devolver`). Abrir o modal criaria uma entrada no
   histórico, o voltar do navegador passaria a fechar modal, e a ação poderia já não valer quando o endereço fosse
   reaberto. Descartada para a ficha.
   - Para a senha, um parâmetro de consulta é o único jeito de atravessar o redirecionamento HTTP: o favorito não tem
     tela de origem. Por isso existe só o `?abrir=minha-senha`, de mão única: o layout o consome e o apaga.
4. **Redirecionamento no servidor** (`MapGet` ou reescrita de URL), em vez da página Razor. Tiraria os três `.razor` da
   trava, mas mudaria o caminho de autorização e o bloqueio do cliente. Também se afastaria do que a #10 fez com
   `/responsaveis`. Descartada.
5. **Apagar as rotas.** O favorito cairia em "Página não encontrada", o que contraria a issue. Descartada.

## 4. Como funciona hoje (o que muda)

- **Devolver e reabrir.**
  - `AtividadeDevolver.razor` e `AtividadeReabrir.razor` só passam `Id`, `Reabrir`, `?de=` e `?produtor=` ao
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
  - Na recusa, mostra a mensagem do servidor (`MostrarErro`) com o texto digitado mantido. O botão não trava durante o
    envio.
- **`/minha-senha` e os perfis.**
  - Está aberta ao cliente em `RotasDoCliente.Abertas` e não é exclusiva do portal.
  - Os links estão no `MainLayout`: item do menu do cliente, link do bloco do usuário, avatar do trilho e avatar da
    barra superior padrão.
  - O `CabecalhoDePagina` tem mais um link, no avatar da barra superior do mobile.

## 5. Contrato entre a ficha e o modal de devolver e reabrir

O `MotivoComResponsaveis` passa a receber:

- a atividade relida (`AtividadeDetalhe`);
- qual das duas ações é (`Reabrir`);
- os retornos de sucesso (com o texto do aviso), de fechar (dizendo se houve recusa) e de acesso encerrado.

Os nomes finais ficam com quem implementa. Ele deixa de receber `Id`, `De` e `Produtor`, de injetar
`NavigationManager` e `Recados` e de chamar `ObterMeuAcesso`. Quem é da Diretoria a ficha já sabe, e o servidor
continua recusando quem não é.

## 6. Devolver e reabrir em modal

### 6.1 Os botões na ficha

- **Devolver.** `BotaoDevolver` ganha a visão, como `AcaoPrimaria`. O link vira
  `<button type="button" class="aj-botao aj-botao--secundario aj-botao--com-icone" id="devolver-{visao}">` (`faixa` ou
  `barra`), com o ícone `devolver` e o texto "Devolver", desabilitado com `_ocupado`.
- **Reabrir.** Em `AcaoPrimaria`, o link vira `<button type="button" class="aj-botao aj-botao--secundario"
  id="reabrir-{visao}">Reabrir</button>`, também desabilitado com `_ocupado`.
- Quem vê cada botão não muda: as ações que o servidor manda.
- Ordem e lugar também não mudam: faixa do desktop e do tablet, barra fixa do mobile.
- Os botões que abrem modal seguem a marcação que a #7 der aos seus. Se a #7 puser `aria-haspopup="dialog"` nos dela,
  estes também levam.

### 6.2 Abrir

Ao clicar:

1. Se a ficha está ocupada ou sem atividade, nada acontece. Senão, saem o recado, a mensagem do topo e a confirmação
   aberta (o mesmo que `Pedir` faz). A ficha fica ocupada.
2. A ficha relê a atividade (`ObterAtividade`):
   - **Acesso negado:** `EncerrarAcesso` ("Seu acesso foi encerrado. Entre novamente.").
   - **Não encontrada:** a ficha mostra "Atividade não encontrada.", como na `RecarregarAsync`.
   - **Falha:** aviso de erro no topo da ficha com a mensagem do servidor ou "Não foi possível consultar a atividade.".
     A ficha continua com os dados que tinha e o modal não abre.
   - **Sucesso:** a ficha passa a mostrar a atividade relida. Se a ação deixou de valer, aparece no topo da ficha o
     aviso de atenção de hoje, "Esta atividade não permite mais essa ação.", e o modal não abre (o botão já sumiu com a
     releitura). Se continua valendo, o modal abre com a atividade relida.
3. A ficha deixa de estar ocupada.

A releitura é a mesma consulta que a tela fazia ao carregar. Com ela, a auditoria de consulta continua igual (seção 9).

### 6.3 O modal

- **Diálogo:** `Id` "devolver" ou "reabrir"; `Titulo` "Devolver para correção" ou "Reabrir atividade".
- **Corpo, nesta ordem:**
  1. O título da atividade numa linha de ajuda (`<p class="aj-ajuda">`), nas três visões. Era o subtítulo do cabeçalho
     de detalhe, e no mobile já era essa ajuda.
  2. O aviso de erro do servidor, quando houver: `<Aviso @key="_versaoDoErro" Tipo="TipoDeAviso.Erro"
     Revelar="true">@_mensagem</Aviso>`, com o `MostrarErro` de hoje (trava `ErrosDeGravacaoTests`).
  3. O formulário (`EditForm`, `id="formulario-do-motivo"`):
     - "Motivo": `InputTextArea`, 4 linhas, `maxlength` `AtividadeHistoricoStatus.TamanhoMaximoMotivo`, `aj-campo`;
     - o conjunto "Responsáveis que voltam a ter a parte pendente": `fieldset.aj-conjunto`, uma `aj-opcao` por
       responsável, com `aria-invalid`, `aria-describedby` e `aj-rotulo--erro` no erro, como hoje.
- **Rodapé:**
  - "Voltar" (`aj-botao aj-botao--secundario`, `type="button"`), que pede para fechar;
  - o botão de envio (`aj-botao aj-botao--primario aj-botao--com-icone`, `type="submit"`, `form="formulario-do-motivo"`),
    com o ícone `devolver` e "Devolver" ou "Reabrir".
- **Valores ao abrir:** o motivo vazio e todos os responsáveis marcados, a cada abertura.

### 6.4 Validação e envio

Os campos, a ordem e as regras de hoje:

- **Erros na tela.** Os dois erros aparecem juntos, cada um no seu campo, e nada é enviado: "Informe o motivo." (o
  `Required` recusa também o motivo só com espaços) e "Marque ao menos um responsável.".
- **O que vai ao servidor.** O motivo vai aparado, e os responsáveis marcados vão na ordem da atividade. O caso de uso é
  `DevolverAtividade` ou `ReabrirAtividade`, sem versão.
- **Durante o envio** ficam desabilitados o Motivo, as caixas, "Voltar", o envio e o botão de fechar (`Ocupado`). Esc
  não fecha. Um segundo clique não envia de novo.
- **Acesso negado:** o modal fecha e a ficha faz `EncerrarAcesso`.
- **Qualquer outra recusa:** validação do domínio, "Atividade não encontrada." ou o conflito de concorrência
  (`AcessoAAtividade.Alterada`: "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.").
  - A mensagem aparece no aviso de erro do modal e recebe o foco, a cada tentativa.
  - O motivo e as marcas ficam como estão, e os botões voltam a funcionar.
  - A pessoa pode tentar de novo ou fechar.
  - Como não há versão no pedido, tentar de novo é seguro: o servidor relê a atividade.
- **Sucesso:**
  - os botões ficam travados até o modal sumir;
  - o modal fecha;
  - a ficha relê a atividade (`RecarregarAsync`) e mostra o aviso de sucesso no topo (`Avisar`, que se revela e leva
    o foco ao aviso): "Atividade devolvida para correção." ou "Atividade reaberta.";
  - se a releitura falhar, o aviso é o de hoje no `ExecutarAsync`: "Atividade devolvida para correção, mas não foi
    possível atualizar a ficha.";
  - não há navegação: o endereço da ficha, com `?de=produtores&produtor=`, fica como está.

### 6.5 Fechar

- Esc, "Voltar" e o botão de fechar fecham sem enviar. O que foi digitado se perde. Na próxima abertura, o motivo
  volta vazio e todos os responsáveis voltam marcados.
- O foco volta ao botão que abriu, na cópia à vista: `#devolver-faixa, #devolver-barra` ou
  `#reabrir-faixa, #reabrir-barra`. Se o botão não existe mais, o foco vai ao título da ficha.
- **Depois de uma recusa,** fechar faz a ficha reler a atividade (`RecarregarAsync`), para os botões acompanharem o
  servidor. Sem recusa, fechar não relê.

### 6.6 Celular

- O diálogo ocupa a tela, pelo CSS da #7.
- O rodapé tem "Voltar" e o envio lado a lado, nas duas colunas.
- A barra fixa da ficha fica por baixo e inerte.
- As três barras por visão do componente (`aj-so-desktop`, `aj-so-tablet` e `aj-so-mobile` com `aj-acoes--medio` e
  `aj-acoes--fixa`) saem: o rodapé do diálogo serve às três visões.

### 6.7 Produção e cliente

- **Produção:** não vê Devolver nem Reabrir, como hoje, então o modal não abre para ela. O servidor continua
  recusando com acesso negado.
- **Cliente:** não monta a ficha (`RotasDoCliente`), como hoje.

## 7. Minha senha em modal

### 7.1 Onde abre

São cinco pontos, que continuam `<a href="/minha-senha">`:

| Ponto | Arquivo | Visão |
|---|---|---|
| Item "Minha senha" do menu do portal | `MainLayout.razor` (era `NavLink`) | Menu lateral (desktop) e menu do "Mais" (tablet e mobile), só para o cliente |
| Link "Minha senha" do bloco do usuário, no pé do menu | `MainLayout.razor` (era `NavLink`) | Menu lateral e menu do "Mais", todos os perfis |
| Avatar "Minha conta" do trilho | `MainLayout.razor` | Tablet |
| Avatar "Minha conta" da barra superior padrão | `MainLayout.razor` | Mobile, telas sem cabeçalho próprio |
| Avatar "Minha conta" da barra superior da tela | `CabecalhoDePagina.razor` | Mobile |

- **A marcação de cada ponto:**
  - os dois `NavLink` viram `<a>` simples, com as mesmas classes (`aj-menu__item` no item do portal). O `@onclick:preventDefault`
    não vale em componente, e o destino não é mais página, então nunca fica "atual";
  - cada link ganha `@onclick` (abrir o modal), `@onclick:preventDefault` e `aria-haspopup="dialog"`;
  - o atributo novo vem depois dos que já existem, para não mudar o começo da marcação que os testes recortam;
  - o `href` fica, para o clique do meio, o "abrir em nova aba" e o clique antes de o circuito conectar. Esses caminhos
    passam pelo redirecionamento da seção 8.2 e também abrem o modal.
- **O avatar do `CabecalhoDePagina`** abre o modal pelo `ContextoDoLayout`, que ganha um terceiro membro:
  `EventCallback AbrirMinhaSenha`, ao lado de `AlternarMenu`.
- **Aberto pelo menu do "Mais"** (tablet e mobile):
  - o menu continua aberto por baixo, e o modal abre por cima;
  - ao fechar, o foco volta ao link, dentro do menu;
  - o `<dialog>` fica fora do `aside` do menu, então o Esc do modal não chega ao `@onkeydown` do menu e não o fecha;
  - o `<dialog>` também fica fora da `.aj-app__coluna` e das navegações, que recebem `inert` com o menu aberto: ele é o
    último filho de `.aj-app`, depois do véu. Um diálogo dentro de um ancestral `inert` também ficaria inerte.

### 7.2 O modal

- **Diálogo:** `Id` "minha-senha"; `Titulo` "Minha senha".
- **Corpo, nesta ordem:**
  1. `<p class="aj-ajuda">Depois de alterar, você entra de novo com a nova senha.</p>` (era o subtítulo da página);
  2. o aviso de erro (`<Aviso @key="_versaoDoErro" ...>` com `MostrarErro`, trava `ErrosDeGravacaoTests`);
  3. o formulário (`EditForm`, `id="formulario-da-senha"`), com três `RotuloDeCampo`:
     - "Senha atual": `type="password"`, `autocomplete="current-password"`;
     - "Nova senha": `type="password"`, `autocomplete="new-password"`;
     - "Confirme a nova senha": `type="password"`, `autocomplete="new-password"`.
- **Rodapé:** "Voltar" (secundário) e "Alterar senha" (primário, `type="submit"`, `form="formulario-da-senha"`).
- **Foco:** vai à "Senha atual" ao abrir.

### 7.3 Regras e mensagens (sem mudança)

- **Na tela**, por campo, como hoje:
  - "Informe a senha atual.";
  - "Informe a nova senha.";
  - "A confirmação não confere com a nova senha." (`Compare`).
- **No servidor** (`AlterarMinhaSenha`, sem mudança):
  - sem ator ou sem usuário: "Acesso negado.";
  - senha atual errada: "A senha atual não confere.";
  - `PoliticaDeSenha`: "A senha deve ter ao menos 8 caracteres." ou "A senha deve ter até 128 caracteres.";
  - no sucesso: `Usuario.DefinirSenha` grava o hash, renova a `VersaoDeSessao` e anota `EventosDeSeguranca.SenhaAlterada`.
- **As recusas do servidor**, inclusive "Acesso negado.", aparecem no aviso de erro do modal, como hoje na página. O
  aviso recebe o foco a cada tentativa, e os três campos ficam como foram digitados.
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

### 7.5 Envio, fechar e o que se apaga

- **Durante o envio,** os três campos, "Voltar", "Alterar senha" e o botão de fechar ficam desabilitados (`Ocupado`), e
  Esc não fecha.
  - Na página de hoje o botão não trava. Esta é a parte de Minha senha da tarefa de segurança da spec da migração
    ("os botões de envio do login e de Minha senha não se desabilitam durante o envio"), resolvida de passagem. O login
    continua na tarefa própria.
- **Fechar** (Esc, "Voltar" ou o botão de fechar) descarta o componente: o `TrocaDeSenha` só existe com o modal aberto.
  - As senhas digitadas não ficam no DOM nem no estado do layout.
  - A próxima abertura começa com os campos vazios e sem aviso.
- **O foco volta ao link ou avatar que abriu.** Se ele não está à vista, o foco vai ao título da tela.

### 7.6 Celular

- O diálogo ocupa a tela, com "Voltar" e "Alterar senha" no rodapé, lado a lado.
- O bloco `aj-so-mobile` com a ajuda e a barra fixa `aj-acoes--fixa` da página saem.

## 8. Endereços antigos

### 8.1 Devolver e reabrir

- `AtividadeDevolver.razor` e `AtividadeReabrir.razor` ficam só com:
  - a rota;
  - os parâmetros `Id`, `De` e `Produtor`;
  - em `OnInitialized`, `Navegacao.NavigateTo(OrigemDaAtividade.Ficha(Id, De, Produtor), replace: true)`.
  É o molde do `AtividadeResponsaveis.razor` da #10.
- **Com `BlazorDisableThrowNavigationException=true`:**
  - a navegação na pré-renderização não lança exceção; o .NET 10 responde com redirecionamento HTTP para a ficha;
  - dentro do circuito, a mesma chamada troca de tela e substitui a entrada do histórico.
  - Os arquivos não desenham marcação.
- **A proteção continua a de hoje**, porque a rota continua existindo:
  - quem não entrou vai ao login (`AutenticacaoWebTests`);
  - o cliente não monta a página e vê "Página não encontrada", sem consultar nada (`PortalDoClienteWebTests`).
- **O comentário de `OrigemDaAtividade`** deixa de citar devolver e reabrir como telas de ação.

### 8.2 Minha senha

- `MinhaSenha.razor` fica só com a rota e, em `OnInitialized`, `Navegacao.NavigateTo("/?abrir=minha-senha", replace:
  true)`.
- O nome do parâmetro e o valor ficam numa constante compartilhada com o layout. O lugar fica com quem implementa.
- **`RotasDoCliente` não muda.** `minha-senha` continua em `Abertas` e fora de `SoDoPortal`, para o cliente montar o
  redirecionamento. O `""` do Início já é aberto.
- **O layout abre o modal** quando o endereço tem `abrir=minha-senha`, em dois momentos:
  - no primeiro desenho interativo (`OnAfterRenderAsync` com `firstRender`; nunca na pré-renderização);
  - em `AoNavegar`, quando uma navegação dentro do circuito chega com o parâmetro.
- **Ao abrir,** o layout troca o endereço pelo mesmo sem o parâmetro, com `replace: true`.
  - Recarregar a página não reabre o modal, e o parâmetro não fica no histórico.
  - A troca é para a mesma página: o `FocoNoTitulo` não move o foco (o tipo da página é o mesmo), e o Início não é
    recriado.
- **Sem ator** (acesso encerrado) ou com a página não montada, o modal não abre.
- **Caminhos que passam por aqui:**
  - favorito;
  - nova aba;
  - clique antes de o circuito conectar;
  - `ReturnUrl=/minha-senha` depois do login (o `AutenticacaoWebTests.ReturnUrl_local_e_respeitado` continua valendo: o
    login devolve `/minha-senha`, e daí vem o redirecionamento).

## 9. Auditoria

As alterações e os eventos de segurança não mudam, porque os casos de uso e os pedidos enviados são os mesmos:

- **Devolver e reabrir:** a transição e o motivo no histórico da atividade (`AtividadeHistoricoStatus`), as partes que
  voltam a pendentes e os registros de alteração do `AuditoriaInterceptor`.
- **Senha:** `EventosDeSeguranca.SenhaAlterada` ("Usuario", id do usuário). A senha não entra em registro nenhum.
- **Acesso negado:** os mesmos caminhos registram `AcessoNegado` (`AcessoAAtividade.RegistrarNegadoAsync` no
  `ObterAtividade`).

A consulta da atividade (`ObterAtividade`, registro de acesso "Visualizou") muda num caso só:

| Caminho | Hoje | Com o modal |
|---|---|---|
| Abrir devolver ou reabrir | 1 (a tela carrega a atividade) | 1 (a ficha relê antes de abrir) |
| Gravar com sucesso | 1 (a ficha carrega de novo depois da navegação) | 1 (a ficha relê) |
| Desistir sem recusa | 1 (o "Cancelar" leva à ficha, que carrega) | 0 (o modal fecha e a ficha fica como está) |
| Desistir depois de uma recusa | 1 | 1 (a ficha relê ao fechar) |

A consulta a menos ao desistir é a primeira pergunta ao dono do produto (seção 16). A recomendação é aceitar. Reler a
ficha só para manter a contagem seria uma consulta inútil, e o registro de acesso continua dizendo que a pessoa viu a
atividade ao abrir o modal.

## 10. Design system

- **Nenhuma classe nova** fora do artifact (https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS). `tokens.css` e
  `componentes.css` não são editados à mão.
- **O que os modais usam:**
  - as classes do Diálogo, que a #7 copiou;
  - `aj-ajuda`, `aj-rotulo`, `aj-rotulo--erro`, `aj-campo`, `aj-campo-erro`, `aj-conjunto`, `aj-opcao`,
    `aj-opcao__caixa`;
  - `aj-botao` com `--primario`, `--secundario` e `--com-icone`;
  - as classes do `Aviso`.
- **Pré-requisito possível:** o espaçamento do `<form>` dentro do `aj-dialogo__corpo` (seção 2, item 3). Se a #7 não o
  tiver resolvido, a regra entra antes no artifact e depois é copiada. A tarefa que a usa espera.
- **O que fica sem uso nas telas:**
  - `aj-acoes--medio`, que só o devolver e o reabrir usavam desde a #10;
  - o `aj-painel--estreito`, se nenhuma outra tela o usar.
  Ficam no CSS: limpar é decisão do design system, fora desta issue.
- **O canvas** ainda mostra os quadros `Devolver*` e `MinhaSenha*` como telas, e o reabrir como "a tela de devolver",
  como a #10 deixou anotado para `Responsaveis*`. Redesenhá-los como modal é pendência do design system e não bloqueia
  a issue.

## 11. Arquivos

| Arquivo | Mudança |
|---|---|
| `Components/Atividades/MotivoComResponsaveis.razor` | Vira o conteúdo do modal (seções 5 e 6). Sai a carga, o cabeçalho de detalhe, o `CargaDoFormulario`, as barras por visão, a navegação e o `Recados` |
| `Components/Pages/AtividadeFicha.razor` | Botões Devolver e Reabrir; abrir com releitura; o estado do diálogo (junto do que a #7 criar para os dela); sucesso, recusa e foco de volta |
| `Components/Pages/AtividadeDevolver.razor`, `AtividadeReabrir.razor` | Só o redirecionamento (8.1) |
| `Components/Layout/TrocaDeSenha.razor` | **Novo:** o conteúdo do modal de senha (seção 7) |
| `Components/Pages/MinhaSenha.razor` | Só o redirecionamento (8.2) |
| `Components/Layout/MainLayout.razor` | Os quatro links, o modal no fim de `.aj-app`, o `?abrir=minha-senha`, o `ContextoDoLayout` com o callback novo e o comentário do topo |
| `Components/Layout/ContextoDoLayout.cs` | `EventCallback AbrirMinhaSenha` |
| `Components/Layout/CabecalhoDePagina.razor` | O avatar abre o modal pelo contexto |
| `Components/Atividades/OrigemDaAtividade.cs` | Só o comentário |
| `docs/principios-da-aplicacao.md` (da #7) | Se tiver lista de telas em modal, ganha devolver, reabrir e Minha senha. Nenhum princípio novo: princípio só o usuário declara |

## 12. Testes

Nesta rodada não se roda build nem teste. A lista abaixo é o que o plano precisa cobrir.

### 12.1 Testes existentes que quebram

| Arquivo | Casos | O que acontece |
|---|---|---|
| `AtividadeDevolucaoInterativaTests` | Os 12 | Reescritos para o modal (12.2). Saem as asserções de navegação e de recado, que viram aviso na ficha. `Producao_ve_acesso_negado_sem_consultar_a_atividade` sai, porque o componente não consulta mais o perfil (o servidor continua recusando, coberto nos testes de aplicação). `Sem_a_permissao_avisa...` passa para a abertura pela ficha |
| `AtividadeDevolucaoWebTests` | Os 5 (pré-renderização das telas) | Dão lugar aos testes de redirecionamento (12.3) |
| `MinhaSenhaInterativaTests` | `Senha_atual_recusada_leva_o_foco_ao_aviso_de_erro_a_cada_tentativa` | Passa a desenhar o `TrocaDeSenha`. O formulário deixa de ser `form.aj-painel` |
| `MinhaSenhaWebTests` | `Minha_senha_tem_o_painel_o_voltar_do_mobile_e_um_botao_por_visao` | Sai. No lugar, o redirecionamento e os links (12.3) |
| `AtividadeFichaInterativaTests` | `Vindo_de_produtores_os_links_de_acao_levam_a_origem_adiante`, `Vindo_de_produtores_o_reabrir_leva_a_origem_adiante`, `Fora_de_produtores_os_links_de_acao_vao_sem_query` | Saem `/devolver` e `/reabrir` dos links esperados. O de reabrir passa a conferir que a origem fica no endereço depois de reabrir. A #10 mexe nas mesmas listas (tira `/responsaveis`) |
| `AtividadeFichaWebTests` | `Caso_A_...` (linha 277) e `Caso_D_...` (linha 333) | O `<a href=".../devolver">` e o `<a href=".../reabrir">` viram os `<button>` da seção 6.1 |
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
- `RotasDoClienteTests` (em `TelasPurasTests.cs`): `minha-senha` continua permitida e não exclusiva.
- `AgendaWebTests` (linha 158) e `InicioWebTests` (linha 47).
- `SenhaTests`, `EventosDeSegurancaTests`, `ConsultaDeAuditoriaTests`, `PortalDoClienteTests` e os testes de domínio e
  de aplicação de devolver e reabrir: os casos de uso não mudam.

### 12.2 Testes novos (bUnit)

**Ficha: devolver e reabrir** (reescrita de `AtividadeDevolucaoInterativaTests`, desenhando a `AtividadeFicha`):

- **Botões:**
  - Devolver na faixa e na barra são `button` com `id` `devolver-faixa` e `devolver-barra`;
  - Reabrir também, com `reabrir-faixa` e `reabrir-barra`;
  - nenhum link `/devolver` ou `/reabrir` na ficha.
- **Abrir:**
  - manda um `ObterAtividade` a mais e abre o `dialog#devolver` com o título "Devolver para correção", a ajuda com o
    título da atividade relida, o motivo vazio e todos os responsáveis da atividade relida marcados;
  - com reabrir, o mesmo com "Reabrir atividade" e o botão "Reabrir";
  - releitura que tira a permissão: sem diálogo, aviso de atenção "Esta atividade não permite mais essa ação." e o
    botão some;
  - releitura que falha: aviso de erro, a ficha continua na tela, sem diálogo;
  - releitura não encontrada: "Atividade não encontrada.";
  - releitura com acesso negado: "Seu acesso foi encerrado. Entre novamente.".
- **Validação:** sem motivo, sem responsável e os dois juntos. Nada é enviado, e o `aria-invalid` e o
  `aria-describedby` do conjunto aparecem.
- **Envio:**
  - desmarcar um envia só o outro, com o motivo aparado e na ordem da atividade;
  - no sucesso, o diálogo some, a ficha relê, aparece o aviso de sucesso com o foco pedido a ele, e o endereço não muda
    (inclusive com `?de=produtores&produtor=`);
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
- **Acesso negado no envio:** o diálogo some e a ficha mostra o acesso encerrado.

**Layout: Minha senha** (em `MainLayoutInterativoTests`):

- **Abrir pelos cinco pontos.** Cada um abre o `dialog#minha-senha` sem navegar e leva `aria-haspopup="dialog"` e
  `href="/minha-senha"`:
  - o item do menu do cliente;
  - o link do bloco do usuário;
  - o avatar do trilho;
  - o avatar da barra superior padrão;
  - o avatar do `CabecalhoDePagina`, pelo contexto.
- **Fechar:** Esc, "Voltar" e o botão de fechar fecham, e o foco é pedido de volta a quem abriu.
- **Pelo menu do "Mais":**
  - o menu continua aberto;
  - o `dialog` não é descendente de um elemento com `inert`;
  - o Esc no diálogo não fecha o menu.
- **O parâmetro `?abrir=minha-senha`:**
  - no primeiro desenho interativo, abre o modal e troca o endereço pelo mesmo sem o parâmetro (`replace`);
  - sem o parâmetro, não abre;
  - uma navegação no circuito para um endereço com o parâmetro abre;
  - sem ator, não abre.
- **Descarte:** fechar e reabrir traz os campos vazios e sem aviso.

**`TrocaDeSenha`** (reescrita de `MinhaSenhaInterativaTests`):

- A senha atual recusada mostra o aviso e leva o foco a ele a cada tentativa (o teste de hoje, adaptado).
- As três mensagens de campo. Nada é enviado.
- A mensagem da política vinda do servidor aparece no aviso.
- No sucesso, `NavigateTo("/conta/entrar?aviso=senha-alterada")` com `forceLoad`, e os botões ficam travados.
- Durante o envio, os campos e os botões ficam desabilitados, e Esc não fecha.

### 12.3 Testes novos (aplicação de teste com banco)

- **Devolver e reabrir:**
  - Diretoria logada em `/atividades/{id}/devolver` e `/reabrir`: redirecionamento para `/atividades/{id}`;
  - com `?de=produtores&produtor={id}`, a origem segue;
  - com produtor que não é id, segue só `?de=produtores`.
- **Minha senha:** equipe e cliente logados em `/minha-senha` são redirecionados para `/?abrir=minha-senha`.
- **Ficha pré-renderizada:** os botões Devolver e Reabrir com a marcação da seção 6.1. Nenhum
  `href=".../devolver"` nem `href=".../reabrir"`.
- **Pré-renderização sem diálogo:** o Início pré-renderizado (inclusive com `?abrir=minha-senha`) e a ficha não trazem
  `dialog`.

## 13. Emendas às specs anteriores

Cada emenda leva a nota "(emenda de 2026-12-14, issue #15)". Os números de linha são os da `main` de hoje; a emenda da #7 no topo da spec da migração desloca as linhas dela em duas.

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
- **Linhas 432, 471 e 789 (tarefa de segurança):** acrescentar que o botão de Minha senha passou a travar durante o
  envio, no modal. O login continua na tarefa.
- **A emenda da #7 no topo** ("As telas de motivo que já existem (devolver, reabrir) seguem como estão até serem
  mexidas."): acrescentar "Passaram a modal na issue #15, e Minha senha também".

### `2026-11-12-barra-de-acoes-como-rodape-design.md`

- **Linhas 41 a 43:** "Devolver e reabrir têm, no desktop, uma barra não fixa sob o painel e não mudam; as fichas e
  Minha senha só têm a barra fixa em tablet ou mobile" passa a "As fichas só têm a barra fixa em tablet ou mobile",
  com a nota "(devolver, reabrir e Minha senha viraram modal em 2026-12-14, issue #15)".

### `2026-10-08-portal-do-cliente-design.md`

- **Linhas 206 e 211:** "Minha senha" continua no menu do cliente e no avatar do trilho, mas abre um modal sobre a
  tela atual, e não uma página.

### `2026-12-14-responsaveis-e-revisor-na-ficha-design.md` (#10)

- A emenda da linha 649 da migração, que diz "A barra `aj-acoes--medio` continua só no devolver e no reabrir", fica
  superada por esta issue. Basta a emenda acima, na spec da migração.

### `2026-12-14-situacoes-da-atividade-design.md` (#7)

- Se a versão integrada ainda disser que os parâmetros `?de=` e `?produtor=` "seguem o padrão das telas de devolver e
  reabrir", a frase passa a citar o padrão dos endereços antigos (seção 8.1).

## 14. Relação com outras issues

### 14.1 #7 (situações da atividade)

- **Dependência dura:** o `Dialogo` (seção 2) e o `docs/principios-da-aplicacao.md` vêm da #7. A #15 começa depois que
  a #7 estiver na `main`.
- **Mesmo arquivo:** `AtividadeFicha.razor`.
  - A #7 põe na ficha o estado e a abertura dos quatro modais dela.
  - A #15 usa o mesmo mecanismo para Devolver e Reabrir (o mesmo `enum` ou campo de diálogo aberto, a mesma forma de
    abrir com releitura e de devolver o foco).
  - Se a #7 tiver aberto os modais dela sem releitura, ou com a carga dentro do modal, a #15 segue a #7, por coerência
    da ficha. Os comportamentos das seções 6.2 a 6.5 continuam valendo.
- **Do contrato:** os três pontos da seção 2 (foco de volta, foco no primeiro campo e formulário no corpo) entram na
  #15 só se a #7 não os tiver resolvido.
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
  - os testes de origem de Produtores em `AtividadeFichaInterativaTests` (linhas 617 a 661);
  - a emenda da linha 649 da spec da migração.
- **Ordem:** a #15 entra depois da #10.

### 14.3 #11 (notificações de prazo)

O plano da #11 (branch `issue-11-notificacoes-de-prazo`, Task 6) mexe no `MainLayout.razor`:

- item "Notificações" no menu;
- selo no Início do trilho e da barra;
- `ContadorDeLembretes` assinado no `OnAfterRenderAsync`, no `AoNavegar` e no `DisposeAsync`;
- listas de destinos e comentário do topo.

A #15 mexe nos mesmos três métodos (o `?abrir=minha-senha`), no comentário do topo e nos links "Minha senha" e
"Minha conta". O conflito de merge é certo, mas pequeno.

- Quem entrar depois refaz o seu trecho sobre o do outro.
- O item "Notificações" e o selo não tocam os links de senha.
- O `MainLayoutInterativoTests` ganha casos das duas.
- Se a #11 também mexer no `ContextoDoLayout`, os membros se somam.

### 14.4 Outras

- **#6 (calendário de atividades):** também põe `@onclick` em links do `MainLayout` ("Atividades"). É o mesmo
  recurso. Conflito pequeno no mesmo arquivo.
- **#12 e #13 (quadros do Início):** o modal de senha pode abrir sobre o Início (`/?abrir=minha-senha`). O `Home.razor`
  não lê esse parâmetro e não precisa saber dele.
- **Redesenho de Produtores** (branch `produtores-redesenho`): pode mudar o voltar da ficha e o
  `OrigemDaAtividade`. O redirecionamento da seção 8.1 usa o `OrigemDaAtividade.Ficha` que existir na hora.

## 15. Verificação no navegador

No ambiente descartável, nas três larguras (1440, 834 e 390):

- **Diretoria revisora, atividade feita:**
  - Devolver pela faixa e pela barra do mobile abre o modal com os responsáveis marcados;
  - erro de motivo e de responsável juntos;
  - devolver mostra o aviso na ficha;
  - Esc fecha e devolve o foco ao Devolver;
  - no mobile, o modal ocupa a tela.
- **Atividade concluída:** Reabrir.
- **Concorrência:** devolver em outra aba e tentar na primeira. A mensagem aparece no modal, com o texto mantido, e ao
  fechar a ficha mostra a situação nova.
- **Minha senha:**
  - pelo bloco do usuário (desktop), pelo avatar do trilho (tablet), pelo avatar do mobile e pelo menu do "Mais";
  - o Esc no modal aberto pelo "Mais" não fecha o menu;
  - senha atual errada;
  - sucesso leva ao login com o aviso;
  - outra aba aberta perde o acesso na ação seguinte.
- **Cliente:** Minha senha pelo menu do portal e pelo avatar.
- **Endereços antigos:**
  - `/atividades/{id}/devolver?de=produtores&produtor={id}` leva à ficha com a origem, e o voltar do navegador não
    volta ao endereço antigo;
  - `/minha-senha` abre o Início com o modal, e F5 depois não reabre.

## 16. Decisões minhas, para conferir, e perguntas ao dono do produto

Tomadas nesta spec, para conferir:

- A ficha relê a atividade antes de abrir o modal, e o modal não tem carga própria (6.2).
- O título da atividade fica numa linha de ajuda no corpo do modal, nas três visões.
- O sucesso vira aviso na ficha (`Avisar`), e não recado com navegação.
- Fechar relê a ficha só depois de uma recusa.
- O modal de senha trava os botões durante o envio (7.5).
- `aria-haspopup="dialog"` nos cinco pontos de Minha senha.
- O favorito de `/minha-senha` abre o modal sobre o Início, pelo `?abrir=minha-senha` de mão única.
- O modal aberto pelo menu do "Mais" deixa o menu aberto por baixo.
- Os arquivos das três páginas antigas ficam como redirecionamento, na lista `Migradas`, como na #10.
- Nos dois modais, o texto digitado fica depois de um erro, inclusive as senhas, como hoje.

Pergunta ao dono do produto (não há fala de Jonas ou Raissa sobre esta issue; a origem é o princípio de 14/12 e o
critério da issue):

> "As regras de servidor, o controle de versão (conflito), os textos e a auditoria não mudam." (issue #15)

1. **Registro de consulta ao desistir do devolver ou do reabrir** (seção 9).
   - (a) Aceitar um "Visualizou" a menos quando a pessoa abre o modal e desiste sem gravar. As alterações, o histórico
     e os eventos de segurança ficam idênticos. **Recomendado.**
   - (b) Reler a ficha ao fechar, só para manter a mesma contagem de hoje.

## 17. O que fica para quem implementa

- Os nomes finais dos retornos do `MotivoComResponsaveis` e do `TrocaDeSenha`, e do campo de diálogo aberto na ficha
  (seguindo a #7).
- O lugar da constante do `?abrir=minha-senha`.
- Como o foco volta a quem abriu, se o `Dialogo` da #7 não fizer isso (seção 2).
- Como o `Avisar` da ficha mostra o aviso de atenção "Esta atividade não permite mais essa ação.", que hoje só tem
  sucesso e erro: um parâmetro de tipo, ou o mesmo caminho do recado.
