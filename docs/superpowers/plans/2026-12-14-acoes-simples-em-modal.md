# Ações simples em modal (devolver, reabrir e minha senha): plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** Devolver e Reabrir passam a abrir um modal sobre a ficha da atividade, e Minha senha um modal sobre a
tela atual. Os endereços antigos ficam só redirecionando: devolver e reabrir para a ficha, e Minha senha para o Início
com o modal aberto.

**Arquitetura:**

- **Devolver e reabrir.** O `MotivoComResponsaveis` vira o conteúdo de um `Dialogo` (da #7) montado na ficha, no molde
  do `MudancaDeSituacao` da #7. A ficha relê a atividade antes de abrir.
- **Minha senha.** Um componente novo, `TrocaDeSenha`, desenhado sob `@if` no fim do `.aj-app` do `MainLayout`, aberto
  pelos cinco links. O `?abrir=minha-senha`, de mão única, cobre o favorito.
- **Endereços antigos.** As três páginas antigas ficam só com a rota e o `NavigateTo(..., replace: true)`.

**Tecnologia:** .NET 10, Blazor (Interactive Server), bUnit, xUnit, FluentAssertions, EF Core e PostgreSQL.

**Spec:** `docs/superpowers/specs/2026-12-14-acoes-simples-em-modal-design.md`. Leia a spec inteira antes da Tarefa 1.
Este plano cita as seções dela e não repete o texto.

## Pré-requisito: a #7 e a #10 na `main`

A #15 só começa com as duas na `main`. A Tarefa 1 confere isso e para se faltar alguma.

**Ajuste de 15/12/2026, rebase sobre `origin/main` `4bb0099`** (spec, "Ajuste à `main`", no topo):

- **Tarefa 1 conferida, sem código.** O `Dialogo` da `main` já tem os cinco itens do contrato:
  - `DescritoPor`;
  - `PedirParaFechar`, `FechouPeloNavegador` e `reabrir`;
  - o voltar do histórico (`VoltouPeloHistorico`, com marca por abertura, e `soltar`);
  - `.aj-dialogo__corpo>form{display:contents}`;
  - a ordem aviso, ajuda e form no `MudancaDeSituacao`.
- **Nomes da #10:** `Travada` (`_ocupado || _editandoResponsaveis`) e `AvisarQueNaoPermiteMais()`.
- **Origem:** os endereços antigos levam `De`, `Produtor`, `Mes`, `Visao` e `Data` (Tarefa 2).
- **`/responsaveis`** já redireciona: fora da #15.

## Restrições globais

- **Worktree:** `C:\GitHub\SIstemaControleAtividadesJuridicas\.claude\worktrees\issue-15-modais`, branch
  `issue-15-modais`.
  - Git só pelo PowerShell.
  - Rode `git branch --show-current` antes de cada commit. Sem push.
- **Comandos:** um por vez e nunca em paralelo, porque a máquina reinicia com carga.
  - `dotnet build -m:1`
  - `dotnet test --no-build --filter "FullyQualifiedName~<Classe>"`
  - A suíte inteira só na Tarefa 7.
- **Contêineres:** não toque nos contêineres Docker `atividades-testes-*`.
- **Design system:**
  - `wwwroot/css/tokens.css` e `wwwroot/css/componentes.css` não se editam à mão.
  - Nenhuma classe nova. Se faltar alguma, **pare e avise o coordenador**: ela entra antes no artifact do design system.
- **Marcação:** só classes `aj-`. Nenhum `button`, `input`, `select` ou `textarea` sem classe (trava
  `TelasNoDesignSystemTests`).
- **Textos exatos** (spec, seções 6 e 7):
  - **Títulos:** "Devolver para correção", "Reabrir atividade", "Minha senha".
  - **Botões:** "Voltar", "Devolver", "Reabrir", "Alterar senha".
  - **Ajudas e rótulos:**
    - ajuda da senha: "Depois de alterar, você entra de novo com a nova senha.";
    - conjunto do devolver e do reabrir: "Responsáveis que voltam a ter a parte pendente".
  - **Validação na tela:**
    - "Informe o motivo."
    - "Marque ao menos um responsável."
    - "Informe a senha atual."
    - "Informe a nova senha."
    - "A confirmação não confere com a nova senha."
  - **Avisos da ficha:**
    - "Esta atividade não permite mais essa ação."
    - "Atividade devolvida para correção."
    - "Atividade reaberta."
    - "Atividade devolvida para correção, mas não foi possível atualizar a ficha." (e a forma igual para reaberta)
  - **Servidor:** "A senha atual não confere." (passa à constante `AlterarMinhaSenha.SenhaAtualNaoConfere`).
  - **Sucesso da senha:** `NavigateTo("/conta/entrar?aviso=senha-alterada", forceLoad: true)`.
- **O que não muda:** os casos de uso `DevolverAtividade`, `ReabrirAtividade` e `AlterarMinhaSenha`, a
  `PoliticaDeSenha`, `RotasDoCliente` e a auditoria das alterações.
- **Commits:** mensagens em português no estilo do `git log`, terminando com
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Foco da revisão

Os casos que os testes fixam, mas que mais provavelmente escapam:

1. **Responsável acrescentado depois da carga da ficha.** O modal precisa mostrá-lo marcado, porque `ReabrirPartes`
   ignoraria em silêncio quem não está na lista. É o motivo da releitura obrigatória (spec 6.2). Teste
   `Abrir_relida_mostra_marcado_o_responsavel_acrescentado_depois`, Tarefa 3.
2. **O `?abrir=minha-senha` tirado do endereço não pode fechar o modal que acabou de abrir, nem reabri-lo.** A ordem é
   tirar o parâmetro e depois abrir, e o `AoNavegar` só fecha quando o caminho muda (spec 7.7 e 8.2). Teste
   `Abrir_pelo_parametro_tira_o_parametro_e_o_modal_continua_aberto`, Tarefa 5.
3. **Ator que chega depois do primeiro desenho.** O pedido do `?abrir` fica pendente até o ator chegar, e não se perde
   no `firstRender`. Teste `Pedido_pelo_parametro_espera_o_ator`, Tarefa 5.
4. **Senhas depois de fechar.** O `TrocaDeSenha` some da árvore, e a marcação não tem nenhum `input[type=password]`.
   Reabrir começa vazio. Teste `Fechar_descarta_as_senhas`, Tarefa 5.
5. **Edição de responsáveis da #10 aberta.** Devolver e Reabrir ficam `disabled`, e o clique não relê. Teste
   `Com_a_edicao_de_responsaveis_aberta_devolver_e_reabrir_ficam_travados`, Tarefa 3.

## Mapa de arquivos

Os caminhos de `src` ficam a partir de `src/AtividadesJuridicas.Web/`, salvo onde se diz outra coisa.

| Arquivo | O que muda | Tarefa |
|---|---|---|
| `Components/Layout/Dialogo.razor` (+ `.razor.js`) | `DescritoPor`; e o que faltar do contrato (spec 2.2) | 1 |
| `Components/Atividades/MotivoComResponsaveis.razor` | Vira o conteúdo do `Dialogo` | 2 |
| `Components/Pages/AtividadeDevolver.razor`, `AtividadeReabrir.razor` | Só redirecionam | 2 |
| `Components/Atividades/OrigemDaAtividade.cs` | Só o comentário | 2 |
| `Components/Pages/AtividadeFicha.razor` | Botões, abertura com releitura, diálogo, foco | 3 |
| `src/AtividadesJuridicas.Application/Identidade/AlterarMinhaSenha.cs` | Constante `SenhaAtualNaoConfere` | 4 |
| `Components/Layout/TrocaDeSenha.razor` | **Novo** | 4 |
| `Components/Pages/MinhaSenha.razor` | Só redireciona | 4 |
| `Infra/AberturaDaMinhaSenha.cs` | **Novo:** o endereço, o parâmetro e as funções puras do pedido | 4 |
| `Components/Layout/MainLayout.razor`, `ContextoDoLayout.cs`, `CabecalhoDePagina.razor` | Links, modal, foco, `AoNavegar`, `?abrir` | 5 |
| `docs/...` | Emendas (spec 13) | 6 |

Os testes estão em cada tarefa.

---

### Tarefa 1: portão, a #7 e a #10 na `main` e o contrato do `Dialogo`

**Feita em 15/12/2026, só conferência (ver "Ajuste de 15/12" no topo).** Os passos abaixo ficam como registro e não se
executam.

**Arquivos:**
- Modificar (só o que faltar): `Components/Layout/Dialogo.razor`, `Components/Layout/Dialogo.razor.js`
- Teste: `tests/AtividadesJuridicas.IntegrationTests/DialogoInterativoTests.cs`

**Interfaces:**
- Produz:
  - `Dialogo.DescritoPor` (`string?`): quando não nulo, o `<dialog>` leva `aria-describedby="{DescritoPor}"`. Se a #7
    já tiver o parâmetro com outro nome, use o dela e anote o nome no commit. As Tarefas 2 e 4 usam esse nome.
  - O estado combinado de travas da ficha que a #10 criou, e a forma de a ficha mostrar o aviso de atenção. Anote os
    dois nomes na mensagem de commit; a Tarefa 3 os usa.

- [ ] **Passo 1: trazer a `main`.**

```powershell
git -C C:\GitHub\SIstemaControleAtividadesJuridicas\.claude\worktrees\issue-15-modais fetch
git -C C:\GitHub\SIstemaControleAtividadesJuridicas\.claude\worktrees\issue-15-modais rebase origin/main
git -C C:\GitHub\SIstemaControleAtividadesJuridicas\.claude\worktrees\issue-15-modais log --oneline -20
```

Esperado: os commits da spec e do plano da #15 em cima de uma `main` que contém a #7 e a #10.

- [ ] **Passo 2: conferir a #7 no código.**
  - Existem `Components/Layout/Dialogo.razor` e `Components/Atividades/MudancaDeSituacao.razor`.
  - `.aj-dialogo__corpo>form` está em `componentes.css`.
  - Na `AtividadeFicha.razor` existem `_mudando`, `QuemAbriu(MudancaDeSituacao.AcaoDeSituacao)`, `FecharMudancaAsync` e
    `SituacaoMudadaAsync`.
  - Se a #7 não estiver na `main`, **pare e avise o coordenador**.
- [ ] **Passo 3: conferir a #10 no código.**
  - `AtividadeResponsaveis.razor` só redireciona.
  - A ficha tem o estado combinado que trava as ações (spec da #10, seção 8) e o aviso de atenção "Esta atividade não
    permite mais essa ação." ao abrir a edição.
  - Se a #10 não estiver na `main`, **pare e avise o coordenador**.
- [ ] **Passo 4: conferir o contrato do `Dialogo` (spec 2.1 a 2.3) e listar o que falta.** Um item por linha, com
  "presente" ou "falta":
  1. o `cancel` recusado e repassado (`PedirParaFechar`) e o `close` do navegador (`FechouPeloNavegador`, com
     `reabrir` quando `Ocupado`);
  2. o voltar do aparelho ou do navegador fecha só o modal (decisão A);
  3. `.aj-dialogo__corpo>form`;
  4. a ordem do corpo do `MudancaDeSituacao`: aviso, `span.aj-ajuda` e form;
  5. o parâmetro de `aria-describedby`.
  - Os itens 3 e 4 já estão no branch da #7. Se faltarem, **pare**: o 3 é do artifact.
- [ ] **Passo 5: testes do que falta.** Em `DialogoInterativoTests`, só para os itens que faltam:
  - item 5:

    ```csharp
    [Fact]
    public void Descrito_por_poe_o_aria_describedby()
    // Dialogo com DescritoPor = "suspender-ajuda": dialog.GetAttribute("aria-describedby") == "suspender-ajuda";
    // sem DescritoPor: dialog.HasAttribute("aria-describedby") == false.
    ```

  - item 1: `Cancel_do_navegador_pede_para_fechar_e_com_ocupado_nao` (chama `PedirParaFecharAsync` pelo componente) e
    `Fechado_pelo_navegador_com_ocupado_reabre_e_sem_ocupado_pede_para_fechar` (confere o `reabrir` no
    `JSInterop` do módulo);
  - item 2: `Voltar_do_navegador_com_o_dialogo_aberto_pede_para_fechar`, pelo método que o módulo chama ao receber o
    `popstate` da entrada própria; e `Fechar_pelo_componente_consome_a_entrada_do_historico`, conferindo a chamada ao
    módulo.
- [ ] **Passo 6: rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~DialogoInterativoTests"`. Esperado: FAIL nos novos.
- [ ] **Passo 7: implementar o que falta.**
  - **Item 5:** `[Parameter] public string? DescritoPor { get; set; }` e `aria-describedby="@DescritoPor"` no
    `<dialog>` (o Blazor omite o atributo nulo).
  - **Item 1:** o que a #7 tinha no worktree:
    - o `cancel` com `preventDefault` chama `PedirParaFechar`;
    - o `close` com o `<dialog>` ainda na página chama `FechouPeloNavegador`;
    - `reabrir(dialogo)` faz o `showModal()` de novo.
  - **Item 2:**
    - `abrir` faz `history.pushState` com uma marca própria (`{ ajDialogo: id }`) e escuta o `popstate`. Se a entrada
      da marca saiu enquanto o diálogo está aberto, chama `PedirParaFechar` e, com `Ocupado`, empurra a entrada de
      volta.
    - Uma função nova `fechar(dialogo)`, chamada pelo componente no `Aberto` de verdadeiro para falso, faz
      `history.back()` se a entrada da marca ainda é a atual.
    - A entrada repete o endereço atual, então o `LocationChanged` do Blazor não muda de caminho (spec 7.7).
- [ ] **Passo 8: rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~DialogoInterativoTests|FullyQualifiedName~MudancaDeSituacaoInterativaTests|FullyQualifiedName~AtividadeFichaInterativaTests"`.
  Esperado: PASS.
- [ ] **Passo 9: commit.**
  - Com o que faltava: `feat(web): Dialogo com aria-describedby (e o que faltava do contrato da #7) para a #15`.
  - Sem nada a implementar: um commit vazio, `chore: contrato do Dialogo conferido para a #15`, com a lista do Passo 4
    e os nomes da #10 na mensagem (`git commit --allow-empty`).

---

### Tarefa 2: o modal de devolver e reabrir e os endereços antigos

**Arquivos:**
- Modificar: `Components/Atividades/MotivoComResponsaveis.razor`, `Components/Pages/AtividadeDevolver.razor`,
  `Components/Pages/AtividadeReabrir.razor`, `Components/Atividades/OrigemDaAtividade.cs` (só o comentário)
- Teste: `tests/AtividadesJuridicas.IntegrationTests/AtividadeDevolucaoInterativaTests.cs` (reescrito, desenhando o
  componente); `tests/AtividadesJuridicas.IntegrationTests/AtividadeDevolucaoWebTests.cs` (reescrito)

**Interfaces:**
- Consome: `Dialogo` (`Id`, `Titulo`, `Aberto`, `Ocupado`, `AoFechar`, `DescritoPor`, `ChildContent`, `Rodape`).
- Produz (a Tarefa 3 usa):
  - `public enum AcaoDeMotivo { Devolver, Reabrir }`, aninhado em `MotivoComResponsaveis`;
  - `[Parameter, EditorRequired] AtividadeDetalhe Detalhe`;
  - `[Parameter] AcaoDeMotivo? Acao` (nulo: fechado);
  - `[Parameter] EventCallback AoFechar`;
  - `[Parameter] EventCallback<string> AoConcluir` (o texto do aviso de sucesso);
  - `[Parameter] EventCallback AoRecusar`;
  - `[Parameter] EventCallback AoPerderOAcesso`;
  - o `dialog` tem `id` "devolver" ou "reabrir", e a ajuda tem `id` "devolver-ajuda" ou "reabrir-ajuda".

Entre esta tarefa e a 3, a ficha ainda tem os links `/devolver` e `/reabrir`, que agora só voltam à ficha. Os testes
da ficha continuam passando, porque conferem os links.

- [ ] **Passo 1: reescrever `AtividadeDevolucaoInterativaTests`.** A classe desenha `MotivoComResponsaveis` com
  `Detalhe` de dois responsáveis e `Acao`. Os casos:
  - `Fechado_nao_desenha_o_dialogo`: com `Acao` nulo, não há `dialog`.
  - `Devolver_abre_com_titulo_ajuda_e_todos_marcados`:
    - `dialog#devolver` com `h2` "Devolver para correção";
    - os filhos do `.aj-dialogo__corpo` na ordem `span.aj-ajuda#devolver-ajuda` (o título da atividade) e `form`, sem
      aviso;
    - `aria-describedby="devolver-ajuda"`;
    - as duas caixas marcadas, o motivo vazio, e no rodapé "Voltar" e "Devolver".
  - `Reabrir_abre_com_o_titulo_e_o_botao_de_reabrir`: `dialog#reabrir`, "Reabrir atividade" e "Reabrir".
  - `Sem_motivo_e_sem_responsavel_mostra_os_dois_erros_e_nao_envia`:
    - "Informe o motivo." e "Marque ao menos um responsável.";
    - o `fieldset` com `aria-invalid="true"` e `aria-describedby="erro-dos-responsaveis"`;
    - nenhuma `DevolverAtividade` recebida.
  - `Desmarcar_um_envia_so_o_outro_com_o_motivo_aparado_e_conclui`:
    - recebe `DevolverAtividade(Id, "Corrigir a cláusula.", [segundo])`, com o motivo digitado com espaços nas pontas;
    - `AoConcluir` com "Atividade devolvida para correção.".
  - `Reabrir_envia_a_reabertura_e_conclui_com_atividade_reaberta`: `ReabrirAtividade` e "Atividade reaberta.".
  - `Recusa_mostra_o_aviso_mantem_o_digitado_e_avisa_a_ficha` (theory com `TipoErro.Validacao` e `TipoErro.Conflito`
    com `AcessoAAtividade.Alterada`):
    - `p.aj-aviso--erro` como primeiro filho do corpo, com a mensagem;
    - o motivo e as marcas mantidos;
    - `AoRecusar` chamado uma vez;
    - o último foco pedido é o aviso;
    - numa segunda tentativa, o foco é pedido de novo (`FocosDeElementoPedidos` +1).
  - `Acesso_negado_no_envio_avisa_a_ficha`: `AoPerderOAcesso` chamado, nenhum aviso.
  - `Durante_o_envio_nada_fecha_e_um_segundo_envio_nao_dispara`:
    - com o `Despachante` segurando a resposta, o Motivo, as caixas, "Voltar" e o envio ficam `disabled`;
    - o `Ocupado` do `Dialogo` é verdadeiro;
    - Esc no `dialog` não chama `AoFechar`;
    - um segundo `Submit` não manda outra `DevolverAtividade`.
  - `Depois_do_sucesso_os_botoes_ficam_travados`.
  - `Voltar_pede_para_fechar_sem_enviar`.
  - `Reabrir_o_dialogo_zera_o_formulario`: digitar, desmarcar, `Acao` nulo, `Acao` Devolver de novo. O motivo volta
    vazio, as duas caixas marcadas e nenhum aviso.
  - `Detalhe_novo_ao_abrir_traz_os_responsaveis_dele`: abrir com um `Detalhe` de três responsáveis depois de ter
    fechado com dois mostra as três caixas marcadas.
- [ ] **Passo 2: testes dos redirecionamentos dentro do circuito**, na mesma classe:
  - `Endereco_antigo_de_devolver_vai_a_ficha_substituindo_o_historico`:
    - desenha `AtividadeDevolver` com `Id`;
    - o último item de `BunitNavigationManager.History` tem `Uri` terminando em `/atividades/{Id}` e
      `Options.ReplaceHistoryEntry` verdadeiro.
  - `Endereco_antigo_de_reabrir_vai_a_ficha_com_a_origem`: com `De = "produtores"`, `Produtor = {id}` e
    `Mes = "2026-11"`, o destino é `/atividades/{Id}?de=produtores&produtor={id}&mes=2026-11`.
  - `Endereco_antigo_de_devolver_vai_a_ficha_com_a_origem_do_calendario`: com `De = "calendario"`,
    `Visao = "semana"` e `Data = "2026-12-14"`, o destino é o de `OrigemDaAtividade.Ficha` com os mesmos valores.
  - `Endereco_antigo_com_produtor_invalido_leva_so_o_de`: `Produtor = "nao-e-um-id"`, destino
    `/atividades/{Id}?de=produtores`.
- [ ] **Passo 3: reescrever `AtividadeDevolucaoWebTests`.** Os cinco testes de hoje saem. O `InitializeAsync` e o
  `FeitaAsync` ficam. Use `_app.ClienteAutenticadoAsync()`, que não segue redirecionamento:
  - `Devolver_antigo_redireciona_para_a_ficha` (theory `devolver` e `reabrir`): `StatusCode == HttpStatusCode.Redirect`
    e `Headers.Location!.OriginalString == $"/atividades/{_feita}"`.
  - `Devolver_antigo_leva_a_origem_de_produtores`:
    - `?de=produtores&produtor={_pedro}` dá `Location` `/atividades/{_feita}?de=produtores&produtor={_pedro}`;
    - `?de=produtores&produtor=x` dá `/atividades/{_feita}?de=produtores`;
    - `?de=calendario&visao=semana&data=2026-12-14` segue adiante igual.
  - `Producao_num_favorito_de_devolver_cai_na_ficha_com_a_consulta_registrada` (decisão C):
    - o Pedro logado em `/atividades/{_feita}/devolver` recebe o mesmo `302`;
    - o `GetStringAsync` do `Location` traz "Minuta de acordo trabalhista" e nenhum `id="devolver-faixa"`;
    - o número de `RegistrosAcesso` do Pedro com `Acao == AcaoDeAcesso.Visualizou` sobe 1.
  - `Producao_num_favorito_de_atividade_que_nao_ve_fica_com_o_acesso_negado`: numa atividade sem o Pedro, a ficha
    seguida registra o evento `EventosDeSeguranca.AcessoNegado` (`_app.EventosAsync`) e não mostra o título.
- [ ] **Passo 4: rodar e ver falhar.** `dotnet build -m:1` falha, porque o componente ainda tem os parâmetros antigos.
- [ ] **Passo 5: implementar o `MotivoComResponsaveis`.**
  - Saem: `@inject NavigationManager`, `@inject Recados`, `CabecalhoDeDetalhe`, `CargaDoFormulario`, as três barras por
    visão, `CarregarAsync`, `ObterMeuAcesso`, `Id`, `De`, `Produtor`, `Mes`, `Visao`, `Data`, `Reabrir`, `Voltar`,
    `Origem` e `RotuloDoVoltarNoMobile`.
  - Fica o `MostrarErro` com `<Aviso @key="_versaoDoErro" Tipo="TipoDeAviso.Erro" Revelar="true">@_mensagem</Aviso>`,
    que a `ErrosDeGravacaoTests` exige.
  - Desenha `<Dialogo Id="@IdDoDialogo" Titulo="@Titulo" Aberto="@(Acao is not null)" Ocupado="_enviando"
    AoFechar="AoFechar" DescritoPor="@($"{IdDoDialogo}-ajuda")">`.
  - O corpo é o aviso, `<span class="aj-ajuda" id="{IdDoDialogo}-ajuda">@Detalhe.Titulo</span>` e o `EditForm`
    (`id="formulario-do-motivo"`, sem classe), com o motivo e o `fieldset` de hoje.
  - O rodapé, como no `MudancaDeSituacao`:
    - `<button type="button" class="aj-botao aj-botao--secundario" disabled="@_enviando">Voltar</button>`, que chama
      `AoFechar`;
    - o envio com ícone `devolver`, `form="formulario-do-motivo"` e `disabled="@_enviando"`.
  - **Abrir** (no `OnParametersSet`, na passagem de nulo para não nulo, como o `_acaoAberta` da #7) zera o formulário,
    marca todos os responsáveis do `Detalhe`, limpa `_mensagem` e `_erroDosResponsaveis` e libera `_enviando`.
  - **Recusa** (`!Sucesso` sem `AcessoNegado`): `MostrarErro` e depois `AoRecusar`.
  - **Acesso negado:** `AoPerderOAcesso`.
  - **Sucesso:** mantém `_enviando` e chama `AoConcluir` com o texto.
- [ ] **Passo 6: implementar as duas páginas.** Cada uma fica com o `@page` de hoje, `Id`, `De`, `Produtor`, `Mes`,
  `Visao` e `Data` (os `SupplyParameterFromQuery` de hoje), `@inject NavigationManager Navegacao` e, como o
  `AtividadeResponsaveis.razor`:

```csharp
protected override void OnInitialized() =>
    Navegacao.NavigateTo(OrigemDaAtividade.Ficha(Id, De, Produtor, Mes, Visao, Data), replace: true);
```

  No `OrigemDaAtividade`, o resumo passa a "e como as telas de ação (editar) e os endereços antigos (devolver, reabrir,
  responsáveis) devolvem essa origem à ficha".
- [ ] **Passo 7: rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~AtividadeDevolucao|FullyQualifiedName~ErrosDeGravacaoTests|FullyQualifiedName~TelasNoDesignSystemTests|FullyQualifiedName~AutenticacaoWebTests|FullyQualifiedName~PortalDoClienteWebTests"`.
  Esperado: PASS. As rotas de `AutenticacaoWebTests` e `PortalDoClienteWebTests` não mudam.
- [ ] **Passo 8: commit.** `feat(web): devolver e reabrir viram diálogo, e os endereços antigos levam à ficha`.

---

### Tarefa 3: a ficha abre o devolver e o reabrir, com releitura

**Arquivos:**
- Modificar: `Components/Pages/AtividadeFicha.razor`
- Teste: `tests/AtividadesJuridicas.IntegrationTests/AtividadeFichaInterativaTests.cs`,
  `tests/AtividadesJuridicas.IntegrationTests/AtividadeFichaWebTests.cs`

**Interfaces:**
- Consome:
  - o `MotivoComResponsaveis` da Tarefa 2;
  - o estado combinado de travas e o aviso de atenção da #10: `Travada` e `AvisarQueNaoPermiteMais()`;
  - `RecarregarAsync`, `Avisar`, `_focoDeVolta`, `_ocupado` e `QuemAbriu` da ficha.
- Produz, na ficha:
  - `MotivoComResponsaveis.AcaoDeMotivo? _motivoAberto` e `bool _motivoRecusado`;
  - `Task PedirMotivoAsync(MotivoComResponsaveis.AcaoDeMotivo acao)`, com `PedirDevolucaoAsync` e `PedirReaberturaAsync`;
  - `Task FecharMotivoAsync()`, `Task MotivoGravadoAsync(string resultado)` e `void MotivoRecusado()`;
  - `static string QuemAbriu(MotivoComResponsaveis.AcaoDeMotivo acao)`:
    - Devolver: `"#devolver-faixa, #devolver-barra"`;
    - Reabrir: `"#reabrir-faixa, #reabrir-barra"`.

- [ ] **Passo 1: testes que falham em `AtividadeFichaInterativaTests`.**
  - **Mudam:**
    - os três testes de origem de Produtores: sai `/devolver` dos links esperados;
    - `Vindo_de_produtores_o_reabrir_leva_a_origem_adiante` vira `Reabrir_de_produtores_mantem_a_origem_no_endereco`:
      depois de reabrir com sucesso, `Navegacao.Uri` termina em `?de=produtores&produtor={ProdutorDeOrigem}`.
  - **Novos:**
    - `Devolver_e_reabrir_sao_botoes_por_visao_sem_aria_haspopup`: `button#devolver-faixa`, `button#devolver-barra`,
      `button#reabrir-faixa` e `button#reabrir-barra` (este último numa Concluída). Nenhum tem `aria-haspopup`, e
      não há `a[href$='/devolver']` nem `a[href$='/reabrir']`.
    - `Abrir_devolver_rele_a_atividade_e_abre_o_dialogo`: `Despachante.Recebidas.OfType<ObterAtividade>()` sobe de 1
      para 2, e aparece `dialog#devolver`.
    - `Abrir_relida_mostra_marcado_o_responsavel_acrescentado_depois`: a segunda resposta de `ObterAtividade` tem um
      responsável a mais, e o diálogo mostra as três caixas marcadas.
    - `Dois_cliques_fazem_uma_releitura_so`: com a releitura segurada, um segundo clique no Devolver (desabilitado)
      não manda outro `ObterAtividade`.
    - `Abrir_fecha_a_confirmacao_aberta_e_tira_o_recado`: com a confirmação de Aprovar aberta, Devolver tira o
      `Aviso` "Confirmar aprovação" e o recado.
    - `Releitura_que_tira_a_permissao_avisa_e_nao_abre`: a releitura vem sem `AprovarOuDevolver`. Sem `dialog`,
      aparece "Esta atividade não permite mais essa ação." com o foco pedido ao aviso, e some o `#devolver-faixa`.
    - `Releitura_que_falha_mostra_o_erro_com_tentar_de_novo_e_nao_abre`.
    - `Releitura_nao_encontrada_mostra_nao_encontrada`.
    - `Releitura_com_acesso_negado_encerra`: "Seu acesso foi encerrado. Entre novamente.".
    - `Com_a_edicao_de_responsaveis_aberta_devolver_e_reabrir_ficam_travados`: abrir a edição da #10. Os dois botões
      ficam `disabled`, e o clique não manda `ObterAtividade`.
    - `Com_o_dialogo_de_motivo_aberto_o_quadro_de_responsaveis_fica_bloqueado`: o botão de editar os responsáveis
      fica `disabled`, como com o diálogo da #7.
    - `Devolver_com_sucesso_fecha_rele_e_avisa`:
      - depois do envio, não há `dialog`;
      - `ObterAtividade` sobe mais 1;
      - aparece "Atividade devolvida para correção.", com o foco pedido ao aviso;
      - o endereço não muda.
    - `Sucesso_com_releitura_que_falha_avisa_que_nao_atualizou`: "Atividade devolvida para correção, mas não foi
      possível atualizar a ficha.".
    - `Fechar_sem_recusa_devolve_o_foco_e_nao_rele`: Esc no `dialog`. O `UltimoSeletorFocado()` é
      `"#devolver-faixa, #devolver-barra"`, e `ObterAtividade` não sobe.
    - `Fechar_depois_de_recusa_rele_a_ficha`.
    - `Tentar_de_novo_encerrar_o_acesso_e_trocar_de_atividade_fecham_o_dialogo` (theory com os três caminhos:
      `CarregarAsync` pelo "Tentar de novo", `AoPerderOAcesso` e outro `Id` no mesmo componente): não há `dialog`, e
      nenhum foco é pedido ao botão.
- [ ] **Passo 2: `AtividadeFichaWebTests`.**
  - `Caso_A_...`: a expressão do Devolver passa a
    `<button type="button" class="aj-botao aj-botao--secundario aj-botao--com-icone" id="devolver-faixa"[^>]*><svg[^>]*>.*?</svg>Devolver</button>`.
  - `Caso_D_...`: `<button type="button" class="aj-botao aj-botao--secundario" id="reabrir-faixa"[^>]*>Reabrir</button>`.
  - Nos dois: nenhum `href="/atividades/{id}/devolver"` nem `/reabrir`, e nenhum `<dialog`.
- [ ] **Passo 3: rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~AtividadeFicha"`. Esperado: FAIL nos novos e nos mudados.
- [ ] **Passo 4: implementar.**
  - **`BotaoDevolver(acoes, visao)` e o Reabrir de `AcaoPrimaria`:** viram os `<button>` da spec 6.1, com
    `disabled="@Travada"` e `@onclick` em `PedirDevolucaoAsync` ou `PedirReaberturaAsync`. A barra fixa
    passa `"barra"`, e a faixa passa `"faixa"`. `Destino` e `LinkDesabilitado` continuam para Editar e Ver solicitação.
  - **Quadro de responsáveis:** o `Bloqueado` ganha `|| _motivoAberto is not null`.
  - **`PedirMotivoAsync`:**
    - **guarda:** se `Travada` ou `_detalhe is null`, nada;
    - **limpeza:** `_recado`, `_mensagem` e `_confirmando`, como `PedirMudanca`;
    - **releitura:** `_ocupado = true`, `var relida = await RecarregarAsync()`, e `_ocupado = false` no `finally`;
    - **decisão:**
      - sem `relida` ou sem `_ator`, para;
      - se a ação não vale em `_detalhe.Acoes` (`AprovarOuDevolver` ou `Reabrir`), `AvisarQueNaoPermiteMais()` e
        para;
      - senão, `_motivoRecusado = false` e `_motivoAberto = acao`.
  - **`FecharMotivoAsync`:** o mesmo corpo de `FecharMudancaAsync`, com `QuemAbriu(acao)`.
  - **`MotivoGravadoAsync`:** o mesmo corpo de `SituacaoMudadaAsync`.
  - **Fechar quando a ficha sai de cena:** `CarregarAsync` e `EncerrarAcesso` zeram `_motivoAberto` ao lado do
    `_mudando`.
  - **Montagem:** ao lado do `MudancaDeSituacao`, no fim do bloco da ficha:
    `<MotivoComResponsaveis Detalhe="a" Acao="_motivoAberto" AoFechar="FecharMotivoAsync" AoConcluir="MotivoGravadoAsync" AoRecusar="MotivoRecusado" AoPerderOAcesso="EncerrarAcesso" />`.
  - **Comentários:** atualizar o da `FaixaDeAcoes` e o da barra fixa ("Devolver e a ação primária abrem diálogo").
- [ ] **Passo 5: rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~AtividadeFicha|FullyQualifiedName~AtividadeDevolucao|FullyQualifiedName~MudancaDeSituacao"`.
  Esperado: PASS.
- [ ] **Passo 6: commit.** `feat(web): a ficha abre devolver e reabrir em diálogo, relendo a atividade antes`.

---

### Tarefa 4: o modal de senha e o endereço antigo de Minha senha

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Application/Identidade/AlterarMinhaSenha.cs`,
  `Components/Pages/MinhaSenha.razor`
- Criar: `Components/Layout/TrocaDeSenha.razor`, `Infra/AberturaDaMinhaSenha.cs`
- Teste:
  - `tests/AtividadesJuridicas.IntegrationTests/MinhaSenhaInterativaTests.cs` (reescrito para o `TrocaDeSenha`);
  - `tests/AtividadesJuridicas.IntegrationTests/MinhaSenhaWebTests.cs` (reescrito);
  - `tests/AtividadesJuridicas.IntegrationTests/TelasPurasTests.cs` (a classe nova `AberturaDaMinhaSenhaTests`);
  - `PaginasProtegidasTests.cs`, `PortalDoClienteWebTests.cs`, `LayoutWebTests.cs`;
  - `tests/AtividadesJuridicas.UnitTests/ErrosDeGravacaoTests.cs`, `TelasNoDesignSystemTests.cs`.

**Interfaces:**
- Produz:
  - `AlterarMinhaSenha.SenhaAtualNaoConfere` (`public const string`, "A senha atual não confere."), usada pelo
    manipulador no lugar do literal.
  - `TrocaDeSenha`, com `[Parameter] EventCallback AoFechar`. Sempre aberto enquanto montado: `Dialogo` com
    `Id="minha-senha"`, `Aberto="true"` e `DescritoPor="minha-senha-ajuda"`.
  - `public static class AberturaDaMinhaSenha` (namespace `AtividadesJuridicas.Web.Infra`):
    - `const string Parametro = "abrir"`;
    - `const string Valor = "minha-senha"`;
    - `const string Endereco = "/?abrir=minha-senha"`;
    - `static bool Pede(string caminhoRelativo)`: verdadeiro só com caminho vazio (o Início) e o valor exato,
      comparado em ordinal, no parâmetro `abrir`. O caminho é o de `NavigationManager.ToBaseRelativePath`, com a
      consulta;
    - `static string SemOPedido(string caminhoRelativo)`: o mesmo caminho relativo sem o parâmetro `abrir`, com os
      outros parâmetros na ordem. Sem consulta que sobre, fica `""`.

- [ ] **Passo 1: testes puros, `AberturaDaMinhaSenhaTests`** (em `TelasPurasTests.cs`, ao lado de
  `RotasDoClienteTests`):
  - `Pede` verdadeiro: `"?abrir=minha-senha"`, `"?x=1&abrir=minha-senha"`.
  - `Pede` falso: `""`, `"?abrir=Minha-Senha"`, `"?abrir=outra"`, `"atividades?abrir=minha-senha"`,
    `"minha-senha"`, `"?abrir="`.
  - `SemOPedido`: `"?abrir=minha-senha"` dá `""`; `"?x=1&abrir=minha-senha&y=2"` dá `"?x=1&y=2"`.
  - `UrlLocal.Normalizar("/minha-senha")` dá `"/minha-senha"`, e `UrlLocal.Normalizar(AberturaDaMinhaSenha.Endereco)`
    dá o mesmo endereço.
- [ ] **Passo 2: reescrever `MinhaSenhaInterativaTests`** (desenha `TrocaDeSenha`):
  - `Abre_com_titulo_ajuda_e_os_tres_campos`:
    - `dialog#minha-senha` com "Minha senha" e `aria-describedby="minha-senha-ajuda"`;
    - o corpo na ordem `span.aj-ajuda#minha-senha-ajuda` (o texto exato) e `form#formulario-da-senha`;
    - três `input[type=password]` com `autocomplete` `current-password`, `new-password` e `new-password`;
    - no rodapé, "Voltar" e "Alterar senha".
  - `Campos_vazios_mostram_as_mensagens_e_nao_enviam`: as três mensagens; a de confirmação com a nova preenchida e a
    confirmação diferente. Nenhum `AlterarMinhaSenha`.
  - `Senha_atual_recusada_esvazia_so_ela_e_leva_o_foco_a_ela` (substitui o teste de hoje):
    - resposta `Resultado.Falha(TipoErro.Validacao, AlterarMinhaSenha.SenhaAtualNaoConfere)`;
    - `p.aj-aviso--erro` com o texto;
    - o `value` da "Senha atual" vazio, e o da nova e o da confirmação com "nova-senha-123";
    - `UltimoFocoPedido().Arguments[0]` é a referência do input da "Senha atual";
    - numa segunda tentativa, os mesmos resultados.
  - `Outra_recusa_mantem_os_tres_campos_e_leva_o_foco_ao_aviso`: "A senha deve ter ao menos 8 caracteres.". Os três
    campos ficam, e o último foco é o aviso, a cada tentativa.
  - `Sucesso_vai_ao_login_com_carga_inteira_e_trava`:
    - o último item de `History` é `/conta/entrar?aviso=senha-alterada`, com `Options.ForceLoad` verdadeiro;
    - "Alterar senha" e "Voltar" ficam `disabled`;
    - um segundo `Submit` não manda outro `AlterarMinhaSenha` (há exatamente um).
  - `Durante_o_envio_tudo_trava_e_esc_nao_fecha`: com a resposta segurada, os três campos e os dois botões ficam
    `disabled`, e Esc no `dialog` não chama `AoFechar`.
  - `Voltar_pede_para_fechar`.
- [ ] **Passo 3: redirecionamento e testes de página.**
  - Em `MinhaSenhaInterativaTests`, `Endereco_antigo_vai_ao_inicio_com_o_pedido`: desenha `MinhaSenha`. O último item
    de `History` é `/?abrir=minha-senha`, com `ReplaceHistoryEntry` verdadeiro.
  - `MinhaSenhaWebTests` passa a ter `Endereco_antigo_redireciona_ao_inicio_com_o_pedido`: com
    `_app.ClienteAutenticadoAsync()`, `/minha-senha` dá `302` com `Location.OriginalString == "/?abrir=minha-senha"`.
  - `PaginasProtegidasTests.Qualquer_usuario_autenticado_abre_a_troca_de_senha` vira
    `Qualquer_usuario_autenticado_em_minha_senha_vai_ao_inicio_com_o_pedido`: o Pedro, a mesma asserção do `302`.
    Use o cliente sem redirecionamento automático da classe.
  - `PortalDoClienteWebTests.Cliente_abre_a_troca_de_senha` vira `Cliente_em_minha_senha_vai_ao_inicio_com_o_pedido`:
    a Carla, a mesma asserção.
  - `LayoutWebTests`: sai o `[InlineData("/minha-senha")]` de `Minha_senha_e_pagina_nao_encontrada_nao_acendem_nada`
    (o nome passa a `Pagina_nao_encontrada_nao_acende_nada`) e de
    `Toda_tela_da_equipe_abre_o_conteudo_com_um_bloco_do_design_system`.
  - `ErrosDeGravacaoTests.Formularios`: `"Components/Pages/MinhaSenha.razor"` vira
    `"Components/Layout/TrocaDeSenha.razor"`.
  - `TelasNoDesignSystemTests.Migradas`: entra `"Components/Layout/TrocaDeSenha.razor"`, em ordem alfabética.
- [ ] **Passo 4: rodar e ver falhar.** `dotnet build -m:1` falha (o `TrocaDeSenha` e o `AberturaDaMinhaSenha` não
  existem).
- [ ] **Passo 5: implementar.**
  - **`AlterarMinhaSenha`:** a constante, e o manipulador a usa.
  - **`AberturaDaMinhaSenha`:** as funções puras. Para ler a consulta, use `QueryHelpers.ParseQuery` (de
    `Microsoft.AspNetCore.WebUtilities`) e, para remontar, `QueryString.Create` com os pares que sobram.
  - **`TrocaDeSenha`:** o formulário de hoje do `MinhaSenha.razor` no corpo e no rodapé da spec 7.2, com `_enviando`
    como no `MotivoComResponsaveis`.
    - Na recusa com `SenhaAtualNaoConfere`, `_form.SenhaAtual = string.Empty` e um `_focarSenhaAtual = true`, que o
      `OnAfterRenderAsync` consome com `FocusAsync()` no `ElementReference` do input. Para isso, o `InputText` da
      senha atual leva `@ref`, e a referência é a `Element` dele.
    - O foco ao campo fica depois do desenho em que o aviso apareceu.
    - O sucesso faz o `NavigateTo` com `forceLoad` e não libera `_enviando`.
    - Nada de `PersistentComponentState` nem `[PersistentState]`.
  - **`MinhaSenha.razor`:** só `@page "/minha-senha"`, `@inject NavigationManager Navegacao` e
    `OnInitialized() => Navegacao.NavigateTo(AberturaDaMinhaSenha.Endereco, replace: true)`.
- [ ] **Passo 6: rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~MinhaSenha|FullyQualifiedName~AberturaDaMinhaSenhaTests|FullyQualifiedName~RotasDoClienteTests|FullyQualifiedName~PaginasProtegidasTests|FullyQualifiedName~PortalDoClienteWebTests|FullyQualifiedName~LayoutWebTests|FullyQualifiedName~AutenticacaoWebTests|FullyQualifiedName~ErrosDeGravacaoTests|FullyQualifiedName~TelasNoDesignSystemTests|FullyQualifiedName~SenhaTests|FullyQualifiedName~EventosDeSegurancaTests"`.
  Esperado: PASS.
- [ ] **Passo 7: commit.** `feat(web): troca de senha em diálogo, e /minha-senha leva ao Início com o pedido de abrir`.

---

### Tarefa 5: o layout abre o modal de senha

**Arquivos:**
- Modificar: `Components/Layout/MainLayout.razor`, `Components/Layout/ContextoDoLayout.cs`,
  `Components/Layout/CabecalhoDePagina.razor`
- Teste:
  - `tests/AtividadesJuridicas.IntegrationTests/MainLayoutInterativoTests.cs`;
  - `ComponentesDoDesignSystemTests.cs` (linhas 552 e 558 de hoje);
  - `InicioWebTests.cs` (o caso novo).

**Interfaces:**
- Consome: `TrocaDeSenha` e `AberturaDaMinhaSenha` (Tarefa 4).
- Produz:
  - `ContextoDoLayout(string Iniciais, EventCallback AlternarMenu, EventCallback AbrirMinhaSenha)`;
  - no layout:
    - `bool _senhaAberta`, `string? _voltaDaSenha` e `bool _pedidoDeSenha`;
    - `void AbrirMinhaSenha(string? seletorDeVolta)` e `void FecharMinhaSenha()`;
    - as constantes dos seletores da spec 7.1:
      - `SeletorDaSenhaNoMenu = "#menu-principal a.aj-menu__item[href=\"/minha-senha\"]"`;
      - `SeletorDaSenhaNoUsuario = ".aj-usuario a[href=\"/minha-senha\"]"`;
      - `SeletorDoAvatarDoTrilho = ".aj-trilho .aj-avatar"`;
      - `SeletorDoAvatarDaBarra = ".aj-barra-superior .aj-avatar"` (vale também para o do `CabecalhoDePagina`).

- [ ] **Passo 1: testes que falham em `MainLayoutInterativoTests`.** Combine
  `JSInterop.SetupModule("./Components/Layout/Dialogo.razor.js")` no construtor.
  - **Abertura:** `Cada_ponto_abre_o_dialogo_sem_navegar` (theory com os cinco pontos, achados pelos seletores acima;
    o do portal com um `UsuarioAutenticado` de cliente criado no teste (`TipoPerfil.Cliente`, com `ClienteId`) e o do `CabecalhoDePagina` com `TelaComCabecalho`):
    - o `Click()` deixa `dialog#minha-senha`;
    - `Navegacao.Uri` não muda;
    - o link tem `href="/minha-senha"` e `aria-haspopup="dialog"`.
  - **Fechar:** `Fechar_devolve_o_foco_a_quem_abriu` (theory: ponto × {Esc, Voltar, botão de fechar}):
    - some o `dialog`;
    - não há `input[type=password]`;
    - `UltimoSeletorFocado()` é o seletor do ponto.
  - **Pelo menu:** `Aberto_pelo_mais_o_menu_continua_aberto_e_o_dialogo_fica_fora_do_inerte`:
    - depois de `AbrirPeloMais` e do clique no link do bloco do usuário, `.aj-app--menu-aberto` continua;
    - nenhum ancestral do `dialog` tem `inert`;
    - Esc no `dialog` fecha o diálogo e deixa o menu aberto.
  - **Navegação com o modal aberto:**
    - `Mudanca_de_caminho_fecha_e_descarta`: com o modal aberto, `Navegacao.NavigateTo("/agenda")` tira o `dialog`.
      Nenhum foco é pedido ao seletor de volta.
    - `Troca_so_de_consulta_nao_fecha`: `NavigateTo("/clientes?busca=x")` com o modal aberto em `/clientes`; o
      `dialog` continua.
    - `Voltar_do_navegador_fecha_so_o_modal`: o `VoltouPeloHistoricoAsync()` do `Dialogo` (o que o módulo chama no
      `popstate`), pela instância achada com `FindComponent<Dialogo>()`; o `dialog` some e o caminho continua.
  - **O parâmetro:**
    - `Abrir_pelo_parametro_tira_o_parametro_e_o_modal_continua_aberto` (Foco 2):
      - `Layout("/?x=1&abrir=minha-senha")` com o ator persistido;
      - depois do desenho, há `dialog#minha-senha`;
      - o último `History` é `/?x=1` com `ReplaceHistoryEntry`;
      - o `dialog` continua depois dessa troca;
      - nenhum novo pedido de abrir no módulo do `Dialogo` (`Invocations["abrir"]` com um só).
    - `Pedido_pelo_parametro_espera_o_ator` (Foco 3): sem ator persistido e com `ObterMeuAcesso` segurado num
      `TaskCompletionSource`, não há `dialog`. Liberado o ator, há.
    - `Pedido_sem_ator_nao_abre_nem_mexe_no_endereco`: `ObterMeuAcesso` devolve nulo; não há `dialog`, e não há
      `History` novo.
    - `Pedido_com_outro_valor_ou_em_outra_tela_nao_abre` (theory: `/?abrir=outra`, `/?abrir=Minha-Senha`,
      `/atividades?abrir=minha-senha`).
    - `Cliente_do_portal_abre_pelo_parametro`.
    - `Navegacao_no_circuito_para_o_pedido_abre`: em `/clientes`, `NavigateTo("/?abrir=minha-senha")` abre.
    - `Aberto_pelo_parametro_o_foco_volta_ao_titulo`: ao fechar, é pedido o foco ao título (`focarTituloVisivel` no
      módulo de foco).
  - **Descarte:** `Fechar_descarta_as_senhas` (Foco 4): digitar nos três campos, fechar, reabrir. Os três `value`
    estão vazios; entre fechar e reabrir, não há `input[type=password]`.
- [ ] **Passo 2: testes de marcação.**
  - `ComponentesDoDesignSystemTests`: as duas expressões passam a terminar em
    `aria-label=\"Minha conta\" aria-haspopup=\"dialog\">`.
  - `InicioWebTests`: `Inicio_com_o_pedido_nao_pre_renderiza_o_dialogo`. `GET /?abrir=minha-senha` com a Diretoria
    não contém `<dialog`, e o avatar da barra tem `aria-haspopup="dialog"`.
- [ ] **Passo 3: rodar e ver falhar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~MainLayoutInterativoTests|FullyQualifiedName~ComponentesDoDesignSystemTests|FullyQualifiedName~InicioWebTests"`.
- [ ] **Passo 4: implementar.**
  - **Links.** Os dois `NavLink` de `/minha-senha` viram `<a>` com as mesmas classes. Os quatro links do layout e o do
    `CabecalhoDePagina` ganham, depois dos atributos de hoje, `aria-haspopup="dialog"`, `@onclick` e
    `@onclick:preventDefault`.
    - No layout, o `@onclick` é `() => AbrirMinhaSenha(Seletor…)`.
    - No `CabecalhoDePagina`, é `Contexto.AbrirMinhaSenha`. O layout cria esse callback com o
      `SeletorDoAvatarDaBarra`.
  - **`NovoContexto()`** passa o terceiro membro.
  - **O modal.** Depois do véu, como último filho de `.aj-app`:
    `@if (_senhaAberta) { <TrocaDeSenha AoFechar="FecharMinhaSenha" /> }`.
  - **`FecharMinhaSenha`:**
    - `_senhaAberta = false`;
    - com `_voltaDaSenha`, `_focoPendente = _voltaDaSenha`;
    - sem ele, um `_focarTitulo` que o `OnAfterRenderAsync` consome com `Foco.FocarTituloVisivelAsync()`.
  - **O pedido.**
    - `OnInitializedAsync` marca `_pedidoDeSenha = AberturaDaMinhaSenha.Pede(Rota)`.
    - `OnAfterRenderAsync`, em qualquer desenho com `_pedidoDeSenha`:
      - sem `_ator` ou com `!PaginaMontada`, descarta o pedido se o ator já foi consultado e não veio;
      - senão, zera o pedido, faz
        `Navegacao.NavigateTo("/" + AberturaDaMinhaSenha.SemOPedido(Rota), replace: true)`,
        chama `AbrirMinhaSenha(null)` e `StateHasChanged()`.
    - O ator "já consultado" é o fim do `OnInitializedAsync`.
  - **`AoNavegar`**, antes do que existe:
    - se o caminho mudou e `_senhaAberta`, `_senhaAberta = false` e `_voltaDaSenha = null`, sem foco;
    - depois, se `AberturaDaMinhaSenha.Pede` no endereço novo, `_pedidoDeSenha = true` e
      `InvokeAsync(StateHasChanged)`.
  - **O comentário do topo** cita o modal de senha e os cinco pontos.
- [ ] **Passo 5: rodar e ver passar.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~MainLayoutInterativoTests|FullyQualifiedName~ComponentesDoDesignSystemTests|FullyQualifiedName~InicioWebTests|FullyQualifiedName~LayoutWebTests|FullyQualifiedName~AgendaWebTests|FullyQualifiedName~PortalDoClienteWebTests|FullyQualifiedName~SolicitacoesWebTests|FullyQualifiedName~TelasNoDesignSystemTests"`.
  Esperado: PASS. Os destinos `"/minha-senha"` de `PortalDoClienteWebTests` e `SolicitacoesWebTests` (linhas 133 a 137)
  não mudam.
- [ ] **Passo 6: commit.** `feat(web): Minha senha abre em diálogo pelos cinco links do layout, e o pedido de abrir pelo endereço`.

---

### Tarefa 6: emendas às specs e constituição

**Arquivos:**
- Modificar:
  - `docs/superpowers/specs/2026-10-10-migracao-para-o-design-system-design.md`;
  - `docs/superpowers/specs/2026-11-12-barra-de-acoes-como-rodape-design.md`;
  - `docs/superpowers/specs/2026-10-08-portal-do-cliente-design.md`;
  - `docs/superpowers/specs/2026-12-14-situacoes-da-atividade-design.md`;
  - `docs/superpowers/specs/2026-12-14-responsaveis-e-revisor-na-ficha-design.md`;
  - `docs/principios-da-aplicacao.md`.

- [ ] **Passo 1: aplicar as emendas da spec, seção 13**, uma a uma, com a nota "(emenda de 2026-12-14, issue #15)".
  - Procure cada trecho pelo texto citado, porque as linhas mudaram com a #7 e a #10.
  - A emenda da linha 789 da migração segue a decisão B, com o texto da spec.
- [ ] **Passo 2: `docs/principios-da-aplicacao.md`.**
  - Se houver lista de telas em modal, entram devolver, reabrir e Minha senha.
  - Se não houver, o arquivo não muda: princípio novo só o usuário declara.
- [ ] **Passo 3: conferir.**
  - `Select-String -Path docs\superpowers\specs\*.md -Pattern "issue #15"` mostra ao menos uma emenda em cada um dos
    cinco arquivos.
  - Nenhum trecho dos cinco arquivos ainda descreve devolver, reabrir ou Minha senha como tela sem a nota.
- [ ] **Passo 4: commit.** `docs: emendas das specs para devolver, reabrir e Minha senha em diálogo (#15)`.

---

### Tarefa 7: suíte inteira e conferência no navegador

**Arquivos:** nenhum, salvo correções que a suíte ou o navegador mostrarem. Cada correção é um commit próprio.

- [ ] **Passo 1: suíte inteira.** `dotnet build -m:1`, depois `dotnet test --no-build`. Esperado: tudo verde.
  - Se a máquina reiniciar no meio, rode de novo por projeto (`dotnet test tests/AtividadesJuridicas.UnitTests
    --no-build`, depois o de integração).
- [ ] **Passo 2: varreduras.** Com o `Grep`, em `src/AtividadesJuridicas.Web`:
  - `Rota("devolver")`, `Rota("reabrir")` e `href="/minha-senha"` sem `aria-haspopup` não aparecem;
  - `NavLink href="/minha-senha"` não aparece.
- [ ] **Passo 3: navegador.** Suba o ambiente descartável como manda a memória do projeto ("Verificação no navegador
  em ambiente descartável"), sem tocar nos contêineres `atividades-testes-*`. Percorra a spec, seção 15, nas três
  larguras.
  - Os itens de aparelho (teclado virtual, voltar do Android, gerenciador de senhas, queda e reconexão) vão num
    celular de verdade.
  - Sem celular, registre os itens que ficaram de fora no relatório da tarefa.
- [ ] **Passo 4: relatório.** O que foi conferido, o que divergiu, as correções feitas (com os hashes) e o que ficou
  para o dono do produto.
