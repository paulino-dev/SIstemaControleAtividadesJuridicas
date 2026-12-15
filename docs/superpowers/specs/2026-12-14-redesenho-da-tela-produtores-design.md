# Redesenho da tela Produtores — design

Data: 2026-12-14. Frente própria, branch `produtores-redesenho`.

- **Quadros** no canvas "Telas Araújo Advocacia": `Produtores`, `ProdutoresTablet`, `ProdutoresMobile`,
  `Produtor`, `ProdutorTablet` e `ProdutorMobile`.
- **Classe nova** no artifact do design system "Araújo Advocacia" (seção 7).
- **Revisão.** A primeira versão foi "aprovada com ajustes". Esta versão traz:
  - as decisões do usuário de 14/12, marcadas **(usuário)**;
  - as do coordenador, marcadas **(coordenação)**;
  - os achados do revisor.

## 1. Objetivo

O dono do produto, sobre a tela de hoje: "A tabela ficou muito ruim, quando dividida com esse outro componente de
Produtividade." No desktop, a lista de produtores e o painel "Produtividade — <produtor>" ficam lado a lado
(`aj-lado-a-lado--painel-largo`). A lista leva `flex:1 1 0` contra `1.5` do painel, e o `overflow-wrap:anywhere` de
`.aj-tabela__principal` deixa o nome encolher até uma letra por linha.

O redesenho separa as duas coisas, seguindo a convenção do projeto de ficha com rota própria:

- `/produtores` vira só a lista, em largura total.
- A produtividade de cada produtor ganha tela própria, `/produtores/{id}`.

A regra de negócio não muda. A produtividade conta as atividades concluídas no mês em que a pessoa é responsável,
separadas por complexidade, e a tela é só da Diretoria.

### Critérios de sucesso

- No desktop, a tabela ocupa a largura do conteúdo, e o nome nunca quebra letra a letra.
- A produtividade abre em tela própria, com o nome no cabeçalho.
- O Mês e o lugar das ações de exportar (#8) ficam no cabeçalho do painel no desktop e no tablet, sem transbordar a
  1200 px com o menu aberto. No celular, o Mês fica acima do painel.
- Não há seletor de produtor. Para trocar de produtor, volta-se à lista.
- O mês escolhido fica no endereço (`?mes=AAAA-MM`). O voltar da ficha da atividade devolve à tela do produtor no
  mesmo mês.
- O endereço antigo `/produtores?produtor={id}` continua levando ao produtor.
- A tela do produtor faz uma única consulta: a da produtividade. Não lista os usuários.

## 2. Abordagens consideradas

Três alternativas foram desenhadas no canvas, nas três visões. O usuário escolheu a **A**.

- **A — lista em largura total e produtividade em tela própria (escolhida).**
  - É o padrão de ficha do projeto, e cada tela tem a largura inteira para si.
  - O custo é um clique de volta para trocar de produtor.
  - O usuário descartou o seletor de produtor na tela do produtor.
- **B — lista em cima e painel embaixo, na mesma página.**
  - Era a primeira versão da spec de produtividade.
  - O painel cai abaixo da dobra, e a página mistura dois assuntos. Descartada.
- **C — painel em largura total, com a lista recolhida num seletor.**
  - A lista deixa de ser tabela no desktop. Descartada.

Os quadros da B e da C foram apagados do canvas. Os da A substituíram os antigos `Produtores*`, e o "Mapa das telas"
ganhou a linha "Produtividade do produtor".

## 3. Rotas e endereço

| Tela | Rota | Razor |
|---|---|---|
| Lista de produtores | `/produtores` | `Pages/Produtores.razor` (reescrita) |
| Produtividade do produtor | `/produtores/{Id:guid}?mes=AAAA-MM` | página nova `Pages/ProdutorFicha.razor` |

### Mês no endereço (usuário)

- `mes` válido é `AAAA-MM`, lido por `RotulosDeProdutividade.TentarLer`, e não posterior ao mês corrente no fuso do
  escritório.
- Ausente, fora do formato ou no futuro: vale o mês corrente. O endereço não é reescrito.
- Um mês válido anterior à primeira conclusão do produtor é aceito, e mostra zeros. A lista de meses do seletor vai
  do corrente até o mais antigo entre a primeira conclusão e o mês do endereço, como o painel já faz hoje com o mês
  em exibição.
- Emenda de 2026-12-14 (revisão final): o mês do endereço tem piso em janeiro de 2000, o mesmo ano mínimo dos
  eventos. Antes dele vale o mês corrente, na tela do produtor e no `mes` que a ficha e as telas de ação levam
  adiante (`RotulosDeProdutividade.TentarLerDoEndereco`). Sem o piso, `?mes=0001-01` derrubava a tela, e meses
  muito antigos punham dezenas de milhares de opções no seletor.
- Trocar o Mês no seletor navega para `/produtores/{id}?mes=AAAA-MM` com `replace: true`, para o histórico não
  guardar um passo por mês. A página relê o endereço e refaz a consulta.
- Pelo `FocoNoTitulo`, a mesma página com outra consulta não refoca nem rola.

### Endereço antigo (coordenação)

`/produtores?produtor={x}`:

- Com `Guid.TryParse` válido, a lista redireciona para `/produtores/{x}` com `replace: true`. O redirecionamento
  vem **antes de qualquer consulta**, inclusive `ObterMeuAcesso`.
- Com `BlazorDisableThrowNavigationException=true` no projeto, `NavigateTo` não interrompe o método. Por isso vem
  um `return` logo depois, e uma marca impede que `OnParametersSet` ou o desenho façam consultas.
- Na pré-renderização, a resposta é 302 com `Location: /produtores/{x}`.
- Guid que não é de produtor: cai em "Produtor não encontrado." na tela nova.
- Texto que não é guid: a lista abre normalmente, sem consulta de produtividade.

### Outras rotas

- **Id que não é guid** (`/produtores/lixo`): nenhuma rota casa e aparece a página não encontrada do sistema.
- **Menu:** "Produtores" acende também em `/produtores/{id}`, porque o `MainLayout` decide pelo primeiro trecho do
  endereço. Nada muda lá.
- **Portal do cliente:** `RotasDoCliente` é lista de permissão. `/produtores/{id}` nasce fechada ao cliente, que vê
  a página não encontrada, sem consulta.

### Ficha da atividade e telas de ação (usuário)

O painel abre a ficha com `/atividades/{id}?de=produtores&produtor={produtorId}&mes=AAAA-MM`. O `mes` é o do mês em
exibição.

- **`OrigemDaAtividade.Consulta(de, produtor, mes)`:** leva o `&mes=` adiante só quando o produtor é um id válido e
  o `mes` está no formato `AAAA-MM`. Texto estranho é descartado, como hoje com o produtor.
- **O `mes` passa por todas as telas de ação:** a ficha, editar, responsáveis, devolver e reabrir
  (`AtividadeDevolver`, `AtividadeReabrir` e `MotivoComResponsaveis`). Cada uma ganha
  `[SupplyParameterFromQuery(Name = "mes")]`, ou o parâmetro repassado, ao lado do `produtor`.
- **O voltar da ficha:**

| Origem | Voltar para | Texto | Rótulo do mobile |
|---|---|---|---|
| `de=produtores`, produtor válido e `mes` válido | `/produtores/{id}?mes=AAAA-MM` | "Produtor" | "Voltar para Produtor" |
| `de=produtores`, produtor válido, sem `mes` válido | `/produtores/{id}` | "Produtor" | "Voltar para Produtor" |
| `de=produtores` sem produtor válido | `/produtores` | "Produtores" | "Voltar para Produtores" |

  O texto segue a regra do nome da tela de destino **(usuário)**: o título da barra do mobile da tela do produtor
  é "Produtor".
- **Exclusão:** continua voltando sempre a `/atividades` com o recado.

## 4. Lista de produtores (`/produtores`)

### Dados e cabeçalho

- **Fonte:** `ListarUsuarios`, filtrado ao tipo `Producao` e ordenado por nome, com os inativos, como hoje.
- **Cabeçalho:** `CabecalhoDePagina` com o título "Produtores".
- **Subtítulo:** `Contagem.ComInativos(total, inativos, "produtor", "produtores", "inativo", "inativos")`, por
  exemplo "5 produtores · 1 inativo". Sem inativos, só "5 produtores". O subtítulo não aparece nos estados.

### Desktop (quadro `Produtores`)

- Tabela `aj-tabela-caixa` > `aj-tabela` em largura total.
- Colunas: Nome, Perfil, OAB, Situação e a de ação, com "Ações" só para leitor de tela.
- O inativo leva `aj-tabela__linha--inativa`. A OAB vazia aparece como "—".
- A ação da linha é o link "Ver produtividade" **(usuário)**:
  - classes `aj-botao aj-botao--fantasma aj-botao--seta`, com o ícone `avancar`;
  - `aria-label="Ver produtividade de {nome}"`;
  - destino `/produtores/{id}`.

### Tablet e mobile (quadros `ProdutoresTablet` e `ProdutoresMobile`)

- `aj-grade` de cartões. Cada cartão é um link `aj-cartao` para `/produtores/{id}`, com
  `aria-label="Ver produtividade de {nome}"`.
- O cartão traz:
  - `aj-cartao__titulo`: o nome;
  - `aj-cartao__meta`: "Perfil · OAB {número}" ou "Perfil · sem OAB";
  - `aj-cartao__rodape`: com `aj-cartao__nota` "Ver produtividade" e `aj-cartao__situacao` Ativo ou Inativo.
- O inativo leva `aj-cartao--inativo`.

### Linha de ajuda

"Produtividade: atividades concluídas no mês em que a pessoa é responsável, separadas por complexidade."

- `aj-ajuda` dentro de `aj-desktop-tablet`, abaixo da lista, no desktop e no tablet.
- O celular fica sem ela, como no canvas **(coordenação)**.

### O que sai

- O `aj-lado-a-lado` e o `--painel-largo`.
- O painel embutido.
- A linha selecionada (`aj-tabela__linha--selecionada`) e a marca "Em acompanhamento".
- O `SeletorDoProdutor`, o `Escolher` e o `NomeNoSeletor`.
- O parâmetro `produtor`, que fica só para o redirecionamento.

### Estados

Como hoje:

- "Carregando…";
- "Acesso negado." para quem não é da Diretoria, sem pedir a lista (sem evento de acesso negado);
- erro com "Tentar de novo";
- "Nenhum produtor.".

## 5. Produtividade do produtor (`/produtores/{id}`)

### Uma consulta só (coordenação)

`ObterProdutividadeDoProdutor` passa a devolver também o que o cabeçalho precisa (seção 6). A página não chama
`ListarUsuarios`: não grava um `Listou` de usuários a mais e não carrega todos os usuários.

### Carga

`OnParametersSetAsync` calcula o mês do endereço e compara `(Id, mês)` com o par já carregado. Se mudou, carrega:

1. **`ObterMeuAcesso`**, uma vez por instância da página. Sem Diretoria, o estado vira `AcessoNegado` e a
   produtividade nem é pedida. A Produção não gera evento de acesso negado nem `RegistroAcesso`.
2. **`ObterProdutividadeDoProdutor(Id, intervalo do mês)`.**
   - Um contador de geração descarta a resposta de uma consulta mais velha.
   - Ao trocar o `Id` da rota (a mesma instância de página com outro produtor), o que estava carregado é esquecido
     antes da consulta, e o estado volta a `Carregando`.
   - O painel leva `@key="Id"`.

### Estados

O estado de carga usa `CargaDoFormulario` **(coordenação)**: carregando, "Acesso negado.", "Produtor não
encontrado." e falha com "Tentar de novo". Nesses estados, o cabeçalho é `CabecalhoDeDetalhe Titulo="Produtor"`,
com o voltar para `/produtores` ("Produtores").

| Resposta | Sem dados do produtor ainda | Com dados do mesmo produtor (troca de mês) |
|---|---|---|
| Sucesso | `Pronto`: cabeçalho de ficha e painel | o painel troca os números |
| `AcessoNegado` | "Acesso negado." | "Acesso negado.": a tela inteira dá lugar ao aviso |
| `NaoEncontrado` | "Produtor não encontrado." | "Produtor não encontrado." |
| outra falha | a falha com "Tentar de novo" (`CargaDoFormulario`) | o cabeçalho fica; o painel mostra o erro com "Tentar de novo" no lugar dos números |

- **Acesso encerrado no meio** (resposta `AcessoNegado` depois de ter mostrado dados): "Acesso negado.", a mesma
  frase das outras telas só da Diretoria **(coordenação)**. Nada do que estava aberto continua visível.
- **"Produtor não encontrado."** vale para id inexistente, id de Diretoria e id de usuário do portal (cliente). O
  executor não grava `RegistroAcesso` de resposta com falha. Não há `Visualizou` nesses casos.
- **`PageTitle`:** `@(_produtor?.Nome ?? "Produtor")`, em que `_produtor` são os dados do último sucesso.

### Cabeçalho, no estado `Pronto`

`CabecalhoDeFicha`, como nas fichas de cliente e de processo:

| Parâmetro | Valor |
|---|---|
| `Titulo` | o nome |
| `Subtitulo` e `Resumo` | "{Perfil} · OAB {número} · Ativo", ou "{Perfil} · sem OAB · Inativo" |
| `TituloDaBarra` | "Produtor" |
| `VoltarPara` | `/produtores` |
| `Origem` | "Produtores" |

Sem `Acoes`. É o desenho dos quadros:

- **Desktop e tablet:** o voltar e o painel de cabeçalho com o nome e a linha de contexto.
- **Mobile:** a barra de voltar "Produtor" e o resumo acima do nome.

### Painel de produtividade

O `PainelDeProdutividade` deixa de consultar: vira componente de apresentação, e a página faz a consulta.

**Parâmetros:**

- `ProdutorId`, para o link da ficha;
- `Produtividade`: o resultado, nulo enquanto carrega ou depois de falha;
- `Mes`: o mês em exibição;
- `Carregando`;
- `Erro`;
- `TentarDeNovo`;
- `AoEscolherMes` (`EventCallback<DateOnly>`).

Saem `ProdutorNome`, `SeletorDoProdutor` e `OnAcessoEncerrado`, porque a página trata o acesso negado. Sai também
`RotulosDeProdutividade.Titulo`, com o teste `Titulo_do_painel_leva_o_nome_do_produtor`.

**Seletor de meses:**

- A lista sai de `RotulosDeProdutividade.Lista(hoje, min(primeira conclusão, Mes))`.
- Só vale um mês que o seletor ofereceu.
- O seletor fica desabilitado durante a carga, como hoje.

**Marcação:**

```html
<!-- celular: o Mês acima do painel, emitido pelo próprio painel, sem style= -->
<div class="aj-so-mobile">
  <div class="aj-linha-filtros">
    <label class="aj-campo-filtro"><span>Mês</span><select class="aj-campo-filtro__controle">…</select></label>
  </div>
</div>

<section class="aj-painel">
  <div class="aj-painel__cabecalho">
    <h2>Produtividade</h2>
    <div class="aj-painel__botoes aj-painel__botoes--centralizados">
      <!-- desktop e tablet: o Mês aqui -->
      <div class="aj-desktop-tablet"><label class="aj-campo-filtro"><span>Mês</span><select …>…</select></label></div>
      <!-- #8: o grupo "Exportar relatório" entra aqui, fora do aj-desktop-tablet (seção 9) -->
    </div>
  </div>
  <!-- EstadoDaLista: totais em aj-blocos, um bloco por complexidade, tabela no desktop e aj-linhas no tablet/mobile -->
</section>
```

- **Dois `select`:** os dois Mês são `select` ligados ao mesmo estado, com ids distintos. Em cada largura só um fica
  à vista, e o outro está em `display:none`, fora da árvore de acessibilidade.
- **Título:** o `<h2>` passa a ser só "Produtividade", porque o nome está no cabeçalho da página.
- **`aj-painel` simples**, e não `aj-painel--principal`, nas três visões. A única diferença entre as duas é a sombra.
  O cabeçalho da página já é o painel principal, e o painel da produtividade fica abaixo dele sem sombra própria,
  como nos quadros. O quadro `ProdutorMobile` foi ajustado para `aj-painel`, e não fica divergência.
- **Fica como hoje:**
  - os totais `aj-blocos`;
  - os blocos por complexidade;
  - "Nenhuma atividade.";
  - o `EstadoDaLista` com o erro e o "Tentar de novo";
  - o detalhe das linhas.
- **O link de cada atividade:**
  `/atividades/{id}?de=produtores&produtor={ProdutorId}&mes={RotulosDeProdutividade.Chave(Mes)}`.

O que a marcação dos quadros trouxer e esta seção não disser segue os quadros, pela regra de fidelidade da spec do
design system.

## 6. Application: a consulta devolve o produtor (coordenação)

`ProdutividadeDoProdutor` ganha, depois de `ProdutorNome`, três campos: `PerfilNome` (string), `NumeroOab`
(string?) e `Ativo` (bool).

- O manipulador já carrega o `Usuario` e o `Perfil` para conferir que é produtor. Basta preenchê-los: não há leitura
  nova no banco.
- A regra, o acesso, a validação do período e a auditoria não mudam.
- **Pré-renderização:** abrir `/produtores/{id}` por endereço direto grava dois `Visualizou`. A página roda uma vez
  na pré-renderização e outra quando o circuito conecta. É comportamento conhecido, igual ao do painel de hoje e
  ao das outras telas pré-renderizadas, não defeito. Os testes não contam quantos registros há, só que há.

## 7. Design system

### A classe nova

```css
.aj-painel__botoes--centralizados{align-items:center}
```

- **Onde está:** publicada no artifact do design system, ao fim do `components/bundle.css`, na seção "Produtores
  (redesenho de dez/2026)".
- **Uso:** junto de `aj-painel__botoes`, dentro de `aj-painel__cabecalho`, quando o grupo mistura um campo de filtro
  (mais alto) com botões. O `components/Painel/README.md` do artifact registra o uso.
- **Por que não reaproveitar `aj-painel__botoes--faixa`:** ela também centraliza, mas põe borda e espaço em cima.
- **Cópia no canvas:** a regra também está na cópia do design system instalada no canvas
  (`project/ds/araujods/components/bundle.css`).

### `componentes.css` (coordenação)

É cópia do `bundle.css` e não se edita à mão. A implementação vem depois de #9 e #7 na `main` (seção 9).

1. Rebase sobre a `main`.
2. Comparação do `bundle.css` vivo no artifact naquela hora com o `wwwroot/css/componentes.css`, ignorando o fim de
   linha (CRLF × LF).
3. Se a única diferença for o bloco de Produtores, o `bundle.css` é copiado **inteiro** para o `componentes.css`.
   A versão do artifact usada fica registrada na emenda (seção 10).
4. Se houver diferença de outra frente, a implementação **para** e leva ao coordenador. Não copia mudança alheia.

### Resto do design system

- `tokens.css` e `app.css` não mudam.
- **Trava:** a página nova entra em `TelasNoDesignSystemTests.Migradas`.
- **Registro `designSystems` do canvas:** ainda leva uma versão antiga. O `copy_file` entre os dois artifacts
  respondeu 404, e a cópia do canvas não está inteira em dia. A atualização fica com dono e tarefa no plano: a última
  tarefa, com quem executa o plano.
- **Ícone `baixar`:** existe em `Components/Layout/Icone.razor` (linha 38), como o plano da #8 diz. A observação
  anterior desta frente, de que faltava, estava errada. Esta frente não usa o ícone; os quadros o desenham para
  reservar o lugar da #8.

## 8. Testes

### `ProdutoresWebTests`: lista

Testes que mudam:

- **`Diretor_ve_so_quem_e_de_producao_em_ordem_de_nome_com_os_inativos_marcados`:**
  - a tabela sem `aj-lado-a-lado`;
  - o subtítulo com os inativos;
  - "Ver produtividade" com o `aria-label` e o destino `/produtores/{id}`;
  - os cartões do tablet e do mobile, com o `aj-cartao--inativo` do inativo;
  - a linha de ajuda dentro de `aj-desktop-tablet`.
- **`Producao_recebe_acesso_negado_e_nao_ve_a_lista`:** procura "Ver produtividade", não mais "Acompanhar".
- **`Falha_na_consulta_dos_usuarios_mostra_o_erro_com_tentar_de_novo_e_nao_acesso_negado`:**
  - deixa de pôr `ProdutorNoEndereco`;
  - deixa de procurar `<select` e "Produtividade —";
  - o subtítulo depois do "Tentar de novo" é o do `ComInativos`.

Testes novos ou substituídos:

- **`Produtor_no_endereco_abre_o_painel_e_marca_a_linha`** sai. Entra o redirecionamento: GET
  `/produtores?produtor={_pedro}` sem seguir redirecionamento responde 302, com `Location` `/produtores/{_pedro}`.
- **O `Theory` `Produtor_que_nao_vale_no_endereco_nao_abre_painel_nem_consulta`** se divide:
  - `lixo` abre a lista sem consulta de produtividade;
  - o guid zero e o do admin são guids válidos: redirecionam (302). O "não encontrado" é conferido na tela nova.

Continuam como estão: o menu só para a Diretoria e o anônimo levado ao login.

### `ProdutoresWebTests`: tela do produtor

- **Diretor:**
  - o nome em `h1`, a linha "Perfil · OAB … · Ativo" e o `PageTitle` com o nome;
  - o `<h2>Produtividade</h2>`, sem `aj-lado-a-lado` nem "Produtividade —";
  - o grupo `aj-painel__botoes aj-painel__botoes--centralizados` com o Mês dentro de `aj-desktop-tablet`;
  - o outro Mês em `aj-so-mobile` > `aj-linha-filtros`;
  - nenhum atributo `style=`.
- **Produtor inativo:** abre normalmente, com "Inativo" na linha de contexto.
- **Não encontrado** (id inexistente, `Guid.Empty`, o admin e um usuário do portal): "Produtor não encontrado.", com
  o voltar para Produtores. Nenhum `RegistroAcesso` com `TipoRecurso == "Produtividade"`, filtrando por recurso
  porque a página grava outros.
- **Produção:** "Acesso negado.", sem evento `AcessoNegado` e sem `RegistroAcesso` de produtividade.
- **Anônimo** em `/produtores/{id}`: levado ao login.
- **Auditoria:** abrir a tela grava ao menos um `Visualizou` de `Produtividade` com o produtor em `RecursoId`.
- **Mês no endereço:**
  - `?mes=` de três meses atrás mostra a atividade daquele mês, e o seletor o traz selecionado;
  - `?mes=lixo` e um mês futuro mostram o corrente;
  - o link "Abrir" leva `&mes=` do mês em exibição.
- **Os três testes de meses do painel** passam a ler os blocos `aj-desktop-tablet` e `aj-so-mobile`, em vez de
  `aj-so-desktop` e `aj-tablet-mobile`:
  - `Painel_de_quem_nunca_concluiu_mostra_zeros_e_so_o_mes_corrente`;
  - `Painel_oferece_os_meses_desde_a_primeira_conclusao`;
  - o de abrir no mês corrente.
- **O painel** é desenhado pela página (HTTP), ou isolado com um `Produtividade` dado. `PainelAsync` muda de
  assinatura.
- **`Painel_de_quem_nao_e_produtor_mostra_o_erro_no_lugar_dos_numeros`** vira o caso de página "não encontrado"
  acima.
- **Falha na troca de mês**, com `DespachanteCombinado`: o cabeçalho fica e o painel mostra o erro com "Tentar de
  novo".
- **`RotulosDeProdutividade`:** sai o teste do `Titulo`.

### Application e integração

- `ObterProdutividadeDoProdutor` devolve `PerfilNome`, `NumeroOab` e `Ativo`, para um produtor ativo com OAB e um
  inativo sem OAB.

### Ficha da atividade e telas de ação

- **`AtividadeFichaWebTests.Vinda_de_produtores_volta_ao_painel_do_produtor`:**
  - com produtor e mês: `<a href="/produtores/{id}?mes=AAAA-MM" class="aj-voltar">…Produtor</a>` e
    `aria-label="Voltar para Produtor"`;
  - com produtor e sem mês: `/produtores/{id}`;
  - sem produtor válido: `/produtores` com "Produtores";
  - no caso `naoEncontrada`: o voltar para `/produtores/{id}?mes=…`.
- **`AtividadeFichaInterativaTests`:** o `Excluir_vindo_de_produtores…` muda o voltar esperado, e os links de ação
  levam `&mes=` adiante. Novo caso: `mes` estranho é descartado.
- **Formulário, responsáveis, devolver e reabrir:** os testes da origem (`AtividadeFormularioInterativoTests`,
  `AtividadeResponsaveisInterativosTests`, `AtividadeDevolucaoInterativaTests`) passam a levar `&mes=` e a
  esperá-lo de volta na ficha.

### Travas de rota nova

- `PortalDoClienteWebTests.Cliente_em_pagina_interna_ve_nao_encontrada_e_nenhum_dado`: `/produtores/{guid}`.
- `TelasPurasTests` (`RotasDoClienteTests.Paginas_internas_e_desconhecidas_nao_sao_permitidas`):
  `produtores/{guid}`.
- `LayoutWebTests.Toda_tela_da_equipe_abre_o_conteudo_com_um_bloco_do_design_system`: `/produtores/{id}`, com um
  produtor que existe.

### Unitários

`TelasNoDesignSystemTests` com a página nova.

### Conferência no navegador

Cliques não têm teste automatizado. A conferência é no ambiente descartável, nas três larguras:

- a tabela em largura total;
- o cabeçalho do painel a **1200 px com o menu aberto**, a largura mais apertada do desktop: o Mês e os espaços da
  #8 não transbordam;
- o Mês alinhado no tablet;
- o Mês acima do painel no celular;
- a troca de mês mudando o endereço;
- o voltar da ficha no mesmo mês;
- o redirecionamento do endereço antigo.

## 9. Ordem de entrada e relação com a #8 (coordenação)

**Ordem:** #9 → #7 → redesenho → #8. O redesenho faz rebase depois de #7 e #9 estarem na `main` e copia o
`bundle.css` pela regra da seção 7.

A #8 tem spec (`983cb66`) e plano (`d4771ea`, `bfbc95d`) no worktree `agent-ad103341d0c966c94`, sem código ainda.
Entrando depois do redesenho, ela ajusta seis pontos:

**(a) Onde ficam os links.** Na spec da #8, seção 11, e no plano, Tarefa 11:

- O grupo `aj-painel__botoes` `role="group"` "Exportar relatório" entra **dentro** do contêiner
  `aj-painel__botoes aj-painel__botoes--centralizados` do cabeçalho do painel, depois do Mês.
- Fica fora do `aj-desktop-tablet`, à vista nas três visões. No celular, aparece sozinho no contêiner.
- Não fica "logo depois do `<h2>`".

**(b) Seletor de Mês.** O texto "desktop no cabeçalho, tablet e celular na linha de filtros, como hoje" vira
"desktop e tablet no cabeçalho do painel; celular num campo próprio acima do painel, emitido pelo painel". Não há
mais linha de filtros com o produtor.

**(c) O mês do link.** O `mes=` do endereço de exportação é o `Mes` em exibição. Ele vem do endereço da página
(`?mes=`) já validado, e é escrito pelo mesmo `RotulosDeProdutividade.Chave`.

- Os links aparecem só quando o painel tem `Produtividade` não nula e não está carregando.
- Isso é a mesma condição da spec da #8, agora lida dos parâmetros do painel.

**(d) O painel não consulta mais.**

- `PainelDeProdutividade` recebe `Produtividade`, `Mes` e `Carregando` da página.
- Os testes da #8 (`Painel_com_numeros_oferece_pdf_e_excel_do_mes_exibido` e
  `Painel_com_falha_na_consulta_nao_oferece_exportar`) desenham o painel com esses parâmetros, ou a página por
  HTTP.
- O `DespachanteCombinado` do teste de falha responde a `ObterMeuAcesso` e a `ObterProdutividadeDoProdutor`.
- `ProdutorNome` e `OnAcessoEncerrado` não existem mais.

**(e) `ProdutividadeDoProdutor` tem três campos a mais** (`PerfilNome`, `NumeroOab`, `Ativo`, seção 6).

- O `MontadorDoRelatorioDeProdutividade` e os testes dele constroem o record com os campos novos.
- A extração da #8 (acesso e produtor num ponto único, spec seção 7.1) parte do manipulador já alterado.
- O cabeçalho do relatório pode usar perfil e OAB sem consulta nova, se a #8 quiser. Fica com ela.

**(f) Textos e emendas.**

- `RotulosDeProdutividade.Titulo` não existe mais. O `EnderecoDeExportacao` da #8 entra no mesmo arquivo.
- A seção 15 da spec da #8 ("Redesenho da tela Produtores… provavelmente") passa a citar esta spec como já na
  `main`.
- As emendas da #8 às specs de produtividade e de modelagem (seção 14 dela) partem do texto já emendado pelo
  redesenho (seção 10 desta).

Se o coordenador inverter a ordem, o redesenho absorve os links no contêiner, e as mesmas regras valem ao contrário.

## 10. Emendas em outras specs

Ao final da implementação, todas datadas.

### `2026-10-08-complexidade-e-produtividade-design.md`

- **Seção 4, "Consulta":** a resposta traz também o perfil, a OAB e a situação do produtor.
- **Seção 5, "Página de produtores":** a lista em largura total, com "Ver produtividade" para `/produtores/{id}`.
- **Seção 5, "Painel de produtividade":** o painel fica na tela do produtor:
  - título "Produtividade", com o nome no cabeçalho da página;
  - Mês no cabeçalho do painel, ou acima dele no celular, e no endereço (`?mes=`);
  - sem botão Fechar e sem seletor de produtor;
  - "Abrir" leva à ficha com `de`, `produtor` e `mes`.
- **Seção 6, Auditoria:** a nota da pré-renderização (dois `Visualizou` ao abrir por endereço direto). A tela do
  produtor não lista usuários.

### `2026-10-10-migracao-para-o-design-system-design.md`

- **Seção 5, Rotas:**
  - a linha "Produtividade do produtor | `/produtores/{id}`";
  - o item "Produtores guarda o produtor escolhido (`/produtores?produtor={id}`)" passa a "a tela do produtor
    guarda o mês (`/produtores/{id}?mes=AAAA-MM`); o endereço antigo redireciona".
- **Seção 4.5, item "Rolagem" (linha 128):** `?produtor=` dá lugar a `?mes=` da tela do produtor.
- **Seção 7.3:** a linha de Produtores, com os quadros `Produtores*` e `Produtor*`, as duas Razor e a mudança
  principal nova.
- **Item da seção 11 sobre o quadro do mobile de Produtores (linha 553):** o campo "Produtor" saiu com o
  redesenho.
- **Itens sobre o voltar da ficha vindo de Produtores (linhas 614 e 802):** o destino `/produtores/{id}?mes=…`, o
  texto "Produtor" e o mês, que agora volta.
- **Uma emenda** registrando a classe `aj-painel__botoes--centralizados` e a versão do artifact copiada para o
  `componentes.css`.

### `2026-10-06-modelagem-dominio-design.md`

- **Seção 8, subseção "Produtividade":**
  - "A consulta… devolve um grupo por complexidade… e a data da primeira conclusão" ganha "e o nome, o perfil, a
    OAB e a situação do produtor";
  - "A tela lista os produtores e abre a produtividade em um painel na própria página…" passa a "A tela lista os
    produtores, e a produtividade de cada um abre em tela própria, com o mês no endereço…".
- **Seção 10:** a regra de negócio e a auditoria não mudam.

### Comentários de código a atualizar junto

- `FocoNoTitulo.razor`: o exemplo `?produtor=` vira `?mes=`.
- `OrigemDaAtividade.cs`: o resumo e o `Consulta`, com o `mes`.
- `AtividadeFicha.razor`: o voltar.
- `AtividadeFormulario.razor`, `AtividadeResponsaveis.razor` e `MotivoComResponsaveis.razor`: o "produtor do
  painel" vira "produtor da tela de onde se veio", e o mês.
- `CabecalhoDaAtividade.razor`: "Atividades", "Produtor" ou "Produtores".
- `PortasDeAtividades.cs`: o `ProdutividadeDoProdutor`.
- O comentário do `Ficha()` do painel ("o mês volta ao corrente") sai.

## 11. Fora do escopo

- O seletor de produtor na tela do produtor (descartado pelo usuário).
- Totais na lista de produtores.
- A exportação em si (#8).
- Qualquer mudança na regra de produtividade, no acesso ou no que a auditoria grava.

## 12. O que fica com quem implementa

- O nome dos métodos auxiliares, como a linha de contexto e o voltar da ficha. Um método em `OrigemDaAtividade`
  que devolva o endereço e o texto do voltar é bem-vindo.
- Se o mês do endereço vira `DateOnly` numa função pura testável (`RotulosDeProdutividade`), o que é recomendado.
