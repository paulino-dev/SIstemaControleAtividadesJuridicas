# Responsáveis e revisor na ficha da atividade — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** o quadro "Responsáveis" da ficha da atividade passa a ser editado no lugar, com:

- pessoas, direcionamentos e revisor;
- a data de entrega, quando a atividade não tem;
- Salvar e Cancelar dentro do quadro.

Os botões "Responsáveis" e "Trocar revisor" saem da faixa de ações da ficha e do "Mais ações", e a tela
`/atividades/{id}/responsaveis` deixa de existir.

**Arquitetura:**

- Um componente novo, `Components/Atividades/ResponsaveisDaAtividade.razor`, no molde de `ComentariosDaAtividade` e
  `DocumentosDaAtividade`. Ele recebe a atividade, relê ao abrir a edição e conversa com a ficha por callbacks.
- A ficha desenha o quadro uma vez só e trava as outras ações enquanto a edição está aberta.
- O domínio e o caso de uso de definir responsáveis aceitam a data de entrega opcional, gravada na mesma operação.

**Tecnologia:** .NET 10, Blazor (Interactive Server), bUnit, xUnit, FluentAssertions, EF Core e PostgreSQL.

**Spec:** `docs/superpowers/specs/2026-12-14-responsaveis-e-revisor-na-ficha-design.md`. Leia a spec inteira antes da
Tarefa 1. Este plano cita as seções dela em vez de repetir o texto.

## Pré-requisito: a #7 no main

A #7 (`docs/superpowers/specs/2026-12-14-situacoes-da-atividade-design.md`) precisa estar no `main` antes da Tarefa 1.
Antes de começar:

```powershell
git -C <worktree> fetch
git -C <worktree> rebase main
git -C <worktree> log --oneline -15
```

Confirme no código que a #7 entrou:

- `StatusAtividade.EmAndamento` existe;
- `AcoesDaAtividade` tem `Suspender`, `Retomar`, `Cancelar` e `Reativar`;
- a ficha tem Suspender e "Cancelar atividade" na faixa.

Se a #7 não estiver no `main`, **pare e avise o coordenador**. Os números de linha deste plano são do `main` em
`50d75b5` e vão ter mudado com a #7: procure pelo nome do membro.

## Restrições globais

- **Comandos:** um por vez e nunca em paralelo, porque a máquina reinicia com carga.
  - `dotnet build -m:1`
  - `dotnet test --no-build --filter "FullyQualifiedName~<Classe>"`
  - A suíte inteira só na Tarefa 9.
- **Design system:**
  - Nenhuma classe CSS nova. `wwwroot/css/tokens.css` e `wwwroot/css/componentes.css` não se editam (spec, seção 9).
  - Se faltar classe, **pare**: ela entra antes no artifact do design system.
- **Marcação:** só classes `aj-`. Nenhum `button`, `input`, `select` ou `textarea` sem classe. Isso é a trava de
  `TelasNoDesignSystemTests`.
- **Textos exatos** (copiados da spec):
  - **Botões e rótulos:** "Alterar", "Trocar revisor", "Escolher responsáveis", "Salvar responsáveis" (no celular,
    "Salvar"), "Cancelar", "Fechar", "Recarregar", "Revisor:".
  - **Validações da Web:**
    - "A atividade precisa de ao menos um responsável."
    - "Informe a data de entrega."
    - "Escolha o revisor."
    - "Escolha o novo revisor."
  - **Revisor travado:**
    - "O revisor é o único responsável da Diretoria." (ajuda do seletor travado);
    - "O revisor é o único responsável da Diretoria e não pode ser outro." (modo só revisor sem troca).
  - **Ajuda do modo só revisor:**
    - "Os responsáveis não mudam enquanto a atividade aguarda revisão. Aqui só se troca o revisor." (Feita e
      Corrigida)
    - "Os responsáveis não mudam enquanto a atividade está suspensa. Aqui só se troca o revisor." (Suspensa)
  - **Ajuda da edição completa:** "Marque quem é responsável e escreva o direcionamento de cada um. Quem está
    desmarcado deixa de ser responsável."
  - **Avisos da ficha:**
    - "Esta atividade não permite mais essa ação."
    - "Responsáveis salvos."
    - "Revisor alterado."
  - **Domínio:** "A data de entrega já está definida. Para mudá-la, use Editar."
- **Commits:** mensagens em português no estilo do `git log`, terminando com
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Rode `git branch --show-current` antes de cada commit.
  Sem push.

## Foco da revisão

Os casos que os testes de cada tarefa já fixam, mas que mais provavelmente escapam:

1. **A versão gravada é a da releitura ao abrir, não a da carga da ficha.** Uma parte concluída entre a carga e a
   abertura não pode virar conflito (teste na Tarefa 5).
2. **Destravar o revisor depois de travar** volta à última escolha livre; sem ela, ao atual; sem ele, a "Selecione…".
   Ninguém deve perder a escolha por marcar e desmarcar um diretor (Tarefa 4).
3. **Abertura automática e "Tentar de novo".** Se a primeira carga falha, a abertura acontece depois do "Tentar de
   novo" que der certo. F5 não reabre (Tarefa 7).
4. **Links da faixa travados não navegam:** sem `href` e com `aria-disabled="true"`. Um link travado que ainda
   navegasse levaria a pessoa embora com a marcação sem salvar (Tarefa 6).
5. **Recusa do domínio com a data informada não grava a data sozinha** (Tarefa 1).

## Mapa de arquivos

| Arquivo | O que muda |
|---|---|
| `src/AtividadesJuridicas.Domain/Atividades/Atividade.cs` | `DefinirResponsaveis` com `dataEntrega` |
| `src/AtividadesJuridicas.Application/Atividades/DefinirResponsaveisDaAtividade.cs` | `DataEntrega` no record e no manipulador |
| `src/AtividadesJuridicas.Web/Components/Layout/MenuDeAcoes.razor` | Parâmetro `Desabilitado` |
| `src/AtividadesJuridicas.Web/Components/Atividades/ResponsaveisDaAtividade.razor` | **Novo:** o quadro, fechado e aberto |
| `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFicha.razor` | O quadro uma vez só, a faixa sem os dois botões, as travas e a abertura automática |
| `src/AtividadesJuridicas.Web/Infra/Recados.cs` | `Recado.AbrirResponsaveis` |
| `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFormulario.razor` | A atividade nova deixa o recado com `AbrirResponsaveis` |
| `src/AtividadesJuridicas.Web/Components/Pages/AtividadeResponsaveis.razor` | Só redireciona para a ficha |
| `tests/AtividadesJuridicas.UnitTests/Domain/AtividadeTests.cs` | Testes da data no domínio |
| `tests/AtividadesJuridicas.UnitTests/Application/AtividadesTests.cs` | Teste do repasse da data |
| `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` | `Migradas` com o componente novo |
| `tests/AtividadesJuridicas.IntegrationTests/MenuDeAcoesInterativoTests.cs` | `Desabilitado` |
| `tests/AtividadesJuridicas.IntegrationTests/ResponsaveisDaAtividadeInterativosTests.cs` | **Novo:** o componente sozinho |
| `tests/AtividadesJuridicas.IntegrationTests/AtividadeFichaInterativaTests.cs` e `AtividadeFichaWebTests.cs` | A ficha com o quadro novo |
| `tests/AtividadesJuridicas.IntegrationTests/AtividadeResponsaveisInterativosTests.cs` e `AtividadeResponsaveisWebTests.cs` | Viram testes do redirecionamento |
| Três specs antigas | Emendas da spec, seção 12 |

---

### Tarefa 1: domínio — a data de entrega gravada com os responsáveis

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Domain/Atividades/Atividade.cs` (método `DefinirResponsaveis`)
- Testar: `tests/AtividadesJuridicas.UnitTests/Domain/AtividadeTests.cs`

**Interfaces:**
- Produz:
  ```csharp
  public AlteracaoDeResponsaveis DefinirResponsaveis(
      IReadOnlyCollection<ResponsavelInformado> responsaveis, PessoaDaAtividade? revisor, DateTime agoraUtc,
      Guid? atorId, DateOnly? dataEntrega = null)
  ```
- Constante pública: `Atividade.DataDeEntregaJaDefinida = "A data de entrega já está definida. Para mudá-la, use Editar."`

- [ ] **Passo 1: escrever os testes que falham.** Use os auxiliares do arquivo: `Nova(semEntrega: true)`, `R`,
  `_diana`, `_pedro` e `T0`.

  ```csharp
  [Fact] public void Definir_responsaveis_com_a_data_grava_a_data_e_leva_a_em_andamento()
  // Nova(semEntrega: true); DefinirResponsaveis([R(_pedro)], _diana, T0.AddMinutes(1), _diana.UsuarioId, new DateOnly(2026, 11, 3))
  // => DataEntrega == 2026-11-03; Status == EmAndamento; histórico termina em Criada → EmAndamento

  [Fact] public void Data_informada_sem_responsaveis_e_gravada_e_a_atividade_continua_criada()
  // Nova(semEntrega: true); DefinirResponsaveis([], null, ..., dataEntrega: 2026-11-03)
  // => DataEntrega == 2026-11-03; Status == Criada

  [Fact] public void Data_informada_com_a_atividade_ja_com_data_e_recusada()
  // Nova() (já tem Entrega); DefinirResponsaveis([R(_pedro)], _diana, ..., dataEntrega: 2026-11-03)
  // => ExcecaoDeDominio com Atividade.DataDeEntregaJaDefinida; DataEntrega == Entrega; Status == Criada; Responsaveis vazio

  [Fact] public void Recusa_por_outro_motivo_nao_grava_a_data_informada()
  // Nova(semEntrega: true); DefinirResponsaveis([R(_pedro), R(_paula)], revisor: null, ..., dataEntrega: 2026-11-03)
  // => ExcecaoDeDominio "Informe o revisor da atividade."; DataEntrega == null; Responsaveis vazio
  ```

- [ ] **Passo 2:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~UnitTests.Domain.AtividadeTests"`. Esperado: não compila
  (falta o parâmetro).
- [ ] **Passo 3: implementar.**
  - Calcule a data efetiva: `dataEntrega ?? DataEntrega`.
  - A recusa `DataDeEntregaJaDefinida` (quando `dataEntrega` não é nulo e `DataEntrega` também não) vem junto com as
    outras verificações, antes de qualquer mudança.
  - A verificação "Informe a data de entrega antes de definir os responsáveis." (o texto da #7) passa a usar a data
    efetiva.
  - Atribua `DataEntrega = dataEntrega` só no bloco de mudanças, depois de todas as verificações.
- [ ] **Passo 4:** os mesmos dois comandos. Esperado: todos os testes de `AtividadeTests` passam, inclusive os que já
  existiam.
- [ ] **Passo 5: commit** — `feat(domain): definir responsáveis aceita a data de entrega da atividade que ainda não tem`.

### Tarefa 2: caso de uso — `DataEntrega` em `DefinirResponsaveisDaAtividade`

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Application/Atividades/DefinirResponsaveisDaAtividade.cs`
- Testar: `tests/AtividadesJuridicas.UnitTests/Application/AtividadesTests.cs`

**Interfaces:**
- Consome: a Tarefa 1.
- Produz:
  ```csharp
  public sealed record DefinirResponsaveisDaAtividade(
      Guid Id, IReadOnlyList<ResponsavelEntrada> Responsaveis, Guid? RevisorId, uint? VersaoEsperada = null,
      DateOnly? DataEntrega = null) : IRequisicao<Resultado>;
  ```

- [ ] **Passo 1: escrever os testes que falham.** Use os auxiliares `Salvar(..., semEntrega: true)` e `_c`; acrescente
  ao auxiliar `Definir` um parâmetro opcional `DateOnly? entrega = null`.

  ```csharp
  [Fact] public async Task Definir_responsaveis_grava_a_data_de_entrega_informada()
  // atividade sem data; Definir(Diana, id, Diana.Id, entrega: 2026-11-03, (_pedro, null))
  // => Sucesso; atividade.DataEntrega == 2026-11-03; Status == EmAndamento

  [Fact] public async Task Versao_diferente_recusa_antes_de_olhar_a_data()
  // VersaoEsperada errada + DataEntrega => TipoErro.Conflito; DataEntrega continua nula
  ```

- [ ] **Passo 2:** build, depois
  `dotnet test --no-build --filter "FullyQualifiedName~UnitTests.Application.AtividadesTests"`. Esperado: falha de
  compilação.
- [ ] **Passo 3: implementar.** O manipulador repassa `requisicao.DataEntrega` como `dataEntrega:` ao domínio. Nada
  mais muda: a auditoria de alterações já registra `DataEntrega`.
- [ ] **Passo 4:** os mesmos comandos. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(app): definir responsáveis leva a data de entrega junto`.

### Tarefa 3: `MenuDeAcoes` com `Desabilitado`

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Web/Components/Layout/MenuDeAcoes.razor`
- Testar: `tests/AtividadesJuridicas.IntegrationTests/MenuDeAcoesInterativoTests.cs`

**Interfaces:**
- Produz: `[Parameter] public bool Desabilitado { get; set; }`. Com ele, o botão de três pontos tem `disabled`, o
  clique não abre, e um menu aberto fecha.

- [ ] **Passo 1: escrever o teste.**
  `Desabilitado_trava_o_botao_e_nao_abre_a_lista`: com `Desabilitado = true`, o botão `[aria-label=...]` tem o
  atributo `disabled`, e a `.aj-menu-acoes__lista` continua `hidden` depois de `Click()`.
- [ ] **Passo 2:** build, depois `dotnet test --no-build --filter "FullyQualifiedName~MenuDeAcoesInterativoTests"`.
  Esperado: FAIL.
- [ ] **Passo 3: implementar.** `disabled="@Desabilitado"` no gatilho, e `Alternar` não faz nada quando desabilitado.
  Em `OnParametersSet`, um `Desabilitado` que passa a verdadeiro fecha um menu aberto.
- [ ] **Passo 4:** o mesmo comando. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(web): menu de ações pode ficar desabilitado`.

### Tarefa 4: componente `ResponsaveisDaAtividade` — leitura, abrir e formulário

O comportamento desta tarefa está na spec, seções 6 e 7, nas partes "O quadro fechado", "O quadro aberto: edição
completa" e "Abrir pelo botão".

**Arquivos:**
- Criar: `src/AtividadesJuridicas.Web/Components/Atividades/ResponsaveisDaAtividade.razor`
- Criar: `tests/AtividadesJuridicas.IntegrationTests/ResponsaveisDaAtividadeInterativosTests.cs` (classe
  `ResponsaveisDaAtividadeInterativosTests : TelaInterativa`)
- Modificar: `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs` (acrescentar
  `"Components/Atividades/ResponsaveisDaAtividade.razor"` a `Migradas`, em ordem alfabética)

**Interfaces** (usadas pelas Tarefas 5 a 7):

```csharp
[Parameter, EditorRequired] public AtividadeDetalhe Atividade { get; set; }
[Parameter] public bool AbrirAoMostrar { get; set; }        // abre a edição completa em OnInitializedAsync (Tarefa 7)
[Parameter] public bool Bloqueado { get; set; }             // desabilita o botão de abrir (confirmação aberta na ficha)
[Parameter] public EventCallback<bool> AoMudarEdicao { get; set; }        // true ao começar a abrir; false ao fechar
[Parameter] public EventCallback AoLimparAvisos { get; set; }             // abertura pelo botão e envio
[Parameter] public EventCallback<AtividadeDetalhe> AoReler { get; set; }  // a releitura trouxe a atividade
[Parameter] public EventCallback AoNaoPermitirMais { get; set; }          // a relida não permite a ação aberta
[Parameter] public EventCallback<string> AoGravar { get; set; }           // "Responsáveis salvos." / "Revisor alterado."
[Parameter] public EventCallback OnAcessoEncerrado { get; set; }
[Parameter] public EventCallback OnAtividadeNaoEncontrada { get; set; }
```

Trocar o parâmetro `Atividade` (a ficha adota a relida por `AoReler`, ou relê depois de gravar) não fecha nem remonta
uma edição aberta. O formulário só é montado ao abrir e ao "Recarregar".

Ids fixos na marcação:

- formulário: `formulario-de-responsaveis`;
- botões de abrir: `alterar-responsaveis` (cabeçalho, tanto "Alterar" quanto "Trocar revisor") e
  `escolher-responsaveis` (vazio);
- ajuda do revisor travado: `ajuda-do-revisor`;
- erro do conjunto: `erro-dos-responsaveis`.

Seletor de foco do primeiro controle, que o componente pede a `Foco.FocarPrimeiroVisivelAsync`:

```
#formulario-de-responsaveis input:not([disabled]), #formulario-de-responsaveis select:not([disabled]), #formulario-de-responsaveis button
```

Seletor de volta ao fechar: `#alterar-responsaveis, #escolher-responsaveis`.

O formulário é um `<form id="formulario-de-responsaveis" @onsubmit="SalvarAsync" @onsubmit:preventDefault>`.
`SalvarAsync` fica vazio nesta tarefa, só com as validações da Web, e chama o servidor na Tarefa 5.

Mova de `AtividadeResponsaveis.razor` para o componente as classes `Linha` e `Formulario` e o método `Linhas`. O
`Formulario` ganha `DateOnly? DataEntrega` e `Guid? UltimaEscolhaLivre`.

- [ ] **Passo 1: escrever os testes que falham.** Leve os dados de `AtividadeResponsaveisInterativosTests` (os ids, a
  lista `Usuarios` com Otávio inativo, Ricardo indisponível e Davi diretor inativo) para o arquivo novo. Combine
  `ObterAtividade` e `ListarUsuarios` no `Despachante`.

  Quadro fechado:
  - `Com_definir_responsaveis_o_cabecalho_tem_alterar`: `#alterar-responsaveis` com o texto "Alterar".
  - `So_com_trocar_revisor_o_cabecalho_tem_trocar_revisor`: o texto "Trocar revisor".
  - `Sem_as_duas_acoes_o_quadro_nao_tem_botao`: nenhum `button` no quadro.
  - `Vazio_com_definir_responsaveis_mostra_escolher_e_nao_alterar`: `.aj-estado-lista` com "Nenhum responsável." e
    `#escolher-responsaveis`; não há `#alterar-responsaveis`.
  - `Pe_do_quadro_mostra_o_revisor`: `p.aj-ajuda` com o texto "Revisor: Marina Couto" e `strong` "Marina Couto".
    Sem revisor, "Revisor: —".

  Abrir:
  - `Abrir_rele_a_atividade_e_lista_os_usuarios`: depois do clique, `Despachante.Recebidas` tem `ObterAtividade` e
    `ListarUsuarios`. `AoReler` recebe a relida, e `AoMudarEdicao` recebe `true` e depois nada.
  - `Enquanto_carrega_mostra_carregando`: com `RespondeDepois` em `ListarUsuarios`, aparece
    `p.aj-subtitulo[role=status]` "Carregando…".
  - `Aberto_some_o_botao_e_a_linha_do_revisor`.
  - `Opcoes_seguem_a_ordem_e_as_notas_da_tela_antiga`: as mesmas asserções do teste que existe hoje em
    `AtividadeResponsaveisInterativosTests` para as linhas.
  - `Campo_de_data_aparece_so_sem_data`: com `DataEntrega` nulo, existe
    `#formulario-de-responsaveis input[type=date].aj-campo`; com data, não existe.
  - `Relida_sem_a_acao_nao_abre_e_avisa`: a releitura vem sem `DefinirResponsaveis` nem `TrocarRevisor`. A edição
    não abre, `AoNaoPermitirMais` é chamado e `AoMudarEdicao(false)` vem depois.
  - `Falha_ao_listar_usuarios_mostra_tentar_de_novo_e_cancelar`.
  - `Acesso_negado_na_releitura_chama_o_encerramento`.
  - `Nao_encontrada_na_releitura_chama_a_atividade_sumida`.
  - `Abrir_pelo_botao_limpa_os_avisos_e_foca_o_primeiro_controle`: `AoLimparAvisos` foi chamado, e
    `UltimoSeletorFocado()` é o seletor do primeiro controle.
  - `Cancelar_fecha_e_devolve_o_foco_ao_botao`: o último seletor focado é
    `#alterar-responsaveis, #escolher-responsaveis`, e `AoMudarEdicao(false)` é chamado.
  - `Bloqueado_desabilita_o_botao_de_abrir`.

  Revisor:
  - `Revisor_comeca_no_atual_ou_em_selecione`: o atual se ele é opção; um diretor inativo ou sem revisor dá
    "Selecione…".
  - `Um_diretor_marcado_trava_o_seletor_com_a_ajuda`: `select[disabled]` com o valor dele, `aria-describedby` igual a
    `ajuda-do-revisor`, e a ajuda "O revisor é o único responsável da Diretoria.".
  - `Destravar_volta_a_ultima_escolha_livre_depois_ao_atual_depois_a_selecione`. Três cenários na mesma atividade com
    revisor atual Helena:
    - escolhe Marina livre, trava marcando Helena, desmarca: volta Marina;
    - sem escolha livre: volta Helena;
    - com Helena inativa na lista: "Selecione…".

  Validações (cliques em Salvar que não chamam o servidor):
  - `Ninguem_marcado_fora_de_criada_mostra_a_mensagem_no_conjunto`: `fieldset[aria-invalid=true]`, `#erro-dos-responsaveis`
    com "A atividade precisa de ao menos um responsável." e nenhuma `DefinirResponsaveisDaAtividade` recebida.
  - `Sem_data_com_alguem_marcado_pede_a_data`: "Informe a data de entrega.".
  - `Revisor_livre_vazio_com_alguem_marcado_pede_o_revisor`: "Escolha o revisor.".

- [ ] **Passo 2:** build, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ResponsaveisDaAtividadeInterativosTests|FullyQualifiedName~TelasNoDesignSystemTests"`.
  Esperado: FAIL.
- [ ] **Passo 3: implementar o componente** pela marcação da spec, seção 6. As regras que o teste não fecha:
  - "Diretor ativo" é `UsuarioResumo` com `Ativo && TipoPerfil == TipoPerfil.Diretoria`, entre as linhas marcadas.
    Responsáveis fora da lista nunca contam.
  - `UltimaEscolhaLivre` é gravada no `@onchange` do seletor livre.
  - O seletor do revisor é desenhado com `value` calculado, não com `@bind`, porque o valor mostrado depende da trava.
  - O botão de enviar mostra "Salvar responsáveis" em `span.aj-desktop-tablet` e "Salvar" em `span.aj-so-mobile`.
- [ ] **Passo 4:** os mesmos comandos. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(web): quadro de responsáveis que abre a edição no lugar`.

### Tarefa 5: componente — salvar e os desfechos

Cobre a spec, seção 7, partes "Salvar" e "Cancelar e fechar".

**Arquivos:**
- Modificar: `ResponsaveisDaAtividade.razor`
- Testar: `ResponsaveisDaAtividadeInterativosTests.cs`

**Interfaces:**
- Consome: a Tarefa 2 (`DefinirResponsaveisDaAtividade` com `DataEntrega`) e a Tarefa 4.
- Produz: `AoGravar("Responsáveis salvos.")` no sucesso, depois `AoMudarEdicao(false)`.

- [ ] **Passo 1: escrever os testes que falham.**
  - `Salvar_envia_os_marcados_aparados_o_revisor_a_versao_da_releitura_e_a_data`:
    - a carga da ficha tem versão 7 e a releitura, versão 9;
    - a requisição tem `VersaoEsperada == 9`;
    - o direcionamento " Redigir " vai como "Redigir", e o vazio vai nulo;
    - `DataEntrega` vai com o valor digitado;
    - `RevisorId` é o escolhido.
  - `Sem_campo_de_data_a_data_vai_nula`.
  - `Ninguem_marcado_em_criada_com_selecione_envia_revisor_nulo`.
  - `Revisor_travado_vai_como_revisor`.
  - `Sucesso_chama_ao_gravar_e_fecha`.
  - `Clique_duplo_em_salvar_envia_uma_vez`: com `RespondeDepois`, há dois cliques e uma só requisição; os campos ficam
    `disabled` enquanto espera.
  - `Validacao_do_servidor_mostra_o_aviso_no_quadro_com_foco_e_mantem_a_marcacao`:
    - `.aj-painel--responsaveis [role=alert]` com a mensagem;
    - o mesmo `Aviso` com `Revelar`: confira o pedido de foco pelo `UltimoFocoPedido()`, como fazem os testes de
      `Aviso`;
    - as caixas continuam marcadas.
  - `Segunda_recusa_com_a_mesma_mensagem_revela_de_novo`: a chave muda.
  - `Conflito_mostra_recarregar_que_rele_descarta_a_marcacao_e_remonta`:
    - recusa `TipoErro.Conflito`;
    - o aviso tem o botão "Recarregar";
    - o clique relê (mais uma `ObterAtividade` e mais uma `ListarUsuarios`);
    - as caixas voltam ao estado da relida;
    - a próxima gravação leva a versão nova;
    - o foco vai ao primeiro controle.
  - `Acesso_negado_ao_salvar_chama_o_encerramento`.
  - `Nao_encontrada_ao_salvar_fecha_e_chama_a_atividade_sumida`.
  - `Enviar_limpa_os_avisos`: `AoLimparAvisos` é chamado no envio.
- [ ] **Passo 2:** build e o filtro da classe. Esperado: FAIL.
- [ ] **Passo 3: implementar `SalvarAsync`.**
  - Guarda contra clique duplo com `_salvando`.
  - Validações na ordem da spec (seção 7, "Salvar").
  - A requisição.
  - O tratamento de cada `TipoErro`, no molde de `AtividadeResponsaveis.SalvarAsync`.
  - "Recarregar" reaproveita o método de abrir da Tarefa 4.
- [ ] **Passo 4:** o mesmo comando. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(web): salvar responsáveis no quadro, com releitura no conflito`.

### Tarefa 6: modo só revisor

Cobre a spec, seção 6, parte "O quadro aberto: só o revisor".

**Arquivos:**
- Modificar: `ResponsaveisDaAtividade.razor`
- Testar: `ResponsaveisDaAtividadeInterativosTests.cs`

**Interfaces:**
- Produz: `AoGravar("Revisor alterado.")`.

- [ ] **Passo 1: escrever os testes que falham.**
  - `So_revisor_mostra_a_ajuda_da_situacao`: Feita e Corrigida dão o texto "aguarda revisão"; `StatusAtividade.Suspensa`
    dá o texto "está suspensa".
  - `So_revisor_lista_os_responsaveis_sem_caixas`.
  - `So_revisor_envia_trocar_revisor_com_a_versao_da_releitura`: `TrocarRevisorDaAtividade(Id, revisor, 9)`.
  - `So_revisor_com_selecione_pede_o_novo_revisor`: "Escolha o novo revisor." e nada enviado.
  - `Sem_troca_possivel_mostra_a_explicacao_e_so_fechar`: com um único responsável que é diretor ativo, não há
    `select` nem botão de enviar, aparece o texto "O revisor é o único responsável da Diretoria e não pode ser
    outro.", e "Fechar" fecha e devolve o foco.
- [ ] **Passo 2:** build e o filtro. Esperado: FAIL.
- [ ] **Passo 3: implementar.** O modo vem da **relida**: `TrocarRevisor && !DefinirResponsaveis`.
- [ ] **Passo 4:** o mesmo comando. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(web): troca de revisor no quadro de responsáveis`.

### Tarefa 7: a ficha — quadro uma vez só, faixa, travas e abertura automática

Cobre a spec, seções 7 (abertura automática), 8 e 9.

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFicha.razor`
- Modificar: `src/AtividadesJuridicas.Web/Infra/Recados.cs`
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeFormulario.razor` (em `GravarAsync`: só a nova
  deixa `abrirResponsaveis: true`)
- Testar: `tests/AtividadesJuridicas.IntegrationTests/AtividadeFichaInterativaTests.cs`, `AtividadeFichaWebTests.cs`
  e `AtividadeFormularioWebTests.cs` (ou o teste interativo do formulário que confere o recado)

**Interfaces:**
- Consome: as Tarefas 3 a 6.
- Produz:
  - `public sealed record Recado(string Texto, TipoDeAviso Tipo, IReadOnlyList<SobreposicaoDeAgenda>? Sobreposicoes = null, bool AbrirResponsaveis = false);`
  - `Recados.Deixar(string texto, TipoDeAviso tipo = TipoDeAviso.Sucesso, IReadOnlyList<SobreposicaoDeAgenda>? sobreposicoes = null, bool abrirResponsaveis = false)`

**Na ficha:**

- **Estado novo:**
  - `_editandoResponsaveis`, que `AoMudarEdicao` atualiza;
  - `_abrirResponsaveis`, que vem do recado na primeira carga, é zerado quando `AoMudarEdicao(true)` chega, e é zerado
    também quando o `Id` muda.
  - `CarregarAsync` e `EncerrarAcesso` zeram `_editandoResponsaveis`: o quadro sai da tela e a edição fecha junto (spec,
    seção 7, "Cancelar e fechar").
- **Travas:**
  - `private bool Travada => _ocupado || _editandoResponsaveis;`.
  - Todo `disabled="@_ocupado"` das ações passa a `Travada`.
  - Os links da faixa e da barra (Editar, Devolver, Reabrir, Retomar, Reativar, Ver solicitação, Suspender, "Cancelar
    atividade") ficam com `href="@(Travada ? null : ...)"` e `aria-disabled="@(Travada ? "true" : null)"`.
  - `MaisAcoes` passa `Desabilitado="Travada"`.
- **O componente recebe:**
  - `Bloqueado="@(_ocupado || _confirmando != Confirmacao.Nenhuma)"`;
  - `@key="a.Id"`;
  - `AbrirAoMostrar="_abrirResponsaveis"`.
- **Callbacks:**
  - `AoReler`: `_detalhe = relida`.
  - `AoNaoPermitirMais`: `_recado = new Recado("Esta atividade não permite mais essa ação.", TipoDeAviso.Atencao)`.
  - `AoLimparAvisos`: `_recado = null; _mensagem = null`.
  - `AoGravar(texto)`: relê com `RecarregarAsync` e avisa, como o fim de `ExecutarAsync`, com o "…, mas não foi
    possível atualizar a ficha.".
  - `OnAcessoEncerrado`: `EncerrarAcesso`.
  - `OnAtividadeNaoEncontrada`: `AtividadeSumiuAsync`.
- **Faixa:**
  - Saem os dois links `Rota("responsaveis")` da faixa e do `MaisAcoes`.
  - Saem `SoTrocaORevisor` e os termos dele em `TemAcaoDeCadastro`.
  - O comentário de `FaixaDeAcoes` é atualizado com a ordem nova.
- **Painéis:**
  - `PainelDeResponsaveis` sai, e o componente é desenhado uma vez, pela forma sugerida na spec, seção 9.
  - O teste `Tocar_numa_aba_mostra_o_painel_dela...` fixa a marcação da aba. Ajuste as expressões regulares dele à
    estrutura nova, sem afrouxar o que elas conferem.

- [ ] **Passo 1: escrever ou ajustar os testes.**
  - **Testes que mudam:**
    - `Cada_acao_aparece_so_com_a_sua_permissao` (o teste em `:291`): sem os casos de "Responsáveis" e "Trocar
      revisor" na faixa e no menu.
    - Os testes de origem de Produtores (`:617-661`): sem `/responsaveis`.
    - `AtividadeFichaWebTests.cs:280` e `:301`: o mesmo.
    - `Responsaveis_trazem_a_parte_concluida...` (o teste em `:144`) continua passando com o componente.
  - **Testes novos em `AtividadeFichaInterativaTests`:**
    - `Quadro_de_responsaveis_aparece_uma_vez_so`: `FindComponents<ResponsaveisDaAtividade>().Should().ContainSingle()`,
      e há um só `.aj-painel--responsaveis`.
    - `Faixa_e_mais_acoes_nao_tem_responsaveis_nem_trocar_revisor`.
    - `Com_a_edicao_aberta_as_acoes_ficam_travadas`:
      - com Concluir minha parte e Excluir disponíveis, abrir a edição deixa os botões com `disabled`, o link Editar
        sem `href` e com `aria-disabled="true"`, e o "Mais ações" desabilitado;
      - Cancelar devolve tudo.
    - `Com_a_edicao_aberta_comentarios_continuam_livres`: o botão de enviar comentário não fica `disabled`.
    - `Com_uma_confirmacao_aberta_o_botao_de_abrir_fica_desabilitado`.
    - `Abrir_pelo_botao_tira_o_recado`.
    - `Salvar_relê_a_ficha_e_avisa_responsaveis_salvos`: `.aj-aviso` de sucesso com "Responsáveis salvos.".
    - `Relida_sem_a_acao_mostra_o_aviso_de_atencao`.
    - `Recado_com_abrir_responsaveis_abre_a_edicao_sem_mover_o_foco`: `Recados.Deixar("Atividade salva.",
      abrirResponsaveis: true)` antes de desenhar. O formulário está aberto, o recado "Atividade salva." está à vista,
      e `SeletoresFocados` não tem o seletor do primeiro controle.
    - `Recado_sem_abrir_responsaveis_nao_abre`.
    - `Primeira_carga_que_falha_abre_depois_do_tentar_de_novo`: `ObterAtividade` responde por contador (falha na 1ª
      chamada e sucesso nas seguintes). Depois do "Tentar de novo", o formulário está aberto.
    - `Pedido_de_abrir_nao_passa_para_outra_atividade`: mudar o `Id` do parâmetro não abre.
  - **Formulário:** `Atividade_nova_deixa_o_recado_que_abre_os_responsaveis` e
    `Edicao_deixa_o_recado_sem_abrir_os_responsaveis`. Confira `Recados.Retirar()` depois de salvar, no teste
    interativo do formulário que já confere "Atividade salva.". A criação a partir de solicitação também deixa
    `AbrirResponsaveis`.
- [ ] **Passo 2:** build, depois
  `dotnet test --no-build --filter "FullyQualifiedName~AtividadeFicha|FullyQualifiedName~AtividadeFormulario"`.
  Esperado: FAIL nos novos.
- [ ] **Passo 3: implementar** conforme a lista "Na ficha" acima.
- [ ] **Passo 4:** os mesmos comandos, e também `--filter "FullyQualifiedName~ResponsaveisDaAtividade"`. Esperado:
  PASS.
- [ ] **Passo 5: commit** — `feat(web): a ficha da atividade escolhe responsáveis e revisor no próprio quadro`.

### Tarefa 8: o endereço antigo redireciona

**Arquivos:**
- Modificar: `src/AtividadesJuridicas.Web/Components/Pages/AtividadeResponsaveis.razor` (fica só a rota, os
  parâmetros `Id`, `De` e `Produtor`, e o redirecionamento)
- Modificar: `tests/AtividadesJuridicas.IntegrationTests/AtividadeResponsaveisInterativosTests.cs` e
  `AtividadeResponsaveisWebTests.cs`

- [ ] **Passo 1: substituir os testes.** Os casos que valiam para a tela já estão nas Tarefas 4 a 6; apague-os.
  - **Interativo:**
    - `Redireciona_para_a_ficha_substituindo_o_historico`: com o `BunitNavigationManager`, o último destino é
      `/atividades/{Id}` e `NavigationOptions.ReplaceHistoryEntry` é verdadeiro.
    - `Redireciona_com_a_origem_de_produtores`: `?de=produtores&produtor={id}` segue adiante.
  - **Web:**
    - `Endereco_antigo_redireciona_para_a_ficha`: a Diretoria logada recebe redirecionamento para
      `/atividades/{id}`.
    - Os testes de rota de `AutenticacaoWebTests` e `PortalDoClienteWebTests` ficam como estão e precisam passar.
- [ ] **Passo 2:** build, depois
  `dotnet test --no-build --filter "FullyQualifiedName~AtividadeResponsaveis|FullyQualifiedName~AutenticacaoWebTests|FullyQualifiedName~PortalDoClienteWebTests"`.
  Esperado: FAIL nos novos.
- [ ] **Passo 3: implementar.** Em `OnInitialized`:

  ```csharp
  Navegacao.NavigateTo(OrigemDaAtividade.Ficha(Id, De, Produtor), replace: true);
  ```

  Sem marcação. O arquivo continua em `Migradas`.
- [ ] **Passo 4:** os mesmos comandos. Esperado: PASS.
- [ ] **Passo 5: commit** — `feat(web): o endereço antigo dos responsáveis leva à ficha da atividade`.

### Tarefa 9: emendas às specs e verificação final

**Arquivos:**
- Modificar: `docs/superpowers/specs/2026-10-10-migracao-para-o-design-system-design.md` (linhas 153, 241, 271, 615,
  624, 649 e 803 do `main` de `50d75b5`; ache pelo texto)
- Modificar: `docs/superpowers/specs/2026-11-12-barra-de-acoes-como-rodape-design.md` (linha 41)
- Modificar: `docs/superpowers/specs/2026-11-13-solicitacoes-do-cliente-design.md` (linha 247; a #7 também a emenda,
  então combine as duas)

- [ ] **Passo 1:** aplicar o texto das emendas da spec, seção 12, com a nota "(emenda de 2026-12-14, issue #10)".
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: 0 erros e nenhum aviso novo.
- [ ] **Passo 3:** `dotnet test --no-build` na suíte inteira, um comando só. Esperado: tudo passa.
  - Os testes de integração precisam do PostgreSQL de testes. Se ele não estiver no ar, rode só
    `--filter "FullyQualifiedName!~Persistencia"` e diga isso no relatório.
- [ ] **Passo 4:** procurar resíduos com o Grep, cada um com o resultado esperado:
  - `Rota("responsaveis")` em `src`: nenhum;
  - `SoTrocaORevisor` em `src`: nenhum;
  - `Manter / deduzir` em `src` e `tests`: nenhum.
- [ ] **Passo 5: commit** — `docs: emendas da issue #10 às specs da migração, da barra de ações e das solicitações`.

A verificação no navegador (spec, seção 13) fica para depois do coordenador liberar o ambiente descartável. Não faz
parte deste plano.
