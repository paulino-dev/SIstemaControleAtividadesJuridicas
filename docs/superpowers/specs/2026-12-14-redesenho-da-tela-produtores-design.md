# Redesenho da tela Produtores — design

Data: 2026-12-14. Frente própria, branch `produtores-redesenho`. Quadros no canvas "Telas Araújo Advocacia"
(versão `1797256654-60d6`): `Produtores`, `ProdutoresTablet`, `ProdutoresMobile`, `Produtor`, `ProdutorTablet` e
`ProdutorMobile`. Design system "Araújo Advocacia" na versão `1797256544-7c45`.

## 1. Objetivo

O dono do produto, sobre a tela de hoje: "A tabela ficou muito ruim, quando dividida com esse outro componente de
Produtividade." No desktop, a lista de produtores e o painel "Produtividade — <produtor>" ficam lado a lado
(`aj-lado-a-lado--painel-largo`). A lista leva `flex:1 1 0` contra `1.5` do painel, e o `overflow-wrap:anywhere` de
`.aj-tabela__principal` deixa o nome encolher até uma letra por linha.

O redesenho separa as duas coisas:

- `/produtores` vira só a lista, em largura total.
- A produtividade de cada produtor ganha tela própria, `/produtores/{id}`.

Isso segue a convenção do projeto: ficha e formulário são telas com rota própria.

A regra de negócio não muda:

- A produtividade conta as atividades concluídas no mês em que a pessoa é responsável, separadas por complexidade.
- A tela é só da Diretoria.
- A consulta e a auditoria são as mesmas.

### Critérios de sucesso

- No desktop, a tabela de produtores ocupa a largura do conteúdo, e o nome nunca quebra letra a letra.
- A produtividade de um produtor abre em tela própria, com o nome no cabeçalho. A tela tem o Mês e o lugar das ações
  de exportar (#8) no cabeçalho do painel, nas três visões, sem transbordar no celular.
- Não há seletor de produtor. Para trocar de produtor, volta-se à lista.
- O endereço antigo `/produtores?produtor={id}` continua levando ao produtor.
- O voltar da ficha da atividade aberta pela produtividade leva à tela do produtor.

## 2. Abordagens consideradas

Três alternativas foram desenhadas no canvas, nas três visões. O usuário escolheu a **A**.

- **A — lista em largura total e produtividade em tela própria (escolhida).** É o padrão de ficha do projeto, e cada
  tela tem largura inteira para si. O custo é um clique de volta para trocar de produtor. O usuário descartou o
  seletor de produtor na tela do produtor.
- **B — lista em cima e painel embaixo, na mesma página.** É a primeira versão da spec de produtividade. A tabela fica
  larga, mas o painel cai abaixo da dobra, e a página mistura dois assuntos. Descartada.
- **C — painel em largura total, com a lista recolhida num seletor.** O painel ganha espaço, mas a lista deixa de ser
  tabela no desktop e some quem só quer ver os produtores. Descartada.

Os quadros da B e da C foram apagados do canvas. Os da A substituíram os antigos `Produtores*`, e o "Mapa das telas"
ganhou a linha "Produtividade do produtor".

## 3. Rotas

| Tela | Rota | Razor |
|---|---|---|
| Lista de produtores | `/produtores` | `Pages/Produtores.razor` (reescrita) |
| Produtividade do produtor | `/produtores/{id:guid}` | página nova; sugestão de nome: `Pages/ProdutorFicha.razor` |

- **Endereço antigo.** `/produtores?produtor={id}`, com um id válido, redireciona para `/produtores/{id}`, com
  `replace`, para o histórico não guardar o endereço antigo. Com um valor que não é id, a lista abre normalmente,
  como hoje. Decisão minha: favoritos e links antigos da Diretoria continuam funcionando, e o custo é uma linha.
- **Id que não é guid** (`/produtores/lixo`). Nenhuma rota casa e aparece a página não encontrada do sistema, como em
  `/clientes/lixo`.
- **Menu.** O item "Produtores" acende também em `/produtores/{id}`. O `MainLayout` já decide pelo primeiro trecho
  do endereço, então nada muda lá.
- **Mês.** Continua no estado da tela, fora do endereço. Ao voltar da ficha da atividade, o mês volta ao corrente,
  como hoje. Pôr o mês no endereço fica fora do escopo.
- **Ficha da atividade.** A ficha aberta pela produtividade continua recebendo `?de=produtores&produtor={id}`, sem
  mudança em `OrigemDaAtividade` nem nas telas de ação. Só o voltar da ficha muda:

| Origem | Voltar para | Texto do voltar |
|---|---|---|
| `de=produtores` com `produtor` válido | `/produtores/{id}` | "Produtividade" |
| `de=produtores` sem `produtor` válido | `/produtores` | "Produtores" |

  O rótulo do botão do mobile acompanha: "Voltar para Produtividade". Decisão minha: o voltar diz o nome da tela de
  onde se veio, e essa tela agora é a produtividade, não a lista.

## 4. Lista de produtores (`/produtores`)

Fonte dos dados: `ListarUsuarios`, filtrado ao tipo `Producao` e ordenado por nome, com os inativos, como hoje.

- **Desktop** (quadro `Produtores`):
  - `CabecalhoDePagina` com o título "Produtores" e o subtítulo "N produtores · M inativos", no formato do
    quadro: "5 produtores · 1 inativo". Sem inativos, só "N produtores". Usa `Contagem.De` nas duas partes.
  - Tabela `aj-tabela-caixa` > `aj-tabela` em largura total, com as colunas Nome, Perfil, OAB e Situação, e uma
    coluna de ação sem rótulo visível ("Ações" para leitor de tela).
  - O inativo leva `aj-tabela__linha--inativa`. A OAB vazia aparece como "—".
  - A ação de cada linha é o link "Acompanhar" (`aj-botao aj-botao--fantasma aj-botao--seta`, com a seta) para
    `/produtores/{id}`.
  - Abaixo da tabela, a linha `aj-ajuda`: "Produtividade: atividades concluídas no mês em que a pessoa é
    responsável, separadas por complexidade."
- **Tablet e mobile** (quadros `ProdutoresTablet` e `ProdutoresMobile`):
  - `aj-grade` de cartões; cada cartão é um link `aj-cartao` para `/produtores/{id}`.
  - O cartão traz:
    - `aj-cartao__titulo`: o nome;
    - `aj-cartao__meta`: "Perfil · OAB {número}" ou "Perfil · sem OAB";
    - `aj-cartao__rodape`: com `aj-cartao__nota` "Ver produtividade" e `aj-cartao__situacao` Ativo ou Inativo.
  - O inativo leva `aj-cartao--inativo`. A grade é a mesma de Usuários.
- **O que sai da lista:**
  - o `aj-lado-a-lado` e o `--painel-largo`;
  - o painel embutido;
  - a linha selecionada (`aj-tabela__linha--selecionada`) e a marca "Em acompanhamento";
  - o `SeletorDoProdutor` e o `NomeNoSeletor`;
  - o parâmetro `produtor`, que fica só para o redirecionamento.
- **Estados, como hoje:**
  - "Carregando…";
  - "Acesso negado." para quem não é da Diretoria;
  - erro com "Tentar de novo";
  - "Nenhum produtor.";
  - acesso encerrado no meio: "Seu acesso foi encerrado. Entre novamente.".

## 5. Produtividade do produtor (`/produtores/{id}`)

### Cabeçalho

`CabecalhoDeFicha`, como nas fichas de cliente e de processo:

| Parâmetro | Valor |
|---|---|
| `Titulo` | o nome do produtor |
| `Subtitulo` e `Resumo` | "{Perfil} · OAB {número} · Ativo", ou "{Perfil} · sem OAB · Inativo" |
| `TituloDaBarra` | "Produtor" |
| `VoltarPara` | `/produtores` |
| `Origem` | "Produtores" |

Sem `Acoes`. O resultado é o dos quadros:

- **Desktop e tablet:** o voltar "Produtores" e o painel de cabeçalho com o nome e a linha de contexto.
- **Mobile:** a barra de voltar "Produtor" e, no conteúdo, o resumo acima do nome.

### Dados

- A página confere `ObterMeuAcesso`. Sem Diretoria, mostra "Acesso negado.", como a lista.
- Depois chama `ListarUsuarios` e procura o id entre os de tipo `Producao`, como o `UsuarioFormulario` faz para o
  usuário que edita.
- Não há consulta nova na Application.

### Estados

- **Carregando:** "Carregando…".
- **Falha em `ListarUsuarios`:** o erro com "Tentar de novo", sob um `CabecalhoDeDetalhe` com o título "Produtor"
  e o voltar para Produtores.
- **Id que não é de um produtor** (inexistente, de Diretoria ou de cliente): "Produtor não encontrado.", sob o mesmo
  `CabecalhoDeDetalhe`. O painel não é montado, então não há consulta de produtividade nem `RegistroAcesso`.
- **Acesso encerrado** (pela lista ou pelo painel): "Seu acesso foi encerrado. Entre novamente.", como hoje.
- **Encontrado:** o cabeçalho e o painel.

### Painel de produtividade

O `PainelDeProdutividade` continua sendo o componente, com estas mudanças:

- **Título.** O `<h2>` passa a ser só "Produtividade", porque o nome já está no cabeçalho da página. O
  `RotulosDeProdutividade.Titulo(nome)` e o parâmetro `ProdutorNome` saem, com o teste
  `Titulo_do_painel_leva_o_nome_do_produtor`. Se a implementação preferir manter o parâmetro para outro uso, decide
  ela; o texto do `<h2>` é que muda.
- **Sem seletor de produtor.** O parâmetro `SeletorDoProdutor` sai, e com ele a linha de filtros
  `aj-tablet-mobile` de hoje (Produtor + Mês).
- **O painel** deixa de ser `aj-painel aj-painel--principal aj-lado-a-lado__painel` e fica `section` com
  `aj-painel` simples, como nos quadros do desktop e do tablet, porque o cabeçalho da página já é o painel
  principal. O quadro do mobile desenha `aj-painel--principal`; como a marcação do painel é uma só para as três
  visões, vale `aj-painel` também no mobile (decisão minha; a diferença no celular é só o fundo do painel, a
  conferir no navegador).
- **Cabeçalho do painel** (`aj-painel__cabecalho`): o `<h2>` e, à direita, um grupo de controles alinhado pelo
  centro, com a classe nova do design system (seção 6):

```html
<div class="aj-painel__cabecalho">
  <h2>Produtividade</h2>
  <div class="aj-painel__botoes aj-painel__botoes--centralizados">
    <!-- desktop e tablet: o Mês aqui -->
    <div class="aj-desktop-tablet"><label class="aj-campo-filtro"><span>Mês</span><select>…</select></label></div>
    <!-- #8: o grupo "Exportar relatório" entra aqui (seção 8) -->
  </div>
</div>
```

- **Mês por visão:**
  - **desktop e tablet:** no grupo do cabeçalho, ao lado das ações de exportar;
  - **mobile:** um `aj-campo-filtro` "Mês" próprio, em `aj-so-mobile`, logo acima do painel (quadro
    `ProdutorMobile`), porque o cabeçalho do painel no celular não comporta o Mês e as duas ações.

  São dois `select` ligados ao mesmo estado, como a página já faz para cada visão. Ids distintos; só um fica à vista
  em cada largura.
- **Fica como hoje:**
  - a lista de meses, do corrente até a primeira conclusão;
  - o contador de geração;
  - os quatro totais `aj-blocos`;
  - um bloco por complexidade, com tabela no desktop e `aj-linhas` no tablet e no mobile;
  - "Nenhuma atividade.";
  - o erro com "Tentar de novo";
  - o link para a ficha (`/atividades/{id}?de=produtores&produtor={ProdutorId}`).

O que muda na marcação dos quadros e não está aqui segue os quadros (regra de fidelidade da spec do design system).

## 6. Design system

- **Classe nova `aj-painel__botoes--centralizados`.** Já está publicada no artifact do design system, versão
  `1797256544-7c45`, ao fim do `components/bundle.css`, na seção "Produtores (redesenho de dez/2026)":

  ```css
  .aj-painel__botoes--centralizados{align-items:center}
  ```

  - **Uso:** vai junto de `aj-painel__botoes`, dentro de `aj-painel__cabecalho`, quando o grupo mistura um campo de
    filtro (mais alto) com botões.
  - **README:** o `components/Painel/README.md` do artifact registra o uso no item "Cabeçalho com controle".
  - **Por que não reaproveitar outra classe:** `aj-painel__botoes--faixa` também centraliza, mas põe borda e
    espaço em cima.
  - **Cópia no canvas:** a regra foi acrescentada também à cópia do design system instalada no canvas
    (`project/ds/araujods/components/bundle.css`).
  - **Registro `designSystems` do canvas:** não foi atualizado. O `copy_file` entre os dois artifacts respondeu
    404, e a cópia do canvas não está inteira em dia com o design system. Fica para a próxima sincronização, como
    manda a emenda de 2026-10-14.
- **`componentes.css`.** É cópia do `bundle.css` e não se edita à mão. O plano começa copiando o `bundle.css` da
  versão `1797256544-7c45` para `wwwroot/css/componentes.css`.
  - Antes de copiar, compara os dois. A diferença esperada é só o bloco de Produtores (o fim dos dois arquivos é
    igual até a seção da fase 9G).
  - Se aparecer outra diferença, é mudança de outra frente ainda não copiada para o código. Nesse caso, para e
    traz ao coordenador, em vez de levar a mudança alheia junto.
- **O que não muda:** `tokens.css`, `app.css` e as demais classes.
- **Trava:** a página nova entra em `TelasNoDesignSystemTests.Migradas`.
- **Ícone `baixar`.** Existe em `Components/Layout/Icone.razor` (linha 38, com a seta para baixo e a base), como o
  plano da #8 diz. A observação anterior desta frente, de que faltava, estava errada. Esta frente não usa o ícone; os
  quadros o desenham só para reservar o lugar da #8.

## 7. Testes

Em `ProdutoresWebTests` (integração, HTML renderizado), substituindo os testes do painel embutido:

**Lista:**

- `Diretor_ve_so_quem_e_de_producao_em_ordem_de_nome_com_os_inativos_marcados` é ajustado:
  - a tabela sem `aj-lado-a-lado`;
  - o subtítulo com os inativos;
  - o link "Acompanhar" para `/produtores/{id}`;
  - nos cartões do tablet e do mobile, o link para `/produtores/{id}`, com o `aj-cartao--inativo` do inativo.
- O endereço antigo `/produtores?produtor={id}`, com id válido, leva a `/produtores/{id}`. Com "lixo", a lista abre
  sem painel e sem `RegistroAcesso` de produtividade, como hoje.
- Continuam como estão:
  - `Producao_recebe_acesso_negado_e_nao_ve_a_lista`;
  - a falha da consulta com "Tentar de novo";
  - o menu só para a Diretoria;
  - o anônimo levado ao login.

**Tela do produtor:**

- O diretor vê o nome em `h1`, a linha "Perfil · OAB … · Situação" e o painel "Produtividade". No HTML:
  - a página não tem `aj-lado-a-lado` nem `Produtividade —`;
  - o grupo `aj-painel__botoes aj-painel__botoes--centralizados` traz o Mês no bloco `aj-desktop-tablet`;
  - o bloco `aj-so-mobile` traz o outro Mês.
- O "não encontrado": id inexistente, id do admin (Diretoria) e `Guid.Empty`. A tela mostra "Produtor não
  encontrado.", sem consulta de produtividade e sem `RegistroAcesso` (como o teste de hoje do produtor que não vale).
- A Produção recebe "Acesso negado.".
- O anônimo em `/produtores/{id}` é levado ao login.
- Abrir a tela grava o `RegistroAcesso` da produtividade, como o teste de hoje para o painel.

**Painel (`PainelAsync`):** os testes de totais, grupos e meses continuam, com o `ProdutorNome` tirado dos parâmetros.

**Ficha da atividade:**

- Em `AtividadeFichaWebTests` e `AtividadeFichaInterativaTests`, o voltar vindo de Produtores com produtor válido
  passa a ser `<a href="/produtores/{id}" class="aj-voltar">…Produtividade</a>`.
- Sem produtor válido, continua `/produtores` com "Produtores".

**Unitários:** `TelasNoDesignSystemTests` com a página nova.

Cliques não têm teste automatizado. A conferência é no navegador, nas três larguras, no ambiente descartável:

- a tabela em largura total;
- o cabeçalho do painel sem transbordar no celular;
- o Mês alinhado aos botões no desktop e no tablet.

## 8. Relação com a #8 (exportação da produtividade)

A #8 tem spec (`983cb66`) e plano (`d4771ea`, `bfbc95d`) no worktree `agent-ad103341d0c966c94`, sem código ainda.
Ela põe os links PDF e Excel no `aj-painel__cabecalho` do `PainelDeProdutividade` e monta o endereço com o
produtor e o mês.

**Ordem: o redesenho entra primeiro.** Ele muda a marcação do cabeçalho do painel e tira a linha de filtros, que a
#8 cita. Entrando antes, a #8 encaixa os links no desenho final de uma vez. O contrário obrigaria a mexer duas vezes
no cabeçalho e nos testes de `ProdutoresWebTests`. A seção 15 da spec da #8 já prevê esse ajuste.

**O que a #8 ajusta depois do redesenho:**

- **Spec, seção 11, "Onde fica":**
  - No desktop e no tablet, o grupo "Exportar relatório" entra **dentro** do `aj-painel__botoes
    aj-painel__botoes--centralizados` do cabeçalho do painel, depois do Mês. Fica um grupo dentro do outro, como no
    quadro `Produtor`.
  - No celular, o mesmo grupo entra nesse contêiner sozinho, porque o Mês do celular está acima do painel. Na
    prática é a mesma marcação: o Mês do contêiner é `aj-desktop-tablet`, e o grupo de exportar fica fora dele, à
    vista nas três visões.
- **Spec, seção 11, "Seletor de Mês":** passa a ser "desktop e tablet no cabeçalho do painel; celular num campo
  próprio acima do painel". Não há mais linha de filtros.
- **Spec, seção 11, "Só classes que já existem":** continua verdadeiro para a #8. A classe `--centralizados` vem do
  redesenho, já no `componentes.css`.
- **Plano, Tarefa 11:**
  - a marcação vai no contêiner centralizado, não logo depois do `<h2>`;
  - "o seletor de mês do desktop continua no cabeçalho" vira "o Mês do desktop e do tablet continua no contêiner";
  - os testes procuram o grupo dentro do contêiner.
- **Produtor:** o painel continua recebendo `ProdutorId`, agora vindo da rota da página. O endereço
  `/relatorios/produtividade/{id}?mes=…` não depende da rota da tela.
- **Título do relatório:** a #8 não pode depender de `RotulosDeProdutividade.Titulo(nome)`, que sai. O plano dela
  não o usa.
- **Os testes da #8** que usam `PainelAsync` passam sem o parâmetro `ProdutorNome`.

Se a #8 entrar primeiro, por decisão do coordenador, o redesenho absorve os links no contêiner, e as mesmas regras
valem ao contrário.

## 9. Emendas em outras specs

Ao final da implementação:

- **`2026-10-08-complexidade-e-produtividade-design.md`, seção 5:**
  - "Página de produtores" passa a descrever a lista em largura total, com o link "Acompanhar", ou o cartão
    "Ver produtividade", para `/produtores/{id}`;
  - "Painel de produtividade" passa a dizer que o painel fica na tela do produtor: título "Produtividade", nome no
    cabeçalho da página, Mês no cabeçalho do painel (no celular, acima dele), sem botão Fechar e sem seletor de
    produtor.
  - Emenda datada, como as demais.
- **`2026-10-10-migracao-para-o-design-system-design.md`:**
  - seção 5, Rotas: a linha "Produtividade do produtor | `/produtores/{id}`"; o item que fala de
    `/produtores?produtor={id}` passa a dizer que o endereço antigo redireciona;
  - seção 7.3: a linha de Produtores com a mudança principal nova;
  - os itens das linhas 614 e 802, sobre o voltar da ficha vindo de Produtores, com o destino `/produtores/{id}` e o
    texto "Produtividade";
  - uma emenda datada registrando a classe `aj-painel__botoes--centralizados` e a versão do design system em que
    entrou.
- **`2026-10-06-modelagem-dominio-design.md`, seção 8, subseção "Produtividade":** o último item ("A tela lista os
  produtores e abre a produtividade em um painel na própria página…") passa a "A tela lista os produtores, e a
  produtividade de cada um abre em tela própria…". A regra de negócio e a auditoria (seção 10) não mudam.

## 10. Fora do escopo

- O mês no endereço.
- O seletor de produtor na tela do produtor (descartado pelo usuário).
- Totais na lista de produtores.
- A exportação em si (#8).
- Qualquer mudança na consulta, na regra de produtividade ou na auditoria.

## 11. O que fica com quem implementa

- O nome do arquivo da página nova e do método que monta a linha de contexto.
- Como o redirecionamento do endereço antigo é feito, desde que o resultado seja `/produtores/{id}` sem entrada a
  mais no histórico.
- O `PageTitle` da página nova, seguindo as fichas.
