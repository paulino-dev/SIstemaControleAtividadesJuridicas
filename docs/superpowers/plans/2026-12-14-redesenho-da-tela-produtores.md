# Redesenho da tela Produtores — plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: use superpowers:subagent-driven-development (recomendado) ou
> superpowers:executing-plans para executar este plano tarefa a tarefa. Os passos usam caixas (`- [ ]`) para o
> acompanhamento.

**Objetivo:** `/produtores` vira a lista em largura total, e a produtividade de cada produtor ganha tela própria em
`/produtores/{id}?mes=AAAA-MM`, sem seletor de produtor.

**Arquitetura:**
- A consulta `ObterProdutividadeDoProdutor` passa a devolver também o perfil, a OAB e a situação do produtor.
- A página nova `ProdutorFicha` faz a única consulta e trata os estados com `CargaDoFormulario`.
- O `PainelDeProdutividade` vira componente de apresentação, com o Mês no cabeçalho (desktop e tablet) ou acima do
  painel (celular).
- O mês vai no endereço e volta da ficha da atividade por `OrigemDaAtividade`.
- O endereço antigo `/produtores?produtor=` redireciona.

**Tecnologia:** .NET 10, Blazor Server com pré-renderização, EF Core + PostgreSQL, xUnit + FluentAssertions +
Testcontainers, bUnit nos testes interativos.

**Spec:** `docs/superpowers/specs/2026-12-14-redesenho-da-tela-produtores-design.md`. Leia a spec inteira antes de
começar. As seções citadas abaixo têm os textos exatos.

**Quadros:** canvas "Telas Araújo Advocacia" (https://claude.ai/artifact/HzHWv1pgVXAnYHuPEYQDFj), quadros
`Produtores`, `ProdutoresTablet`, `ProdutoresMobile`, `Produtor`, `ProdutorTablet` e `ProdutorMobile`. A marcação
segue os quadros (regra de fidelidade da spec do design system), salvo o que a spec diz.

## Restrições globais

- **Comandos pesados, um por vez:** `dotnet build -m:1` e depois `dotnet test --no-build`, com `--filter` quando o
  passo indicar. A máquina reinicia sozinha com carga. Nada de dois builds ou testes em paralelo.
- **Git só pelo PowerShell** (o `git` não está no PATH do Bash). Antes de cada commit, confira que o branch é
  `produtores-redesenho`.
- **Commits** em português, no estilo do `git log`, terminando com
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push, sem merge, sem PR.
- **CSS gerado:** `wwwroot/css/componentes.css` e `tokens.css` não se editam à mão. O `componentes.css` só muda na
  Tarefa 1, por cópia inteira do `bundle.css` do design system.
- **Telas sem CSS próprio:** nenhum `style=`, nenhum `<style>`, nenhuma classe fora do prefixo `aj-`. É a trava
  `TelasNoDesignSystemTests`.
- **Dados na Web** só pelo `IDespachante`.
- **Textos visíveis** são os da spec, com acentuação:
  - "Ver produtividade" e "Ver produtividade de {nome}";
  - "Produtividade";
  - "Produtor não encontrado." e "Acesso negado.";
  - "Produtor" e "Produtores";
  - "{Perfil} · OAB {número} · Ativo" e "{Perfil} · sem OAB · Inativo";
  - "Produtividade: atividades concluídas no mês em que a pessoa é responsável, separadas por complexidade.".
- **Ambientes proibidos:** nunca usar nem alterar o compose `atividades-testes` (porta 5133) nem o banco da porta
  5544.

## Foco da revisão

1. **Mês do endereço no limite:**
   - `?mes=` do mês corrente, do mês seguinte e de `9999-12` mostram o corrente, sem exceção;
   - `?mes=2026-1` e `?mes=2026-13` mostram o corrente;
   - um mês muito antigo (`2000-01`) mostra zeros, e o seletor vai até ele.

   Testes na Tarefa 2 (função pura) e na 6 (tela).
2. **Troca de produtor na mesma instância da página** (voltar do navegador de `/produtores/A` para `/produtores/B`):
   - nada do produtor anterior aparece enquanto o novo carrega;
   - uma resposta atrasada do anterior é descartada.

   Teste na Tarefa 6.
3. **Endereço antigo com texto quase guid** (`?produtor= {guid} `, maiúsculas, sem hífens): o
   `Guid.TryParse` decide. O redirecionamento leva o guid normalizado, e nenhuma consulta roda antes. Teste na
   Tarefa 5.
4. **`mes` estranho atravessando as telas de ação** (`&mes=<script>`, `&mes=2026-10&mes=2026-11`): o estranho é
   descartado, e o voltar nunca leva texto cru ao endereço. Teste na Tarefa 3.
5. **Acesso retirado no meio** (o diretor vira Produção entre a abertura e a troca de mês): a tela inteira dá
   lugar a "Acesso negado.", e os números somem. Teste na Tarefa 6.

---

## Estrutura de arquivos

**Application**
- Modificar `src/AtividadesJuridicas.Application/Atividades/PortasDeAtividades.cs`: o record `ProdutividadeDoProdutor`.
- Modificar `src/AtividadesJuridicas.Application/Atividades/ObterProdutividadeDoProdutor.cs`: preencher os campos novos.

**Web**
- Modificar `Components/Produtores/RotulosDeProdutividade.cs`:
  - entram `MesDoEndereco`, `Identificacao`, `Contexto` e `EnderecoDoProdutor`;
  - sai `Titulo`.
- Modificar `Components/Atividades/OrigemDaAtividade.cs`: o `mes`, e o voltar da ficha.
- Modificar as telas da ficha e de ação, que levam o `mes`:
  - `Components/Pages/AtividadeFicha.razor`;
  - `Components/Pages/AtividadeFormulario.razor`;
  - `Components/Pages/AtividadeResponsaveis.razor`;
  - `Components/Pages/AtividadeDevolver.razor`;
  - `Components/Pages/AtividadeReabrir.razor`;
  - `Components/Atividades/MotivoComResponsaveis.razor`;
  - `Components/Atividades/CabecalhoDaAtividade.razor`, só o comentário.
- Reescrever `Components/Pages/Produtores.razor`: a lista e o redirecionamento.
- Criar `Components/Pages/ProdutorFicha.razor`: a tela do produtor.
- Reescrever `Components/Produtores/PainelDeProdutividade.razor`: a apresentação.
- Modificar `Components/Layout/FocoNoTitulo.razor`, só o comentário.
- Modificar `wwwroot/css/componentes.css`, só na Tarefa 1, por cópia.

**Testes**
- `tests/AtividadesJuridicas.IntegrationTests/ProdutividadeTests.cs`: a Application.
- `tests/AtividadesJuridicas.IntegrationTests/ProdutoresWebTests.cs`: `RotulosDeProdutividadeTests`, a lista, a tela
  do produtor e o painel.
- `tests/AtividadesJuridicas.IntegrationTests/TelasPurasTests.cs`: `RotasDoClienteTests`, mais a classe nova
  `OrigemDaAtividadeTests`.
- A ficha e as telas de ação:
  - `AtividadeFichaWebTests.cs`;
  - `AtividadeFichaInterativaTests.cs`;
  - `AtividadeFormularioInterativoTests.cs`;
  - `AtividadeResponsaveisInterativosTests.cs`;
  - `AtividadeDevolucaoInterativaTests.cs`.
- As travas de rota: `PortalDoClienteWebTests.cs` e `LayoutWebTests.cs`.
- `tests/AtividadesJuridicas.UnitTests/TelasNoDesignSystemTests.cs`.

**Docs:** as três specs emendadas (Tarefa 7).

---

### Tarefa 1: preparação — `main` com #9 e #7, e o `componentes.css` igual ao design system

**Arquivos:** modificar `src/AtividadesJuridicas.Web/wwwroot/css/componentes.css`.

- [ ] **Passo 1: confira a ordem de entrada.**
  - Rode `git fetch origin`.
  - Em `git log origin/main --oneline -40`, confirme que as entregas #9 e #7 já entraram (spec, seção 9).
  - Na dúvida, ou se faltar alguma, **pare** e pergunte ao coordenador.
- [ ] **Passo 2: rebase do branch sobre a `origin/main`.** O branch só tem a spec e este plano. Esperado: sem
  conflito.
- [ ] **Passo 3: leia o `bundle.css` vivo do artifact do design system.**
  - Use `read_shared_artifact`, slug `7a91a416-facf-400d-a433-a87462b3c7c1`, `path`
    `project/components/bundle.css`, `artifact_title` "Araújo Advocacia".
  - Leia em partes com `offset` e `limit` e grave o texto, sem a etiqueta que a ferramenta põe em volta, em
    `<scratchpad>/bundle.css`.
  - Anote a versão (`version`) da resposta.
- [ ] **Passo 4: compare, ignorando o fim de linha.**
  - No Bash: `diff <(tr -d '\r' < <scratchpad>/bundle.css) <(tr -d '\r' < src/AtividadesJuridicas.Web/wwwroot/css/componentes.css)`.
  - Esperado: só o bloco "Produtores (redesenho de dez/2026)", ou seja, o comentário de cabeçalho, as duas linhas de
    comentário e `.aj-painel__botoes--centralizados{align-items:center}`.
  - Qualquer outra diferença é de outra frente: **pare** e leve o `diff` ao coordenador.
- [ ] **Passo 5: copie o arquivo inteiro** para `componentes.css`, com o fim de linha CRLF do arquivo de hoje.
  - Depois, `git diff --stat`: só esse arquivo, e só as linhas do bloco.
- [ ] **Passo 6: teste.** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ComponentesCss|FullyQualifiedName~AppCss"`. Esperado: passa.
- [ ] **Passo 7: commit.** Mensagem: `style(web): componentes.css igual ao design system (aj-painel__botoes--centralizados)`.
  No corpo do commit, registre a versão do artifact anotada no Passo 3.

### Tarefa 2: a consulta devolve o produtor; rótulos da tela

**Arquivos:**
- `PortasDeAtividades.cs`
- `ObterProdutividadeDoProdutor.cs`
- `RotulosDeProdutividade.cs`
- `ProdutividadeTests.cs`
- `ProdutoresWebTests.cs`, na classe `RotulosDeProdutividadeTests`

**Interfaces (produz):**
- O record:

  ```csharp
  public sealed record ProdutividadeDoProdutor(
      Guid ProdutorId, string ProdutorNome, string PerfilNome, string? NumeroOab, bool Ativo,
      IReadOnlyList<GrupoDeComplexidade> Grupos, DateTime? PrimeiraConclusaoEm)
  ```

- `RotulosDeProdutividade.MesDoEndereco(string? chave, DateOnly hoje) : DateOnly`:
  - devolve o primeiro dia do mês da chave quando `TentarLer` aceita e o mês não passa de `MesDe(hoje)`;
  - senão, devolve `MesDe(hoje)`.
- `RotulosDeProdutividade.Identificacao(string perfilNome, string? numeroOab) : string`: "Produção · sem OAB" ou
  "Advogados · OAB AL 00001". OAB em branco conta como sem OAB.
- `RotulosDeProdutividade.Contexto(string perfilNome, string? numeroOab, bool ativo) : string`: `Identificacao`
  mais " · Ativo" ou " · Inativo".
- `RotulosDeProdutividade.EnderecoDoProdutor(Guid produtorId, DateOnly? mes) : string`: `/produtores/{id}`, ou
  `/produtores/{id}?mes=AAAA-MM` pela `Chave`.
- Sai `RotulosDeProdutividade.Titulo`.

- [ ] **Passo 1: testes.**
  - `ProdutividadeTests.Traz_o_perfil_a_oab_e_a_situacao_do_produtor`:
    - um produtor de Produção criado com OAB `"AL 12345"`: o resultado traz `PerfilNome` igual ao nome do perfil,
      `NumeroOab == "AL 12345"` e `Ativo == true`;
    - o mesmo produtor inativado (`DefinirAtivoUsuario(id, false)`): `Ativo == false`;
    - Pedro, sem OAB: `NumeroOab` nulo.
  - `RotulosDeProdutividadeTests`:
    - `Mes_do_endereco_aceita_mes_valido_ate_o_corrente`, com `hoje = 2026-12-14`:
      - "2026-10" dá 2026-10-01;
      - "2026-12" dá 2026-12-01;
      - "2000-01" dá 2000-01-01;
      - `null`, "", "lixo", "2026-1", "2026-13", "2027-01" e "9999-12" dão 2026-12-01.
    - `Identificacao_e_contexto`:
      - `Contexto("Produção", null, true)` é "Produção · sem OAB · Ativo";
      - `Contexto("Advogados", "AL 00001", false)` é "Advogados · OAB AL 00001 · Inativo";
      - `Identificacao("Produção", "  ")` é "Produção · sem OAB".
    - `Endereco_do_produtor`: com `null` e com 2026-10-01, nos dois formatos acima.
  - Apague `Titulo_do_painel_leva_o_nome_do_produtor`.
- [ ] **Passo 2:** `dotnet build -m:1`. Esperado: falha de compilação, pelos membros que faltam.
- [ ] **Passo 3: implemente.**
  - O manipulador preenche os campos novos com o `Usuario` e o `Perfil` que já carrega (`perfil.Nome`,
    `produtor.NumeroOab` e `produtor.Ativo`).
  - Atualize o `<summary>` do record.
  - Remova `Titulo` e ajuste o seu único uso, no painel: até a Tarefa 6, o `<h2>` do painel usa
    `$"Produtividade — {ProdutorNome}"` direto.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ProdutividadeTests|FullyQualifiedName~RotulosDeProdutividade|FullyQualifiedName~ProdutoresWebTests"`.
  Esperado: passa.
- [ ] **Passo 5: commit.** Mensagem: `feat: a consulta de produtividade traz perfil, OAB e situação do produtor; rótulos da tela do produtor`.

### Tarefa 3: o mês atravessa a ficha da atividade e as telas de ação

**Arquivos:**
- `OrigemDaAtividade.cs`
- `AtividadeFicha.razor`
- `AtividadeFormulario.razor`
- `AtividadeResponsaveis.razor`
- `AtividadeDevolver.razor`
- `AtividadeReabrir.razor`
- `MotivoComResponsaveis.razor`
- `CabecalhoDaAtividade.razor`
- Testes: `TelasPurasTests.cs`, com a classe nova `OrigemDaAtividadeTests`, e os cinco arquivos de teste da ficha e
  das ações listados na estrutura.

**Interfaces:**
- Consome `RotulosDeProdutividade.TentarLer`, `Chave` e `EnderecoDoProdutor` (Tarefa 2).
- Produz `OrigemDaAtividade.Consulta(string? de, string? produtor, string? mes) : string`. Sem valor padrão: o
  compilador acha todos os usos.
  - A forma é `?de=produtores&produtor={id}&mes=AAAA-MM`.
  - O `&mes=` só aparece com produtor válido e `TentarLer(mes)` verdadeiro, reescrito pela `Chave`.
- Produz `OrigemDaAtividade.Ficha(Guid atividadeId, string? de, string? produtor, string? mes) : string`.
- Produz `OrigemDaAtividade.Voltar(string? de, string? produtor, string? mes) : (string Endereco, string Origem)`,
  pela tabela da spec, seção 3:

| Situação | Endereço | Origem |
|---|---|---|
| fora de Produtores | `/atividades` | "Atividades" |
| produtor válido | `EnderecoDoProdutor(id, mes lido ou null)` | "Produtor" |
| sem produtor válido | `/produtores` | "Produtores" |

  Aqui o `mes` não é limitado ao mês corrente: quem limita é a tela do produtor.

- [ ] **Passo 1: testes puros, `OrigemDaAtividadeTests`.**
  - `Consulta` nos casos:
    - `("produtores", id, "2026-10")`;
    - `("produtores", id, null)`;
    - `("produtores", "lixo", "2026-10")`, que dá `?de=produtores`;
    - `("produtores", id, "<script>")`, sem `&mes`;
    - `(null, id, "2026-10")`, que dá vazio.
  - `Voltar` nas três linhas da tabela, inclusive com `mes` estranho, que dá `/produtores/{id}` sem consulta.
- [ ] **Passo 2: testes de tela.**
  - `AtividadeFichaWebTests.Vinda_de_produtores_volta_ao_painel_do_produtor`, renomeado para
    `Vinda_de_produtores_volta_a_tela_do_produtor_no_mes`:
    - `?de=produtores&produtor={_pedro}&mes=2026-10`: o voltar é
      `<a href="/produtores/{_pedro}?mes=2026-10" class="aj-voltar">…Produtor</a>`, com
      `aria-label="Voltar para Produtor"`;
    - sem `mes`: `/produtores/{_pedro}`;
    - `produtor=lixo` e sem produtor: `/produtores`, com "Produtores";
    - `naoEncontrada`, com mês: "Atividade não encontrada.", e o voltar para `/produtores/{_pedro}?mes=2026-10`.
  - `AtividadeFichaInterativaTests`:
    - o `Excluir_vindo_de_produtores…` espera o voltar `/produtores/{produtor}` antes de excluir;
    - `Vindo_de_produtores_os_links_de_acao_levam_a_origem_adiante` e `…o_reabrir…` navegam com `&mes=2026-10` e
      esperam a consulta `?de=produtores&produtor={ProdutorDeOrigem}&mes=2026-10` nos links;
    - novo caso: `Vindo_de_produtores_mes_estranho_nao_segue_adiante`, com `&mes=lixo`, cujos links ficam sem
      `&mes`.
  - Nos testes de origem de `AtividadeFormularioInterativoTests`, `AtividadeResponsaveisInterativosTests` e
    `AtividadeDevolucaoInterativaTests`: navegue com `&mes=2026-10` e espere a ficha de volta com
    `…&produtor={produtor}&mes=2026-10`.
- [ ] **Passo 3:** `dotnet build -m:1`. Esperado: falha de compilação na assinatura nova.
- [ ] **Passo 4: implemente.**
  - Cada página da rota ganha `[SupplyParameterFromQuery(Name = "mes")] public string? Mes { get; set; }`, ao lado
    do `Produtor`.
  - `AtividadeDevolver` e `AtividadeReabrir` repassam `Mes="@Mes"` ao `MotivoComResponsaveis`, que ganha
    `[Parameter] public string? Mes`.
  - A ficha usa `OrigemDaAtividade.Voltar` no lugar de `Voltar` e `Origem` próprios.
  - Atualize os comentários: "o produtor do painel" vira "o produtor da tela de onde se veio"; o resumo de
    `OrigemDaAtividade` e o `CabecalhoDaAtividade` ganham "Atividades", "Produtor" ou "Produtores".
- [ ] **Passo 5:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~OrigemDaAtividade|FullyQualifiedName~AtividadeFicha|FullyQualifiedName~AtividadeFormulario|FullyQualifiedName~AtividadeResponsaveis|FullyQualifiedName~AtividadeDevolucao"`.
  Esperado: passa.
- [ ] **Passo 6: commit.** Mensagem: `feat(web): a ficha da atividade aberta pela produtividade volta à tela do produtor no mesmo mês`.

### Tarefa 4: travas da rota nova

**Arquivos:** `PortalDoClienteWebTests.cs`, `TelasPurasTests.cs` (`RotasDoClienteTests`) e `LayoutWebTests.cs`.

A rota ainda não existe. Estes testes passam antes e depois da Tarefa 6, porque a página não encontrada também
fecha a rota ao cliente. Eles entram agora para travar a Tarefa 6.

- [ ] **Passo 1: acrescente os casos.**
  - `[InlineData("/produtores/0199a3f2-7c1e-7000-8000-000000000001")]` em
    `Cliente_em_pagina_interna_ve_nao_encontrada_e_nenhum_dado`.
  - `[InlineData("produtores/0199a3f2-7c1e-7000-8000-000000000001")]` em
    `Paginas_internas_e_desconhecidas_nao_sao_permitidas`.
  - Em `LayoutWebTests`, um `[Fact]` irmão de `Toda_tela_da_equipe_abre_o_conteudo_com_um_bloco_do_design_system`,
    `Tela_do_produtor_abre_o_conteudo_com_um_bloco_do_design_system`:
    - cria o Pedro (`CriarPedroAsync`) e abre `/produtores/{pedro}`, porque o `Theory` não tem id;
    - aplica a mesma asserção do primeiro elemento do `main`.

    Antes da Tarefa 6, o endereço cai na página não encontrada, que também abre com um bloco do design system. O
    caso passa já, e fica para travar a Tarefa 6.
- [ ] **Passo 2:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~PortalDoCliente|FullyQualifiedName~RotasDoCliente|FullyQualifiedName~LayoutWebTests"`.
  Esperado: passa.
- [ ] **Passo 3: commit.** Mensagem: `test: a tela do produtor fica fora do portal do cliente e no layout do design system`.

### Tarefa 5: a lista em largura total e o redirecionamento do endereço antigo

**Arquivos:** reescrever `Pages/Produtores.razor`; testes em `ProdutoresWebTests.cs`.

**Interfaces:** consome `RotulosDeProdutividade.Identificacao`, `EnderecoDoProdutor` e `Contagem.ComInativos`.

- [ ] **Passo 1: testes.**
  - **`Diretor_ve_so_quem_e_de_producao_em_ordem_de_nome_com_os_inativos_marcados`:**
    - o subtítulo é `<p class="aj-subtitulo">2 produtores · 1 inativo</p>`;
    - a tabela fica em `aj-so-desktop`, sem `aj-lado-a-lado`, e as linhas ficam como hoje;
    - o link do Pedro casa com
      `<a href="/produtores/{_pedro}" class="aj-botao aj-botao--fantasma aj-botao--seta" aria-label="Ver produtividade de Pedro Produção">Ver produtividade\s*<svg`;
    - no bloco `aj-tablet-mobile`, há dois `<a href="/produtores/{id}" class="aj-cartao…"` com o `aria-label`, e um
      deles leva `aj-cartao aj-cartao--inativo`;
    - os cartões têm "Produção · sem OAB" e "Ver produtividade";
    - a linha de ajuda está em `BlocoDeVisao.De(html, "aj-desktop-tablet")`;
    - o HTML não contém "Em acompanhamento", `<select`, "Produtividade —" nem "Escolha o produtor".
  - **`Producao_recebe_acesso_negado_e_nao_ve_a_lista`:** `NotContain("Ver produtividade")`.
  - **`Falha_na_consulta_dos_usuarios…`:**
    - tire o `ProdutorNoEndereco` e o `OnParametersSet` do agir (desenhe com `RenderizarComAsync`);
    - tire `<select` e "Produtividade —" das negações;
    - depois do "Tentar de novo", o subtítulo é `1 produtor`.
  - **`Endereco_antigo_com_guid_redireciona_antes_de_qualquer_consulta`**, que substitui
    `Produtor_no_endereco_abre_o_painel_e_marca_a_linha`:
    - conte os `RegistrosAcesso` antes;
    - `GET /produtores?produtor={_pedro}`, com o cliente sem seguir redirecionamento: `StatusCode == Redirect`, e
      `Location.ToString()` termina em `/produtores/{_pedro}`;
    - os `RegistrosAcesso` continuam na mesma contagem;
    - `[Theory]` com o guid em maiúsculas e com o guid em `N`, sem hífens: os dois redirecionam para a forma
      minúscula com hífens.
  - **`Endereco_antigo_com_texto_abre_a_lista`**, que substitui o `Theory` `Produtor_que_nao_vale…`:
    - `?produtor=lixo` dá 200, com a lista ("1 produtor" e "Pedro Produção");
    - nenhum `RegistroAcesso` com `TipoRecurso == "Produtividade"`.
- [ ] **Passo 2:** `dotnet build -m:1`, depois `dotnet test --no-build --filter "FullyQualifiedName~ProdutoresWebTests"`.
  Esperado: os testes novos e os ajustados falham.
- [ ] **Passo 3: implemente** pela spec, seção 4, e pelos quadros.
  - O `[SupplyParameterFromQuery(Name = "produtor")]` fica só para o redirecionamento.
  - No início de `OnInitializedAsync`:
    - se `Guid.TryParse` aceitar, marque `_redirecionando = true`, chame
      `Navegacao.NavigateTo(RotulosDeProdutividade.EnderecoDoProdutor(id, null), replace: true)` e dê `return`;
    - comente o porquê do `return` (`BlazorDisableThrowNavigationException=true` no `.csproj`: o `NavigateTo` não
      interrompe o método).
  - Com `_redirecionando`, a página não desenha nada além do `PageTitle`.
  - Saem `OnParametersSet`, `EscolherDoEndereco`, `Escolher`, `SeletorDoProdutor`, `NomeNoSeletor`, `_escolhido`,
    `ClasseDaLinha` com `--selecionada` e o uso do `PainelDeProdutividade`.
  - O `EncerrarAcesso` só fica se algum caminho ainda o usar.
- [ ] **Passo 4:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ProdutoresWebTests|FullyQualifiedName~DesignSystem"`.
  Esperado: passa.
- [ ] **Passo 5: commit.** Mensagem: `feat(web): lista de produtores em largura total, com "Ver produtividade" e o endereço antigo redirecionado`.

### Tarefa 6: a tela do produtor e o painel de apresentação

**Arquivos:**
- Criar `Pages/ProdutorFicha.razor`.
- Reescrever `Produtores/PainelDeProdutividade.razor`.
- `FocoNoTitulo.razor`, só o comentário.
- `TelasNoDesignSystemTests.cs`: a página nova em `Migradas`.
- Testes em `ProdutoresWebTests.cs`.

**Interfaces:**
- Consome as Tarefas 2 e 3.
- Produz `PainelDeProdutividade`, com os parâmetros:

  ```csharp
  [Parameter, EditorRequired] public Guid ProdutorId { get; set; }
  [Parameter] public ProdutividadeDoProdutor? Produtividade { get; set; }   // nulo: carregando ou falhou
  [Parameter, EditorRequired] public DateOnly Mes { get; set; }
  [Parameter] public bool Carregando { get; set; }
  [Parameter] public string? Erro { get; set; }
  [Parameter] public EventCallback TentarDeNovo { get; set; }
  [Parameter] public EventCallback<DateOnly> AoEscolherMes { get; set; }
  ```

- Produz `ProdutorFicha`, com `@page "/produtores/{Id:guid}"`, `[Parameter] Guid Id` e
  `[SupplyParameterFromQuery(Name = "mes")] string? MesNoEndereco`.
  - `OnParametersSetAsync` carrega quando o par `(Id, mês)` muda.
  - `TentarDeNovoAsync()` repete a carga.
  - `EscolherMesAsync(DateOnly mes)` navega para `EnderecoDoProdutor(Id, mes)` com `replace: true`.

- [ ] **Passo 1: testes de página, por HTTP, como diretor.**
  - **`Tela_do_produtor_mostra_o_cabecalho_e_o_painel`** (Pedro):
    - `<title>` com "Pedro Produção" e `<h1 class="aj-titulo">Pedro Produção</h1>`;
    - `<p class="aj-subtitulo">Produção · sem OAB · Ativo</p>`;
    - o voltar `<a href="/produtores" class="aj-voltar">` com "Produtores", e `<h2>Produtividade</h2>`;
    - o grupo casa com
      `<div class="aj-painel__botoes aj-painel__botoes--centralizados">\s*<div class="aj-desktop-tablet"><label class="aj-campo-filtro"><span>Mês</span><select`;
    - `BlocoDeVisao.De(html, "aj-so-mobile")` contém `<div class="aj-linha-filtros"><label class="aj-campo-filtro"><span>Mês</span>`;
    - o HTML não contém `style=`, `aj-lado-a-lado` nem "Produtividade —";
    - a tela não lista usuários: a contagem de `RegistroAcesso` com `TipoRecurso == "Usuario"` e `Acao == Listou`
      do admin é a mesma antes e depois.
  - **`Tela_do_produtor_inativo`:** a Iara inativa (como no teste da lista) mostra "Produção · sem OAB · Inativo".
  - **`Tela_do_produtor_com_oab`:** um produtor criado com OAB "AL 12345" mostra "· OAB AL 12345 ·".
  - **`[Theory] Quem_nao_e_produtor_ve_nao_encontrado_sem_registro`**, com id novo, `Guid.Empty`, o admin e um
    usuário do portal (crie como em `PortalDoClienteWebTests`):
    - "Produtor não encontrado." e `<h1 class="aj-titulo">Produtor</h1>`;
    - o voltar para `/produtores`;
    - nenhum `RegistroAcesso` com `TipoRecurso == "Produtividade"`.
  - **`Producao_recebe_acesso_negado_sem_consultar`:** o Pedro em `/produtores/{_pedro}` vê "Acesso negado."; nenhum
    evento `AcessoNegado` e nenhum `RegistroAcesso` `Produtividade`.
  - **`Anonimo_na_tela_do_produtor_vai_ao_login`:** 302 para `/conta/entrar`.
  - **`Abrir_a_tela_fica_no_registro_de_consultas`:** existe `Visualizou` de `Produtividade` com
    `RecursoId == _pedro`. Não conte, por causa da pré-renderização (spec, seção 6).
  - **`Mes_no_endereco_escolhe_o_mes`:**
    - a atividade concluída de três meses atrás, ajustada como em `Painel_oferece_os_meses_desde_a_primeira_conclusao`;
    - `?mes={Chave(haTresMeses)}`: a atividade aparece, a opção selecionada nos dois `select` é aquele mês, e o
      link "Abrir" termina em `&mes={Chave}`;
    - `?mes=lixo` e `?mes={Chave(mês seguinte)}`: o mês corrente fica selecionado, e a atividade antiga não aparece.
  - **`Mes_antigo_sem_conclusao_mostra_zeros_e_estende_o_seletor`:** `?mes=2000-01` mostra os quatro totais "0", e
    a última opção do seletor é "janeiro/2000".
- [ ] **Passo 2: testes com `DespachanteCombinado`**, desenhando `ProdutorFicha` com `RenderizarEAgirAsync`.
  - **`Falha_na_primeira_carga_mostra_tentar_de_novo`:**
    - `ObterProdutividadeDoProdutor` falha com `Validacao` "Falha de teste.";
    - o HTML tem "Falha de teste.", `>Tentar de novo</button>` e `<h1 class="aj-titulo">Produtor</h1>`, sem
      `aj-blocos`;
    - depois de trocar a resposta para sucesso e chamar `TentarDeNovoAsync`, aparecem o nome e os totais.
  - **`Falha_na_troca_de_mes_mantem_o_cabecalho`:**
    - primeiro sucesso;
    - depois, resposta de falha, `MesNoEndereco` de outro mês e `OnParametersSetAsync`;
    - o `h1` com o nome continua, e o painel tem o erro com "Tentar de novo" e não tem `aj-blocos`.
  - **`Acesso_retirado_na_troca_de_mes_encerra_a_tela`:** o mesmo, com `AcessoNegado`. Resultado: "Acesso negado.",
    sem o nome e sem `aj-blocos`.
  - **`Troca_de_produtor_esquece_o_anterior`:**
    - sucesso para A;
    - depois, `Id = B`, com a resposta de B pendente (`DespachanteCombinado.RespondeDepois` com um
      `TaskCompletionSource`);
    - o HTML não tem o nome de A e tem "Carregando…";
    - a resposta de A que chega atrasada não volta à tela.
- [ ] **Passo 3: testes do painel isolado.** Use `RenderizarSemDadosAsync<PainelDeProdutividade>`, com um
  `ProdutividadeDoProdutor` montado no teste. O helper `PainelAsync(ProdutividadeDoProdutor p, DateOnly mes)`
  substitui o de hoje.
  - `Painel_de_quem_nunca_concluiu_mostra_zeros_e_so_o_mes_corrente`: lê `aj-desktop-tablet`.
  - `Painel_oferece_os_meses_desde_a_primeira_conclusao`: compara `aj-desktop-tablet` com `aj-so-mobile`.
  - `Painel_abre_no_mes_corrente_com_os_totais_e_as_atividades_de_cada_complexidade`: os links "Abrir" levam
    `?de=produtores&produtor={id}&mes={Chave(mes)}`.
  - `Painel_carregando_nao_mostra_numeros`: `Carregando = true` e `Produtividade = null` dão "Carregando…", os dois
    `select` com `disabled`, e nenhum `aj-blocos`.
  - `Painel_de_quem_nao_e_produtor…` sai. O caso está no `Theory` do Passo 1.
- [ ] **Passo 4:** `dotnet build -m:1`. Esperado: falha de compilação (página e parâmetros novos).
- [ ] **Passo 5: implemente pela spec, seção 5.**
  - **A carga, em `ProdutorFicha`:**
    - `ObterMeuAcesso` uma vez por instância;
    - o intervalo por `RotulosDeProdutividade.Intervalo(Fuso, mes)`;
    - o contador de geração;
    - ao mudar o `Id`, esquece os dados do produtor anterior e volta a `Carregando`.
  - **Os estados:** `CargaDoFormulario`, sob `CabecalhoDeDetalhe Titulo="Produtor" VoltarPara="/produtores"
    Origem="Produtores"`, com `TextoNaoEncontrado="Produtor não encontrado."`. A falha na troca de mês vai para o
    painel (`Erro`).
  - **O estado `Pronto`:**
    - `CabecalhoDeFicha`, com `Contexto(...)` em `Subtitulo` e `Resumo`, `TituloDaBarra="Produtor"`,
      `VoltarPara="/produtores"` e `Origem="Produtores"`;
    - depois, `<PainelDeProdutividade @key="Id" …>`.
  - **`<PageTitle>`:** `@(_produtor?.Nome ?? "Produtor")`.
  - **O painel** emite, nesta ordem:
    - o bloco `aj-so-mobile` > `aj-linha-filtros` > Mês;
    - a `section class="aj-painel"` com o cabeçalho da spec;
    - o `EstadoDaLista` de hoje.
  - **Os dois `select`:**
    - ficam desabilitados com `Carregando`, e o `@onchange` chama `AoEscolherMes` só com um mês da lista;
    - a lista é `Lista(hoje, min(mês da primeira conclusão, Mes))`;
    - ids distintos (`mes-desktop` e `mes-mobile`).
  - **Comentários:** o do `Ficha()` ("o mês volta ao corrente") sai, e o `FocoNoTitulo` troca `?produtor=` por
    `?mes=`.
- [ ] **Passo 6:** `dotnet build -m:1`, depois
  `dotnet test --no-build --filter "FullyQualifiedName~ProdutoresWebTests|FullyQualifiedName~DesignSystem|FullyQualifiedName~LayoutWebTests|FullyQualifiedName~PortalDoCliente"`.
  Esperado: passa, sem ignorados.
- [ ] **Passo 7: commit.** Mensagem: `feat(web): a produtividade do produtor em tela própria, com o mês no endereço`.

### Tarefa 7: emendas nas specs e suíte inteira

**Arquivos:**
- `docs/superpowers/specs/2026-10-08-complexidade-e-produtividade-design.md`
- `docs/superpowers/specs/2026-10-10-migracao-para-o-design-system-design.md`
- `docs/superpowers/specs/2026-10-06-modelagem-dominio-design.md`

- [ ] **Passo 1: escreva as emendas** da spec, seção 10, todas datadas.
  - Na da migração, registre a versão do artifact copiada na Tarefa 1.
  - Não renumere seções.
- [ ] **Passo 2:** `dotnet build -m:1`, depois `dotnet test --no-build`, a suíte inteira. Esperado: tudo passa. Uma
  queda da máquina no meio não é falha: rode de novo.
- [ ] **Passo 3: commit.** Mensagem: `docs: emendas do redesenho de Produtores nas specs de produtividade, migração e modelagem`.

### Tarefa 8: conferência no navegador

- [ ] **Passo 1: suba o ambiente descartável**, como na nota de memória "Verificação no navegador em ambiente
  descartável" e na spec da migração, seção 11.
  - Não use o compose `atividades-testes`.
  - Crie um produtor com OAB, um inativo e atividades concluídas em dois meses.
- [ ] **Passo 2: confira nas larguras.**
  - **1440:** a lista em largura total, e o nome sem quebra.
  - **1200, com o menu aberto:** o cabeçalho do painel sem transbordar, e o Mês centralizado.
  - **1024:** o Mês no cabeçalho do painel.
  - **390:**
    - a lista sem a linha de ajuda;
    - o Mês acima do painel;
    - o cabeçalho do painel sem transbordar;
    - a barra de voltar "Produtor".
- [ ] **Passo 3: confira os fluxos.**
  - Trocar o mês muda o endereço, sem passo novo no histórico.
  - "Abrir" uma atividade e voltar cai no mesmo mês, com o texto "Produtor".
  - Editar a atividade e voltar também.
  - `/produtores?produtor={id}` cai na tela do produtor.
  - O voltar do navegador da tela do produtor leva à lista.
- [ ] **Passo 4:** se algo pedir CSS, **pare**. A mudança vai primeiro ao artifact do design system, e o
  `componentes.css` é copiado de novo pela regra da Tarefa 1. Anote no relatório o que foi visto.

### Tarefa 9: registro `designSystems` do canvas

**Dono:** quem executa este plano (o agente desta frente).

- [ ] **Passo 1: releia as versões vivas.**
  - Use `get_artifact` no canvas (slug `8991caa9-7339-47d7-a01c-84892497662e`) e no design system (slug
    `7a91a416-facf-400d-a433-a87462b3c7c1`).
  - Outros agentes editam os dois, então sempre releia antes de gravar.
- [ ] **Passo 2: sincronize a cópia do design system no canvas.** São os arquivos `project/ds/araujods/tokens.json`,
  `tokens.css` e `components/bundle.css`, iguais aos do design system (emenda de 2026-10-14 da spec da migração).
  - Tente `copy_file` do design system para o canvas.
  - Se responder 404 de novo, como em 14/12:
    - leia cada arquivo com `read_shared_artifact` (`files`, `artifact_title` "Araújo Advocacia");
    - grave cópias em `<scratchpad>`;
    - publique-as no canvas com `publish_files` (`as` com os caminhos acima, `base_version` do canvas,
      `shared_live="already_open_to_outside_guests"`, `artifact_title` "Telas Araújo Advocacia").
- [ ] **Passo 3: atualize o registro.** Em `project/canvas.json`, a versão do registro `designSystems` passa à versão
  do design system lida no Passo 1, com `edit_version` sobre a versão nova do canvas.
- [ ] **Passo 4: relate** as versões finais do canvas e do design system. Esta tarefa não tem commit no
  repositório.
