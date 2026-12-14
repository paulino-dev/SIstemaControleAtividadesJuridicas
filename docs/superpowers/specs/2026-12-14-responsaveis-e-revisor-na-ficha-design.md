# Responsáveis e revisor escolhidos na própria ficha da atividade — design

Data: 2026-12-14. Issue #10 (épico #5, "Melhorias de dezembro"). Origem: pedido do Jonas em 17/11/2026, item 6 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`, com o print `06-atividade-responsaveis.png`.

Tamanho: mudança média, só na camada Web. O domínio, os casos de uso e o banco não mudam.

## Por quê

> Aqui nessa tela de criar atividades, nos termos que ir para responsáveis para adicionar as pessoas que irão
> desenvolver as atividades. Acho que seria interessante tirar a "aba" do lado de editar e tonar o campo de baixo
> "responsivo" para quando houver um clique adicionar as pessoas responsáveis e o revisor da demanda

Hoje, para distribuir uma atividade, a Diretoria sai da ficha. Ela clica em "Responsáveis", na faixa ao lado de
"Editar", e vai a outra tela (`/atividades/{id}/responsaveis`). Lá marca as pessoas e escolhe o revisor, salva e volta
à ficha. A "tela de criar atividades" do pedido é a ficha que se abre logo depois de salvar a atividade nova (o print
mostra a ficha com a situação Criada). O cliente quer fazer a escolha no próprio quadro "Responsáveis" da ficha, sem
trocar de tela, e escolher também o revisor ali.

## Objetivos

- O quadro "Responsáveis" da ficha passa a ser editado no lugar. Ele mostra as pessoas para marcar, o direcionamento
  de cada uma, o revisor e os botões Salvar e Cancelar, tudo dentro do próprio quadro.
- Os botões "Responsáveis" e "Trocar revisor" saem da faixa de ações da ficha e do "Mais ações" do celular.
- Ao salvar uma atividade nova, a ficha abre com o quadro Responsáveis já aberto para escolher.
- O revisor aparece também no pé do quadro Responsáveis ("Revisor: Fulano"), além de continuar em Detalhes.

## Fora do escopo

- Escolher responsáveis no formulário "Nova atividade". A atividade continua nascendo Criada, sem responsáveis.
- Qualquer mudança nas regras de quem pode ser responsável ou revisor, e de quando a situação muda (seção "Regras que
  continuam valendo").
- Janela sobreposta (modal). O design system não tem esse componente, e o pedido é resolvido sem ele.
- Mudanças no design system (`tokens.css` e `componentes.css`). Esta mudança usa só classes `aj-` que já existem.

## Anti-objetivos

- Perder o que a Diretoria marcou por causa de um erro do servidor (conflito ou validação). A marcação fica na tela
  com a mensagem.
- Duas maneiras de fazer a mesma coisa. A tela antiga de responsáveis deixa de existir como tela.
- Um quadro que abre sem querer quando alguém só quer selecionar ou copiar um nome. Por isso a edição abre por um botão
  e não por um clique em qualquer lugar do quadro.

## Abordagens consideradas

- **Edição no próprio quadro (escolhida pelo dono do produto).** O quadro vira o formulário no mesmo lugar. Segue um
  padrão que a ficha já tem: o quadro Documentos abre o painel de envio logo abaixo dele, com Cancelar e Enviar no
  próprio painel. Não exige componente novo no design system.
- **Janela sobreposta.** O design system não tem modal; seria preciso desenhar o componente no artifact do design
  system antes. No celular a janela vira tela cheia de qualquer jeito.
- **Clique no quadro leva à tela de Responsáveis que já existe.** É o mais barato, mas continua trocando de tela, que é
  justamente o incômodo do cliente.

Como abrir a edição, também escolhido pelo dono do produto: um botão "Alterar" no cabeçalho do quadro e, com o quadro
vazio, um botão "Escolher responsáveis" no lugar de "Nenhum responsável." O quadro inteiro clicável foi descartado:
exigiria estilo novo no design system e abriria sem querer quando alguém seleciona um nome.

## Situações da atividade (com a #7)

A issue #7 será implementada antes desta ou junto com ela. Esta spec usa a nomenclatura e as regras dela:

- A situação **Direcionada** passa a se chamar **Em andamento** em todo o sistema. O valor do enum
  (`StatusAtividade.Direcionada`) continua o mesmo; muda só o rótulo.
- Entram as situações **Suspensa** e **Cancelada**. Só a Diretoria suspende ou cancela.
- Com a atividade Suspensa ou Cancelada, ninguém altera os responsáveis.
- Trocar o revisor continua permitido na Suspensa e é bloqueado na Cancelada.

A ficha não decide nada disso sozinha. Ela segue as ações que o servidor manda em `AcoesDaAtividade`:
`DefinirResponsaveis` (vem de `Atividade.PodeAlterarResponsaveis`) e `TrocarRevisor` (vem de
`Atividade.PodeTrocarRevisor`). Quem ajusta essas duas propriedades para Suspensa e Cancelada é a #7. Se a #7 entrar
depois desta, a ficha já fica certa quando ela entrar, sem mudança aqui.

## Regras que continuam valendo (domínio de hoje)

- Só a Diretoria inclui e remove responsáveis, edita direcionamentos e troca o revisor.
- Os responsáveis mudam com a atividade Criada, Em andamento, Para correção ou Reaberta. O revisor muda em qualquer
  situação, menos Concluída e Cancelada.
- Escolher a primeira pessoa numa atividade Criada a leva para **Em andamento** (no histórico, "Criada → Em andamento").
  Isso exige data de entrega e revisor.
- Depois de Em andamento, a lista não pode ficar vazia.
- Tirar o último responsável pendente, quando os que ficam já concluíram, faz a atividade avançar (Feita ou Corrigida),
  com o motivo "Responsável pendente removido."
- Usuário inativo não entra como responsável, mas quem já era continua até ser retirado. Usuário de cliente não entra.
- Revisor: quando há exatamente um responsável ativo de Diretoria, ele é o revisor e não pode ser outro. Com nenhum ou
  com dois ou mais, a Diretoria escolhe entre os usuários ativos de Diretoria.
- Conflito de versão: a gravação leva a versão da atividade que a tela estava mostrando; se ela mudou, o servidor
  recusa com "A atividade foi alterada por outra pessoa. Recarregue e tente novamente."

Os casos de uso usados são os de hoje, sem mudança de assinatura: `DefinirResponsaveisDaAtividade` (responsáveis com
direcionamento, revisor e versão) e `TrocarRevisorDaAtividade` (revisor e versão). A lista de pessoas vem de
`ListarUsuarios`.

## Como fica

### O quadro fechado (como se vê a ficha)

```
┌ Responsáveis ───────────────────────────── [Alterar] ┐
│ (BL) Beatriz Lins                 Pendente            │
│      Redigir a minuta com as condições da audiência.  │
│ (CP) Camila Prado                 Concluída em 09/10  │
│ ───────────────────────────────────────────────────── │
│ Revisor: Marina Couto                                 │
└───────────────────────────────────────────────────────┘
```

- Cabeçalho com `aj-painel__cabecalho`: o título "Responsáveis" e, à direita, o botão "Alterar" (`aj-botao
  aj-botao--secundario`, como o "Enviar documento" do quadro Documentos).
- O botão aparece quando `Acoes.DefinirResponsaveis` ou `Acoes.TrocarRevisor` é verdadeiro. Para a Produção, e para
  a Diretoria numa atividade Concluída ou Cancelada, o quadro fica só de leitura, sem botão.
- O nome acessível do botão diz o que ele abre: "Alterar responsáveis e revisor" quando os responsáveis podem mudar, e
  "Trocar revisor" quando só o revisor pode. O texto visível é "Alterar" nos dois casos.
- **Quadro vazio:** com `DefinirResponsaveis` e nenhum responsável, o "Nenhum responsável." do estado vazio ganha um
  botão "Escolher responsáveis" (`aj-botao aj-botao--secundario`). Nesse caso, o "Alterar" do cabeçalho não aparece,
  para não haver dois botões que fazem a mesma coisa. Sem `DefinirResponsaveis` (só troca de revisor), o vazio fica
  como hoje e o "Alterar" do cabeçalho abre a troca de revisor.
- **Pé do quadro:** uma linha "Revisor: Fulano" para todos que veem a ficha. Sem revisor definido, "Revisor: —", como
  em Detalhes. O revisor continua também em Detalhes (desktop) e em Dados (tablet e celular).
- A lista de responsáveis, a parte de cada um (pendente ou concluída) e os direcionamentos visíveis seguem como hoje.

### O quadro aberto, com os responsáveis (`DefinirResponsaveis`)

```
┌ Responsáveis ─────────────────────────────────────────┐
│ Marque quem é responsável e escreva o direcionamento    │
│ de cada um. Quem está desmarcado deixa de ser           │
│ responsável.                                            │
│ [x] Beatriz Lins (Produção)                             │
│     Direcionamento de Beatriz Lins [______________]     │
│ [ ] Camila Prado (Produção)                             │
│ [x] Marina Couto (Diretoria)                            │
│     Direcionamento de Marina Couto [______________]     │
│ [x] Otávio Brandão (inativo)                            │
│ Revisor [ Marina Couto         ▾]                       │
│                                [Cancelar] [Salvar]      │
└─────────────────────────────────────────────────────────┘
```

- O mesmo quadro (`section.aj-painel.aj-painel--ficha.aj-painel--responsaveis`) troca a lista pelo formulário. O
  título "Responsáveis" fica; o botão do cabeçalho some enquanto a edição está aberta.
- A ajuda do topo é a da tela antiga, em `aj-ajuda`.
- As opções são as da tela antiga (`AtividadeResponsaveis.Linhas`): os usuários ativos que não são de cliente, por
  nome, com o perfil entre parênteses, marcados se já são responsáveis; depois, os responsáveis de hoje que não
  entraram ("(inativo)" ou "(usuário indisponível)"), sempre marcados. Caixas com `aj-opcao`; o direcionamento de
  cada marcado logo abaixo, com `aj-rotulo aj-rotulo--recuado` e `textarea.aj-campo` de até
  `AtividadeResponsavel.TamanhoMaximoDirecionamento` caracteres. As chaves das opções e dos direcionamentos não podem
  coincidir (a tela antiga já trata disso).
- **Revisor** (`label.aj-rotulo` com `select.aj-campo`), depois da lista. Ele segue a regra do domínio enquanto se
  marca:
  - Com exatamente um responsável marcado que é diretor ativo, o seletor fica travado nessa pessoa, com a ajuda
    "O revisor é o único responsável da Diretoria." A gravação manda essa pessoa como revisor.
  - Com nenhum diretor marcado, ou com dois ou mais, o seletor fica livre. As opções são os usuários ativos de
    Diretoria, por nome. O seletor começa no revisor atual, se ele ainda é uma das opções; senão, em "Selecione…".
  - A opção "Manter / deduzir" da tela antiga deixa de existir: a escolha é sempre explícita.
  - Com alguém marcado e o seletor em "Selecione…", Salvar não chama o servidor e mostra no campo "Escolha o
    revisor." Com ninguém marcado (só possível na atividade Criada), o revisor pode ficar vazio.
- **Sem data de entrega** (atividade Criada sem data): no lugar da lista vem um aviso de atenção, "Para escolher os
  responsáveis, defina antes a data de entrega.", com o link "Editar" para `/atividades/{id}/editar` (com a origem de
  Produtores, se houver). Só o botão Cancelar fica. É o caso que o servidor recusaria com "Informe a data de entrega
  antes de direcionar a atividade."
- Barra no pé do quadro com `aj-painel__acoes`: "Cancelar" (`aj-botao--secundario`) e "Salvar responsáveis"
  (`aj-botao--primario aj-botao--com-icone`, com o ícone `confirmar`). No celular, o texto do botão é "Salvar". Não há
  barra fixa: os botões ficam dentro do quadro nas três visões.

### O quadro aberto, só com o revisor (`TrocarRevisor` sem `DefinirResponsaveis`)

Vale para as atividades Feita, Corrigida e, com a #7, Suspensa.

- A lista de responsáveis aparece como no quadro fechado, só de leitura.
- Abaixo dela vem o seletor "Revisor", que começa no revisor atual, se ele ainda é uma das opções; senão, em
  "Selecione…". Com exatamente um responsável que é diretor ativo, o seletor fica travado nele, com a mesma ajuda.
- Botões "Cancelar" e "Trocar revisor". Com "Selecione…", Trocar revisor mostra "Escolha o novo revisor." sem chamar o
  servidor (a mensagem da tela antiga).

### Salvar

- Responsáveis: `DefinirResponsaveisDaAtividade(Id, marcados, revisor, Versao)`. Vão exatamente as linhas marcadas;
  direcionamento em branco vai nulo e o preenchido vai aparado. O revisor vai nulo só quando o seletor está em
  "Selecione…" e ninguém está marcado.
- Só revisor: `TrocarRevisorDaAtividade(Id, revisor, Versao)`.
- A versão é a da atividade mostrada na ficha quando a edição abriu.
- Enquanto grava, os campos e os botões do quadro ficam desabilitados, e as ações da ficha que já respeitam o
  `_ocupado` também. Um clique duplo não grava duas vezes.
- **Sucesso:** a edição fecha, a ficha relê a atividade e mostra no topo "Responsáveis salvos." ou "Revisor alterado."
  (o aviso de sucesso que a ficha já usa). Se a releitura falhar, vale o padrão da ficha: "…, mas não foi possível
  atualizar a ficha."
- **Acesso negado:** encerra a tela, como as outras ações da ficha.
- **Não encontrada:** a ficha relê a atividade e mostra o que o servidor diz (como `AtividadeSumiuAsync`).
- **Conflito ou validação:** a mensagem do servidor aparece como aviso de erro dentro do quadro, acima do formulário,
  e o que foi marcado continua na tela. Para o conflito, a mensagem já orienta a recarregar.

### Abrir, cancelar e o resto da ficha

- Abrir a edição consulta `ListarUsuarios` naquele momento, não na carga da ficha. Enquanto consulta, o quadro mostra
  "Carregando…". Se a consulta falhar, o quadro mostra o erro com "Tentar de novo" (o `EstadoDaLista` da ficha) e o
  botão Cancelar. Acesso negado encerra a tela.
- O formulário começa sempre da atividade que a ficha está mostrando.
- Uma coisa aberta por vez. Abrir a edição fecha a confirmação que estiver aberta (concluir a parte, aprovar, excluir).
  Pedir uma dessas confirmações fecha a edição, descartando o que não foi salvo.
- Cancelar fecha a edição sem gravar e descarta o que foi marcado.
- Foco: ao abrir, o foco vai para o primeiro controle do formulário (a primeira caixa, ou o seletor no modo só revisor,
  ou o link Editar no aviso de data). Ao cancelar, o foco volta ao botão que abriu ("Alterar" ou "Escolher
  responsáveis"). A ficha já tem o `Foco.FocarPrimeiroVisivelAsync` para isso.
- Quando a ficha recarrega por outro motivo (outra ação, "Tentar de novo"), a edição fecha.

### Faixa de ações e "Mais ações"

- Saem da faixa (desktop e tablet) os botões "Responsáveis" e "Trocar revisor". Saem também do "Mais ações" do
  celular.
- `SoTrocaORevisor` deixa de existir. `TemAcaoDeCadastro` passa a considerar só Editar, Excluir e a solicitação de
  origem. A Diretoria sempre tem Editar, então a faixa continua aparecendo para ela.
- O comentário do `FaixaDeAcoes`, que lista a ordem dos botões, é atualizado.

### Um quadro só, em todas as visões

Hoje `PainelDeResponsaveis` é desenhado duas vezes: uma no invólucro do desktop e outra no do tablet e celular. Com
estado (o formulário aberto, as caixas marcadas), o quadro precisa aparecer **uma vez só**, como já acontece com
Comentários e Documentos ("Cada painel com estado aparece uma vez só").

A ordem visual de hoje se mantém:

- Desktop: Descrição, Responsáveis, Histórico, Comentários, Documentos.
- Tablet e celular, na aba Detalhes: a grade com Descrição e Dados, e depois Responsáveis.

Uma forma de chegar a isso: o contêiner da aba Detalhes (`ClasseDaAba("detalhes")`, `id="detalhes-da-atividade"`)
passa a ficar fora dos invólucros de visão. Dentro dele ficam a grade de Descrição e Dados (em `aj-tablet-mobile`) e o
quadro Responsáveis, uma vez. A Descrição do desktop fica antes dele, em `aj-so-desktop`, e o Histórico de cada visão
fica depois. Como `aj-aba-painel` é `display:contents` e só esconde no celular, o desktop não muda. A forma exata fica
a cargo de quem implementa, desde que a ordem e o `aria-controls` das abas continuem certos.

O quadro aberto pode virar um componente próprio em `Components/Atividades/` (por exemplo
`ResponsaveisDaAtividade.razor`), como `ComentariosDaAtividade` e `DocumentosDaAtividade`. Ele recebe a atividade e
avisa a ficha por callbacks quando grava, quando perde o acesso e quando a atividade some. Também fica a cargo de quem
implementa.

### Atividade nova abre a ficha com a escolha aberta

- Ao salvar uma atividade nova, a ficha que se abre já vem com o quadro Responsáveis aberto para escolher. Vale para a
  "Nova atividade" e para a criação a partir de uma solicitação (as duas passam por `AtividadeFormulario.GravarAsync`
  e navegam para a ficha). A edição de uma atividade existente não abre nada.
- O sinal vai uma vez só, pelo `Recados`: o formulário deixa o recado "Atividade salva." marcado para abrir a escolha,
  e a ficha o retira na primeira carga, como já faz com o recado. Recarregar a página (F5) não reabre a edição.
  Optei pelo recado em vez de um parâmetro na URL para que o F5 não reabra a edição.
- A edição só abre se a atividade carregada tiver `DefinirResponsaveis`. Na atividade nova da Diretoria, sempre tem.
- Se a atividade nova não tiver data de entrega, a edição abre no aviso "defina antes a data de entrega" (seção acima).
- O aviso "Atividade salva." aparece no topo, como hoje, junto com o quadro aberto.

### O endereço antigo

`/atividades/{id}/responsaveis` deixa de ser tela. O componente da rota passa a só redirecionar para a ficha
(`OrigemDaAtividade.Ficha`, com a origem de Produtores, se houver), substituindo a entrada no histórico do navegador.
A rota continua com a mesma proteção de hoje: quem não está logado vai ao login, e o usuário de cliente é barrado.
Os testes de rota em `AutenticacaoWebTests` e `PortalDoClienteWebTests` continuam valendo.

## Testes

São testes bUnit e Web em `tests/AtividadesJuridicas.IntegrationTests/`.

- `AtividadeFichaInterativaTests` e `AtividadeFichaWebTests`:
  - a faixa e o "Mais ações" sem "Responsáveis" e "Trocar revisor";
  - o botão "Alterar", com o nome acessível de cada modo, aparecendo só com uma das duas ações;
  - o "Escolher responsáveis" no quadro vazio;
  - a linha "Revisor:" no pé, para a Diretoria e para a Produção;
  - o quadro desenhado uma vez só.
- Casos da tela antiga que passam para a ficha (de `AtividadeResponsaveisInterativosTests`):
  - as opções e a ordem delas, os inativos e os indisponíveis;
  - o direcionamento enviado aparado ou nulo;
  - o revisor travado e o livre;
  - "Escolha o revisor." e "Escolha o novo revisor.";
  - o modo só revisor;
  - o conflito, com a marcação mantida;
  - o acesso negado;
  - o sucesso, com a ficha relida e o aviso.
- Casos novos:
  - abrir e cancelar, com o foco;
  - abrir a edição fecha uma confirmação aberta, e o contrário também vale;
  - a falha ao listar os usuários, com "Tentar de novo";
  - o aviso de data de entrega com o link Editar;
  - a atividade nova abre a ficha com a edição aberta, uma vez só, e a edição de uma existente não abre;
  - o endereço antigo redireciona para a ficha, com a origem de Produtores.
- `AtividadeResponsaveisWebTests` e `AtividadeResponsaveisInterativosTests` saem ou ficam só com o redirecionamento.

## Verificação no navegador

No ambiente descartável, com a Diretoria:

- criar uma atividade com data de entrega: a ficha abre com a escolha aberta; marcar duas pessoas, escolher o revisor
  e salvar. A situação passa a Em andamento e o pé mostra o revisor;
- criar uma atividade sem data: a ficha abre no aviso, com o link Editar;
- numa atividade Feita: "Alterar" troca só o revisor;
- numa atividade Concluída: o quadro fica sem botão;
- com a Produção: o quadro fica só de leitura, com o revisor no pé;
- conferir nas três larguras (1440, 834 e 390) a ordem dos quadros e a aba Detalhes do celular.

## Decisões de quem escreveu a spec (aceitas pelo dono do produto)

- Quem vê o botão e o modo só revisor seguem as ações que o servidor manda. Não há regra nova na Web.
- A rota antiga vira redirecionamento.
- O seletor do revisor segue a regra do domínio enquanto se marca, e não existe mais "Manter / deduzir".
- Sem data de entrega, a edição mostra o aviso com o link Editar.
- A lista de usuários só é consultada ao abrir a edição.
- Uma coisa aberta por vez.
- Salvar e Cancelar ficam dentro do quadro nas três visões.
- O backend não muda.

## O que fica para quem implementa

- A forma exata de desenhar o quadro uma vez só (seção "Um quadro só, em todas as visões").
- Se o quadro aberto vira componente próprio ou fica na ficha.
- Como o `Recado` carrega o pedido de abrir a escolha: um campo novo no `Recado` ou um sinal à parte no `Recados`.
