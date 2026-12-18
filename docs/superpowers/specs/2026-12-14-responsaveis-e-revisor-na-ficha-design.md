# Responsáveis e revisor escolhidos na própria ficha da atividade — design

Data: 2026-12-14
Estado: revisada (Fable 5.2, "aprovada com ajustes"); ajustes e respostas do dono do produto aplicados em 2026-12-14
Origem: issue #10 (épico #5, "Melhorias de dezembro"); pedido do Jonas em 17/11/2026, item 6 de
`docs/melhorias-clientes/2026-11-17-a-18/README.md`, com o print `06-atividade-responsaveis.png`
Depende de: issue #7 (`2026-12-14-situacoes-da-atividade-design.md`). A #7 entra no `main` **antes** desta, e a #10 é
implementada sobre o resultado dela (seção 2).
Emenda: `2026-10-10-migracao-para-o-design-system-design.md`, `2026-11-12-barra-de-acoes-como-rodape-design.md` e
`2026-11-13-solicitacoes-do-cliente-design.md`. O texto das emendas está na seção 12 e é aplicado nos três arquivos
durante a implementação.

Tamanho: mudança média, quase toda na camada Web. Há uma mudança pequena no domínio e no caso de uso de definir
responsáveis (a data de entrega gravada junto, seção 5). Não há migration.

## 1. Por quê

> Aqui nessa tela de criar atividades, nos termos que ir para responsáveis para adicionar as pessoas que irão
> desenvolver as atividades. Acho que seria interessante tirar a "aba" do lado de editar e tonar o campo de baixo
> "responsivo" para quando houver um clique adicionar as pessoas responsáveis e o revisor da demanda

Hoje, para distribuir uma atividade, a Diretoria sai da ficha. Ela clica em "Responsáveis", na faixa ao lado de
"Editar", e vai a outra tela (`/atividades/{id}/responsaveis`). Lá marca as pessoas e escolhe o revisor, salva e volta
à ficha. A "tela de criar atividades" do pedido é a ficha que se abre logo depois de salvar a atividade nova (o print
mostra a ficha com a situação Criada). O cliente quer fazer a escolha no próprio quadro "Responsáveis" da ficha, sem
trocar de tela, e escolher também o revisor ali.

### Objetivos

- O quadro "Responsáveis" da ficha passa a ser editado no lugar. Ele mostra as pessoas para marcar, o direcionamento
  de cada uma, o revisor e os botões Salvar e Cancelar, tudo dentro do próprio quadro.
- Quando a atividade ainda não tem data de entrega, o quadro pede a data ali mesmo. A data é gravada junto com os
  responsáveis.
- Os botões "Responsáveis" e "Trocar revisor" saem da faixa de ações da ficha e do "Mais ações" do celular.
- Ao salvar uma atividade nova, a ficha abre com o quadro Responsáveis já aberto para escolher.
- O revisor aparece também no pé do quadro Responsáveis ("Revisor: Fulano"), além de continuar em Detalhes.

### Fora do escopo

- Escolher responsáveis no formulário "Nova atividade". A atividade continua nascendo Criada, sem responsáveis.
- Mudar a data de entrega de uma atividade que já tem data. Isso continua em Editar.
- Janela sobreposta (modal). O design system não tem esse componente, e o pedido é resolvido sem ele.
- Mudanças no design system (`tokens.css` e `componentes.css`). Esta mudança usa só classes `aj-` que já existem
  (seção 9).
- Atualizar o canvas de telas. A divergência fica registrada na seção 10.

### Anti-objetivos

- Gravar por cima do que outra pessoa mudou sem avisar. A edição relê a atividade ao abrir, e a gravação leva a versão
  dessa leitura (seção 7).
- Perder o que a Diretoria marcou por um clique em outra ação da ficha. Com a edição aberta, as outras ações ficam
  travadas até Salvar ou Cancelar (seção 8).
- Duas maneiras de fazer a mesma coisa. A tela antiga de responsáveis deixa de existir como tela.
- Um quadro que abre sem querer quando alguém só quer selecionar ou copiar um nome. Por isso a edição abre por um botão
  e não por um clique em qualquer lugar do quadro.

## 2. Ordem de implementação e relação com a #7

A #7 entra no `main` antes desta. O branch da #10 é refeito sobre o `main` com a #7 antes da primeira tarefa do plano.
Esta spec usa o que a #7 deixa:

- O membro do enum `StatusAtividade.Direcionada` passa a `StatusAtividade.EmAndamento`, com o mesmo valor gravado (2).
  O rótulo é "Em andamento".
- Entram `Suspensa` (8) e `Cancelada` (9). Só a Diretoria suspende, retoma, cancela e reativa.
- `Atividade.PodeAlterarResponsaveis` só lista situações em aberto que aceitam mudança de responsáveis: Criada, Em
  andamento, Para correção e Reaberta. Na Suspensa e na Cancelada, ninguém altera os responsáveis.
- `Atividade.PodeTrocarRevisor` passa a ser "não encerrada": vale também na Suspensa e é recusado na Concluída e na
  Cancelada.
- `AcoesDaAtividade` ganha `Suspender`, `Retomar`, `Cancelar` e `Reativar`.
- Na ficha:
  - Retomar e Reativar são ações principais, no lugar de Reabrir.
  - Suspender e "Cancelar atividade" são botões fantasma da faixa, depois de "Ver solicitação" e antes de Excluir.
  - No "Mais ações" do celular, Suspender e "Cancelar atividade" aparecem na mesma ordem, antes de Excluir.

A ficha não decide nada disso sozinha. Ela segue as ações que o servidor manda (`DefinirResponsaveis` e
`TrocarRevisor`).

## 3. Regras

### Da #7, que esta spec usa

- Responsáveis só mudam na Criada, Em andamento, Para correção e Reaberta (`PodeAlterarResponsaveis`).
- O revisor muda em qualquer situação não encerrada (`PodeTrocarRevisor`): a lista acima mais Feita, Corrigida e
  Suspensa.
- A data de entrega é obrigatória sempre que a atividade tem responsáveis. As mensagens do domínio passam a ser:
  - "A data de entrega é obrigatória depois que a atividade recebe responsáveis." (`Validar`);
  - "Informe a data de entrega antes de definir os responsáveis." (`DefinirResponsaveis`, que hoje diz "Informe a
    data de entrega antes de direcionar a atividade.");
  - "Os responsáveis só podem ser alterados enquanto a atividade está criada, em andamento, em correção ou reaberta.";
  - "O revisor não pode ser trocado em atividade concluída ou cancelada."

### Do domínio de hoje, que continuam valendo

- Só a Diretoria inclui e remove responsáveis, edita direcionamentos e troca o revisor.
- Escolher a primeira pessoa numa atividade Criada a leva para **Em andamento** (histórico "Criada → Em andamento").
  Isso exige data de entrega e revisor.
- Fora da Criada, a lista não pode ficar vazia ("A atividade precisa de ao menos um responsável.",
  `Atividade.cs:160-161`).
- Tirar o último responsável pendente, quando os que ficam já concluíram, faz a atividade avançar (Feita ou
  Corrigida), com o motivo "Responsável pendente removido."
  - Se quem tira é o próprio revisor e ele fica como único responsável, a atividade vai direto a **Concluída**
    (`Atividade.cs:203` e `355-356`).
  - O sucesso da gravação, portanto, pode mudar a situação da atividade. A ficha relida mostra a situação nova.
- Usuário inativo não entra como responsável, mas quem já era continua até ser retirado. Usuário de cliente não entra.
- Revisor: quando há exatamente um responsável ativo de Diretoria, ele é o revisor e não pode ser outro. Com nenhum ou
  com dois ou mais, a Diretoria escolhe entre os usuários ativos de Diretoria.
- Conflito de versão: a gravação leva a versão que a tela estava mostrando. Se ela mudou, o servidor recusa com "A
  atividade foi alterada por outra pessoa. Recarregue e tente novamente." (`AcessoAAtividade.Alterada`).
  - A versão é o `xmin` da linha.
  - Ela muda também quando um responsável conclui a parte, porque `VersaoDasPartes` grava a linha (`Atividade.cs:240`).

### Mudança intencional: o fim do "Manter / deduzir"

A tela antiga tinha, no seletor do revisor, a opção "Manter / deduzir". Ela mandava revisor nulo, e o domínio mantinha
o revisor atual ou deduzia o único diretor. Essa opção deixa de existir: a escolha é sempre explícita.

- Com alguém marcado, a Web exige um revisor que seja usuário ativo de Diretoria, ou o travado pela regra do único
  diretor.
- Consequência: um revisor atual que deixou de ser diretor ativo não é mais mantido em silêncio ao salvar
  responsáveis. A Diretoria precisa escolher outro.
- O caso de uso continua aceitando revisor nulo (outros chamadores e testes), mas a ficha nunca o manda quando há
  alguém marcado.

## 4. Abordagens consideradas

- **Edição no próprio quadro (escolhida pelo dono do produto).** O quadro troca a lista pelo formulário no mesmo
  lugar. Não exige componente novo no design system.
  - Não é igual ao quadro Documentos: lá a lista continua à vista e o envio abre num painel separado, logo abaixo
    (`DocumentosDaAtividade.razor:106-113`).
  - O que se aproveita do Documentos é o desenho: botão secundário no cabeçalho e os botões do formulário em
    `aj-painel__acoes`.
- **Janela sobreposta.** O design system não tem modal; seria preciso desenhar o componente no artifact do design
  system antes. No celular a janela vira tela cheia de qualquer jeito.
- **Clique no quadro leva à tela de Responsáveis que já existe.** É o mais barato, mas continua trocando de tela, que é
  justamente o incômodo do cliente.

Como abrir a edição, também escolhido pelo dono do produto: um botão no cabeçalho do quadro e, com o quadro vazio, um
botão "Escolher responsáveis". O quadro inteiro clicável foi descartado: exigiria estilo novo no design system e
abriria sem querer quando alguém seleciona um nome.

Data de entrega no quadro (resposta do dono do produto): o quadro pede a data quando a atividade não tem. As formas de
gravar estão na seção 5.

## 5. Domínio e caso de uso: a data de entrega gravada com os responsáveis

### Formas consideradas

- **A data vai no mesmo pedido de definir responsáveis (escolhida).** Uma gravação, uma verificação de versão, tudo ou
  nada.
- **Duas gravações (editar a atividade, depois definir responsáveis).** A segunda chegaria com a versão já mudada pela
  primeira, e a tela teria de reler no meio. Se a segunda falhasse, a data ficaria gravada sozinha.
- **Caso de uso combinado novo.** Duplicaria o de definir responsáveis só por um campo.

### Domínio

`Atividade.DefinirResponsaveis` ganha o parâmetro opcional `DateOnly? dataEntrega = null`, no fim.

- **Nulo:** nada muda em relação a hoje.
- **Informado:**
  - Só vale enquanto a atividade não tem data de entrega. Com data, recusa com `ExcecaoDeDominio`: "A data de entrega
    já está definida. Para mudá-la, use Editar." A tela só oferece o campo quando não há data, então esse caso só
    aparece com a tela desatualizada, que o controle de versão já pega antes.
  - A data efetiva da operação é a informada. A verificação "Informe a data de entrega antes de definir os
    responsáveis." passa a olhar a data efetiva.
  - Como hoje, tudo é verificado antes de qualquer mudança. `DataEntrega` só é atribuída junto com as outras
    mudanças, depois de todas as verificações. Uma recusa não deixa a data gravada sozinha.
  - Sem ninguém marcado (a atividade continua Criada), a data informada é gravada do mesmo jeito.
  - Data passada é aceita, como em Editar.

### Caso de uso

`DefinirResponsaveisDaAtividade` ganha `DateOnly? DataEntrega = null` como último parâmetro do record, depois de
`VersaoEsperada`. As chamadas que já existem continuam compilando.

- O manipulador repassa a data ao domínio. A verificação de versão continua antes de tudo.
- Auditoria:
  - A troca de `DataEntrega` entra na auditoria de alterações da entidade, pelo `AuditoriaInterceptor`, como em
    Editar.
  - O evento `ResponsaveisAlterados` não muda.

`TrocarRevisorDaAtividade` e `ObterAtividade` não mudam (além do que a #7 muda).

## 6. Como fica a ficha

### O quadro fechado

```
┌ Responsáveis ───────────────────────────── [Alterar] ┐
│ (BL) Beatriz Lins                 Pendente            │
│      Redigir a minuta com as condições da audiência.  │
│ (CP) Camila Prado                 Concluída em 09/10  │
│ Revisor: Marina Couto                                 │
└───────────────────────────────────────────────────────┘
```

- **Cabeçalho:** `div.aj-painel__cabecalho` com o `h2` "Responsáveis" e, à direita, um botão
  `aj-botao aj-botao--secundario` com o texto da ação:
  - **"Alterar"**, quando `Acoes.DefinirResponsaveis` é verdadeiro. Abre a edição completa.
  - **"Trocar revisor"**, quando só `Acoes.TrocarRevisor` é verdadeiro. Isso vale para Feita, Corrigida e Suspensa.
    Abre a edição só do revisor.
  - **Sem botão**, para a Produção e para a Diretoria numa atividade Concluída ou Cancelada. O quadro fica só de
    leitura.
- **Quadro vazio, com `DefinirResponsaveis`:** no lugar do `EstadoDaLista` vazio entra a mesma marcação, escrita à
  mão (o `EstadoDaLista` não muda):
  ```html
  <div class="aj-estado-lista">
    <strong>Nenhum responsável.</strong>
    <button type="button" class="aj-botao aj-botao--secundario">Escolher responsáveis</button>
  </div>
  ```
  O "Alterar" do cabeçalho não aparece nesse caso, para não haver dois botões que fazem a mesma coisa. Sem
  `DefinirResponsaveis`, o vazio fica como hoje (`EstadoDaLista`), e o "Trocar revisor" do cabeçalho, se houver,
  continua.
- **Pé do quadro:** `<p class="aj-ajuda">Revisor: <strong>Fulano</strong></p>`, depois da lista e sem fio separador.
  - Aparece para todos que veem a ficha.
  - Sem revisor: `Revisor: <strong>—</strong>`, como em Detalhes.
  - O vão entre a lista e o pé é o do próprio quadro: 14px no desktop e 8px no tablet e no celular
    (`componentes.css:954-959`).
  - O revisor continua também em Detalhes (desktop) e em Dados (tablet e celular).
- A lista de responsáveis, a parte de cada um (pendente ou concluída) e os direcionamentos visíveis seguem como hoje.

### O quadro aberto: edição completa (`DefinirResponsaveis`)

```
┌ Responsáveis ─────────────────────────────────────────┐
│ Marque quem é responsável e escreva o direcionamento    │
│ de cada um. Quem está desmarcado deixa de ser           │
│ responsável.                                            │
│ Data de entrega [__/__/____]     (só sem data)          │
│ [x] Beatriz Lins (Produção)                             │
│     Direcionamento de Beatriz Lins [______________]     │
│ [ ] Camila Prado (Produção)                             │
│ [x] Marina Couto (Diretoria)                            │
│     Direcionamento de Marina Couto [______________]     │
│ [x] Otávio Brandão (inativo)                            │
│ Revisor [ Marina Couto         ▾]                       │
│ O revisor é o único responsável da Diretoria.           │
│                                [Cancelar] [Salvar]      │
└─────────────────────────────────────────────────────────┘
```

O quadro continua sendo a mesma `section.aj-painel.aj-painel--ficha.aj-painel--responsaveis`, com o `h2`
"Responsáveis". O botão do cabeçalho e a linha "Revisor:" do pé somem enquanto a edição está aberta. O conteúdo vira
um `<form>` com envio (`@onsubmit` com `preventDefault`, como o painel de envio de documentos). Enter num campo de
texto envia, como em qualquer formulário. Dentro dele, nesta ordem:

1. **Aviso de erro** do quadro, quando houver (seção 7).
2. **Ajuda:** `p.aj-ajuda` com o texto da tela antiga, "Marque quem é responsável e escreva o direcionamento de cada
   um. Quem está desmarcado deixa de ser responsável."
3. **Data de entrega:** só quando a atividade relida não tem data.
   - `label.aj-rotulo` "Data de entrega" com `input type="date" class="aj-campo"`, vazio.
   - Com alguém marcado e a data vazia, Salvar não chama o servidor e mostra no campo "Informe a data de entrega."
     (`aj-rotulo--erro` e `span.aj-campo-erro`, com `aria-describedby`).
   - Com ninguém marcado, a data é opcional; se preenchida, é gravada.
4. **As pessoas:** um `fieldset.aj-conjunto` com `legend.aj-so-leitor` "Responsáveis da atividade".
   - As opções são as da tela antiga (`AtividadeResponsaveis.Linhas`):
     - os usuários ativos que não são de cliente, por nome, com o perfil entre parênteses, marcados se já são
       responsáveis;
     - depois, os responsáveis de hoje que não entraram ("(inativo)" ou "(usuário indisponível)"), sempre marcados.
   - Caixas com `label.aj-opcao` e `input.aj-opcao__caixa`.
   - O direcionamento de cada marcado vem logo abaixo dele: `label.aj-rotulo.aj-rotulo--recuado` "Direcionamento de
     Fulano", com `textarea.aj-campo` de duas linhas e até `AtividadeResponsavel.TamanhoMaximoDirecionamento`
     caracteres. As chaves das opções e dos direcionamentos não podem coincidir; a tela antiga já trata disso.
   - Se a atividade não está Criada e ninguém está marcado, Salvar não chama o servidor e mostra no conjunto "A
     atividade precisa de ao menos um responsável." (a mensagem do domínio), com `aria-invalid` e `aria-describedby`
     no `fieldset`, como em `MotivoComResponsaveis`.
5. **Revisor:** `label.aj-rotulo` "Revisor" com `select.aj-campo` (regras abaixo).
6. **Botões:** `div.aj-painel__acoes` com "Cancelar" (`aj-botao aj-botao--secundario`, `type="button"`) e "Salvar
   responsáveis" (`aj-botao aj-botao--primario aj-botao--com-icone`, ícone `confirmar`, `type="submit"`).
   - No celular, o texto do botão de enviar é "Salvar". Para isso há dois spans, `aj-desktop-tablet` e `aj-so-mobile`,
     dentro de um botão só.
   - Não há barra fixa: os botões ficam dentro do quadro nas três visões.

#### O seletor do revisor

- **Opções:** "Selecione…" (valor vazio) e os usuários ativos de Diretoria, por nome.
- **Valor inicial:** o revisor atual da atividade relida, se ele ainda é uma das opções; senão, "Selecione…". Na
  atividade nova, que não tem revisor, começa sempre em "Selecione…".
- **Travado:** quando, entre os marcados, há exatamente um usuário ativo de Diretoria.
  - O seletor fica `disabled`, mostrando essa pessoa.
  - Logo abaixo vem `span.aj-ajuda` com id próprio: "O revisor é o único responsável da Diretoria." O `select` aponta
    para ela com `aria-describedby`.
  - A gravação manda essa pessoa como revisor.
- **Destravar:** quando os marcados deixam de ter exatamente um diretor, o seletor volta a ficar livre, com este
  valor:
  1. a última escolha que a pessoa fez com o seletor livre nesta edição, se houver;
  2. senão, o revisor atual, se ele ainda é uma das opções;
  3. senão, "Selecione…".
- **Validação:** com alguém marcado e o seletor livre em "Selecione…", Salvar não chama o servidor e mostra no campo
  "Escolha o revisor." Com ninguém marcado (só na Criada), o revisor pode ficar vazio e vai nulo.

### O quadro aberto: só o revisor (`TrocarRevisor` sem `DefinirResponsaveis`)

Vale para Feita, Corrigida e Suspensa.

- **Topo:** `p.aj-ajuda` explicando por que os responsáveis não mudam:
  - Feita e Corrigida: "Os responsáveis não mudam enquanto a atividade aguarda revisão. Aqui só se troca o revisor."
  - Suspensa: "Os responsáveis não mudam enquanto a atividade está suspensa. Aqui só se troca o revisor."
- **A lista de responsáveis** aparece como no quadro fechado, só de leitura.
- **Seletor "Revisor":** começa no revisor atual, se ele ainda é uma das opções; senão, em "Selecione…".
- **Botões:** "Cancelar" e "Trocar revisor" (submit). Com "Selecione…", Trocar revisor mostra "Escolha o novo
  revisor." sem chamar o servidor (a mensagem da tela antiga).
- **Sem troca possível:** quando, entre os responsáveis atuais, há exatamente um usuário ativo de Diretoria, o revisor
  é ele e não pode ser outro.
  - A ficha só descobre isso ao abrir a edição, porque é a lista de usuários que diz quem é diretor ativo. Por isso o
    botão "Trocar revisor" do cabeçalho aparece.
  - Aberta a edição, no lugar do seletor vem a ajuda "O revisor é o único responsável da Diretoria e não pode ser
    outro." (a mensagem do domínio).
  - Há só um botão, "Fechar" (`aj-botao--secundario`), e nenhum de gravar.

### Atividade sem data e o caminho da tela antiga

O aviso "defina a data em Editar" proposto antes foi substituído pelo campo de data no quadro (seção 5).

## 7. Abrir, salvar, cancelar

### Abrir pelo botão

1. Limpa o recado ("Atividade salva.") e a mensagem de resultado anterior da ficha.
2. Mostra "Carregando…" (`p.aj-subtitulo` com `role="status"`) no lugar do conteúdo do quadro.
3. Relê a atividade (`ObterAtividade`) e lista os usuários (`ListarUsuarios`).
   - A ficha passa a mostrar a atividade relida: a releitura substitui o `_detalhe`, e o resto da ficha acompanha.
   - O formulário e a versão saem dessa leitura, nunca do `_detalhe` carregado antes.
4. Depois de carregar, o foco vai para o primeiro controle do formulário:
   - a data de entrega, se houver;
   - senão, a primeira caixa;
   - no modo só revisor, o seletor;
   - sem troca possível, o "Fechar".

Desfechos da releitura:

- **Acesso negado** (em qualquer das duas consultas): encerra a tela, como as outras ações da ficha.
- **Não encontrada:** a ficha mostra o que o servidor diz (como `AtividadeSumiuAsync`).
- **A atividade relida não permite mais a ação aberta** (por exemplo, foi suspensa no meio-tempo e não aceita mais
  responsáveis): a edição não abre.
  - A ficha mostra a atividade relida e o aviso de atenção "Esta atividade não permite mais essa ação." (o texto da
    tela antiga).
    Devolver e reabrir (#15) usam o mesmo aviso, pelo mesmo caminho da ficha (emenda de 2026-12-14, issue #15).
  - Se a atividade relida ainda permite trocar o revisor, o botão do cabeçalho já aparece como "Trocar revisor".
- **Falha na consulta:** o quadro mostra o erro com "Tentar de novo" (o `EstadoDaLista` com `Erro`) e o botão
  Cancelar. "Tentar de novo" repete as duas consultas.

### Abertura automática, depois de criar a atividade

- Ao salvar uma atividade nova, a ficha que se abre já vem com a edição completa aberta. Vale para a "Nova atividade"
  e para a criação a partir de uma solicitação. As duas passam por `AtividadeFormulario.GravarAsync` e navegam para a
  ficha. A edição de uma atividade existente não abre nada.
- O sinal vai uma vez só, pelo `Recados`:
  - O formulário deixa o recado "Atividade salva." marcado para abrir a escolha.
  - A ficha o retira na primeira carga, como já faz com o recado, e guarda o pedido até a atividade carregar.
  - Recarregar a página (F5) não reabre a edição, porque o recado já foi retirado. Um parâmetro na URL reabriria.
- **Primeira carga falha:** a ficha mostra o erro com "Tentar de novo". O pedido de abrir continua guardado, e o
  "Tentar de novo" que der certo abre a edição.
  - O pedido se perde se a página for embora ou se a ficha passar a mostrar outra atividade.
- A edição só abre se a atividade carregada tiver `DefinirResponsaveis`. Na atividade nova da Diretoria, sempre tem.
- A abertura automática faz a mesma releitura do item 3 acima. A carga da ficha acabou de acontecer, mas a regra é uma
  só.
- **Foco:** a abertura automática **não** move o foco. Ele fica no título da página, que o `FocoNoTitulo` focou depois
  da navegação, e a rolagem fica no topo.
- **Recado:** "Atividade salva." aparece no topo, como hoje, junto com o quadro aberto. Ele só é limpo quando a pessoa
  abre a edição pelo botão ou grava.

### Salvar

- Ao enviar, limpa o recado e a mensagem anterior da ficha.
- **Validações da Web**, nesta ordem, sem chamar o servidor se alguma falhar:
  - ninguém marcado fora da Criada;
  - data vazia com alguém marcado;
  - revisor vazio com alguém marcado e seletor livre.
- **Edição completa:** `DefinirResponsaveisDaAtividade(Id, marcados, revisor, Versao, DataEntrega)`.
  - Vão exatamente as linhas marcadas.
  - Direcionamento em branco vai nulo; o preenchido vai aparado.
  - O revisor vai nulo só com ninguém marcado e o seletor em "Selecione…".
  - A data vai só quando o campo existe e está preenchido.
- **Só revisor:** `TrocarRevisorDaAtividade(Id, revisor, Versao)`.
- **A versão** é a da releitura feita ao abrir (ou ao recarregar, abaixo).
- **Enquanto grava**, os campos e os botões do quadro ficam desabilitados. Um clique duplo não grava duas vezes.
- **Sucesso:**
  - A edição fecha e a ficha relê a atividade.
  - Mostra no topo "Responsáveis salvos." ou "Revisor alterado." (o aviso de sucesso que a ficha já usa).
  - Se a releitura falhar, vale o padrão da ficha: "…, mas não foi possível atualizar a ficha."
  - O foco vai para o aviso de sucesso, que se revela.
- **Acesso negado:** encerra a tela.
- **Não encontrada:** a edição fecha e a ficha relê a atividade.
- **Validação do servidor:** a mensagem aparece como aviso de erro no topo do quadro (`Aviso` de erro com `Revelar`, e
  com a chave trocada a cada mensagem, para o foco ir a ele). O que foi marcado continua na tela.
- **Conflito:** o aviso de erro no topo do quadro traz a mensagem do servidor e um botão "Recarregar"
  (`aj-botao--secundario`, nas `Acoes` do aviso).
  - "Recarregar" refaz a releitura de "Abrir pelo botão", com os mesmos desfechos, e monta o formulário de novo a
    partir dela.
  - **O que foi marcado é descartado.** Outra pessoa mudou a atividade, por exemplo concluindo uma parte ou trocando
    responsáveis. Reaplicar a marcação antiga por cima poderia desfazer essa mudança sem ninguém ver.
  - O foco vai para o primeiro controle do formulário remontado.

### Cancelar e fechar

- Cancelar (ou Fechar) fecha a edição sem gravar e descarta o que foi marcado.
- O foco volta ao botão que abriu: "Alterar", "Trocar revisor" ou "Escolher responsáveis", conforme o que estiver à
  vista.
- Na abertura automática não houve clique. O foco vai ao botão do cabeçalho, ou ao "Escolher responsáveis" do quadro
  vazio.
- Quando a ficha recarrega por outro motivo (por exemplo, "Tentar de novo" da carga ou a atividade que sumiu), a
  edição fecha.

## 8. Com a edição aberta, o resto da ficha fica travado

Resposta do dono do produto: as outras ações ficam travadas até Salvar ou Cancelar, para nada se perder em silêncio.

- **Travadas:** todas as ações da faixa (desktop e tablet), da barra fixa do celular e do "Mais ações". Isso inclui
  Concluir minha parte, Aprovar, Devolver, Reabrir, Retomar, Reativar, Editar, Ver solicitação, Suspender, "Cancelar
  atividade" e Excluir.
- **Como se trava:**
  - Botões recebem `disabled`. A ficha já faz isso com `_ocupado`.
  - Links (`<a class="aj-botao …">`) são desenhados sem `href` e com `aria-disabled="true"`. O design system já
    desenha `.aj-botao[aria-disabled="true"]` como desabilitado. Devolver e Reabrir deixaram de ser links: são
    `<button>` com `disabled` pelo estado combinado (`Travada`) e saem desta regra (emenda de 2026-12-14, issue #15).
  - O "Mais ações" (`MenuDeAcoes`) ganha o parâmetro `Desabilitado`, que desabilita o botão de três pontos. O
    `.aj-botao:disabled` já cobre o desenho.
- **Não ficam travados:**
  - os quadros Comentários e Documentos: comentar e enviar documento não mudam a versão da atividade, e o que se
    digita lá não se perde;
  - as abas do celular: trocar de aba esconde o quadro sem desfazer a edição;
  - o voltar da página.
- **Uma coisa aberta por vez:** com uma confirmação aberta (concluir, aprovar, excluir), o botão que abre a edição
  fica desabilitado; com a edição aberta, as confirmações não podem ser pedidas (as ações estão travadas).
- **O estado que trava:** é "edição aberta", que inclui a carga e a gravação. Se o quadro virar componente próprio
  (seção 9), ele avisa a ficha por um callback quando abre e quando fecha (por exemplo `AoMudarEdicao(bool aberta)`).
  A ficha combina esse estado com o `_ocupado` dela.
  - Isso basta para travar a faixa, porque a gravação acontece com a edição aberta.
  - Não é preciso compartilhar o `_ocupado` em si.

## 9. Estrutura no código

### Um quadro só, em todas as visões

Hoje `PainelDeResponsaveis` é desenhado duas vezes: uma no invólucro do desktop e outra no do tablet e celular. Com
estado (o formulário aberto, as caixas marcadas), o quadro precisa aparecer **uma vez só**, como já acontece com
Comentários e Documentos ("Cada painel com estado aparece uma vez só").

A ordem visual de hoje se mantém:

- Desktop: Descrição, Responsáveis, Histórico, Comentários, Documentos.
- Tablet e celular, na aba Detalhes: a grade com Descrição e Dados, e depois Responsáveis.

Uma forma de chegar a isso:

1. O contêiner da aba Detalhes (`ClasseDaAba("detalhes")`, `id="detalhes-da-atividade"`) passa a ficar fora dos
   invólucros de visão.
2. Dentro dele ficam a grade de Descrição e Dados (em `aj-tablet-mobile`) e o quadro Responsáveis, uma vez.
3. A Descrição do desktop fica antes dele, em `aj-so-desktop`. O Histórico de cada visão fica depois.

Como `aj-aba-painel` é `display:contents` e só esconde no celular, o desktop não muda. A forma exata fica a cargo de
quem implementa, desde que a ordem e o `aria-controls` das abas continuem certos.

### Componente

O quadro vira um componente próprio, `Components/Atividades/ResponsaveisDaAtividade.razor`, como
`ComentariosDaAtividade` e `DocumentosDaAtividade`. Ele entra na lista `Migradas` de `TelasNoDesignSystemTests`.

- **Recebe:** a atividade (`AtividadeDetalhe`) e um sinal de "abrir já" (a abertura automática).
- **Avisa a ficha por callbacks:**
  - a edição abriu ou fechou;
  - gravou, com o texto do aviso de sucesso;
  - a releitura trouxe uma atividade nova, que a ficha adota;
  - o acesso foi encerrado;
  - a atividade sumiu.
- A lógica de linhas e de revisor da tela antiga (`AtividadeResponsaveis.Linhas`, o formulário) é movida para ele.

### Faixa de ações e "Mais ações"

- Saem da faixa (desktop e tablet) os botões "Responsáveis" e "Trocar revisor". Saem também do "Mais ações" do
  celular.
- `SoTrocaORevisor` deixa de existir.
- `TemAcaoDeCadastro` parte do que a #7 deixar e perde `DefinirResponsaveis` e `SoTrocaORevisor`. Ficam Editar, Ver
  solicitação, Suspender, "Cancelar atividade" e Excluir. A Diretoria sempre tem Editar, então a faixa continua
  aparecendo para ela.
- O comentário de `FaixaDeAcoes`, que lista a ordem dos botões, é atualizado: sem Responsáveis e Trocar revisor, com o
  que a #7 acrescentou.

### O endereço antigo

`/atividades/{id}/responsaveis` deixa de ser tela. `AtividadeResponsaveis.razor` passa a só redirecionar para a ficha
(`OrigemDaAtividade.Ficha`, com a origem de Produtores, se houver), substituindo a entrada no histórico do navegador.

- A rota continua com a mesma proteção de hoje: quem não está logado vai ao login, e o usuário de cliente é barrado.
- Os testes de rota em `AutenticacaoWebTests` e `PortalDoClienteWebTests` continuam valendo.
- O arquivo continua na lista `Migradas`.

### Design system

Nenhuma classe nova. Tudo o que esta spec usa já existe em `componentes.css`:

| Uso | Classes |
|---|---|
| Quadro e cabeçalho | `aj-painel`, `aj-painel--ficha`, `aj-painel--responsaveis`, `aj-painel__cabecalho` |
| Formulário | `aj-painel__acoes`, `aj-ajuda`, `aj-rotulo`, `aj-rotulo--recuado`, `aj-rotulo--erro`, `aj-campo`, `aj-campo-erro` |
| Pessoas | `aj-conjunto`, `aj-opcao`, `aj-opcao__caixa`, `aj-so-leitor` |
| Botões e vazio | `aj-botao` (e `[aria-disabled="true"]`), `aj-estado-lista` |
| Visões | `aj-desktop-tablet`, `aj-so-mobile` |

Se a implementação descobrir que precisa de classe nova, ela entra antes no artifact do design system
(https://claude.ai/artifact/G8rFozAhnH4eMqctLNTvbS) e depois é copiada. Isso é pré-requisito da tarefa que a usa: a
tarefa espera.

## 10. Divergência com o canvas de telas

Decisão do dono do produto: implementar agora e atualizar o canvas depois, quando o acesso ao artifact estiver
disponível. Até lá, o código diverge do canvas (https://claude.ai/artifact/HzHWv1pgVXAnYHuPEYQDFj) nestes quadros:

- **Ficha da atividade** (desktop, tablet e celular):
  - a faixa não tem mais "Responsáveis" nem "Trocar revisor";
  - o quadro Responsáveis tem o botão no cabeçalho, o vazio com "Escolher responsáveis" e a linha "Revisor:" no pé.
- **"Responsáveis e revisor"** (`Responsaveis*`, nas três visões, inclusive o modo do revisor): a tela deixa de
  existir. O conteúdo dela passa ao quadro aberto da ficha, que o canvas não desenha.

## 11. Testes

São testes de domínio e de aplicação em `tests/AtividadesJuridicas.UnitTests/` e testes bUnit e Web em
`tests/AtividadesJuridicas.IntegrationTests/`.

### Domínio e aplicação (unitários)

- `DefinirResponsaveis` com `dataEntrega`:
  - grava a data e direciona (Criada → Em andamento);
  - grava a data sem responsáveis, e a atividade fica Criada;
  - recusa a data informada quando a atividade já tem data;
  - uma recusa (por exemplo, sem revisor) não deixa a data gravada.
- `DefinirResponsaveisDaAtividadeManipulador` repassa a data, e o conflito de versão vem antes.

### Ficha (bUnit e Web)

Casos que hoje citam os links e mudam: `AtividadeFichaWebTests.cs:280` e `:301`; `AtividadeFichaInterativaTests.cs:291`
e `:617-661`.

- **Faixa:**
  - a faixa e o "Mais ações" sem "Responsáveis" e "Trocar revisor", com os botões da #7.
- **Quadro fechado:**
  - "Alterar" com `DefinirResponsaveis`; "Trocar revisor" só com `TrocarRevisor`; sem botão na Concluída, na Cancelada
    e para a Produção;
  - o vazio com "Escolher responsáveis" e sem "Alterar";
  - a linha "Revisor:" no pé, para a Diretoria e para a Produção, e ausente com o quadro aberto;
  - o quadro desenhado uma vez só.
- **Casos da tela antiga que passam para o quadro** (de `AtividadeResponsaveisInterativosTests`):
  - as opções e a ordem delas, os inativos e os indisponíveis;
  - o direcionamento enviado aparado ou nulo;
  - o modo só revisor;
  - o acesso negado;
  - o sucesso, com a ficha relida e o aviso.
- **Revisor:**
  - começa vazio na atividade sem revisor;
  - trava com um diretor marcado, com `aria-describedby`;
  - ao destravar, volta à última escolha livre, depois ao atual, depois a "Selecione…";
  - "Escolha o revisor." e "Escolha o novo revisor.";
  - sem troca possível no modo só revisor: só "Fechar".
- **Data de entrega no quadro:**
  - o campo aparece só sem data;
  - "Informe a data de entrega." com alguém marcado;
  - a data vai no pedido.
- **Validações e gravação:**
  - ninguém marcado fora da Criada: a mensagem no conjunto, sem chamar o servidor;
  - clique duplo em Salvar grava uma vez só;
  - erro de validação do servidor: aviso no quadro, com o foco nele e a marcação mantida;
  - conflito: aviso com "Recarregar", que relê, descarta a marcação e remonta.
- **Abrir:**
  - releitura ao abrir, com a versão nova indo na gravação;
  - a atividade relida que não permite mais a ação: aviso e edição fechada;
  - falha ao listar os usuários, com "Tentar de novo".
- **Foco:**
  - no primeiro controle ao abrir pelo botão;
  - de volta ao botão ao cancelar;
  - parado no título na abertura automática.
- **Travas:**
  - com a edição aberta, os botões ficam desabilitados, os links sem `href` e com `aria-disabled`, e o "Mais ações"
    desabilitado;
  - Comentários e Documentos continuam livres;
  - com uma confirmação aberta, o botão de abrir fica desabilitado.
- **Recados:**
  - o recado e a mensagem anterior somem ao abrir pelo botão e ao gravar.
- **Atividade nova:**
  - a ficha abre com a edição aberta, uma vez só (F5 não reabre);
  - a edição de uma existente não abre;
  - a primeira carga que falha seguida de "Tentar de novo" ainda abre.
- **Endereço antigo:**
  - redireciona para a ficha, com a origem de Produtores.

### Outros

- `TelasNoDesignSystemTests`: acrescentar `Components/Atividades/ResponsaveisDaAtividade.razor` à lista `Migradas`.
  `Components/Pages/AtividadeResponsaveis.razor` continua nela, agora só com o redirecionamento.
- `AtividadeResponsaveisWebTests` e `AtividadeResponsaveisInterativosTests`: os casos passam para os testes da ficha,
  e os arquivos ficam só com o redirecionamento ou saem.
- `MenuDeAcoes` com `Desabilitado`.

## 12. Emendas às specs anteriores

### `2026-10-10-migracao-para-o-design-system-design.md`

Cada emenda leva a nota "(emenda de 2026-12-14, issue #10)".

- **Linha 153 (rotas):** "Responsáveis e revisor | `/atividades/{id}/responsaveis`" passa a "Responsáveis e revisor |
  no quadro Responsáveis da ficha; `/atividades/{id}/responsaveis` só redireciona para a ficha".
- **Linha 241 (quadros):** a linha "Responsáveis" passa a dizer que a tela foi substituída pelo quadro aberto da ficha
  (`Atividades/ResponsaveisDaAtividade.razor`), e que o canvas ainda mostra a tela antiga.
- **Linha 271 (Trocar revisor):** "O botão 'Trocar revisor' do quadro Responsáveis da ficha, que abre a edição só do
  revisor".
- **Linha 615:** substituir por "'Responsáveis' e 'Trocar revisor' não ficam mais na faixa nem no 'Mais ações': o
  quadro Responsáveis da ficha tem o botão ('Alterar' ou 'Trocar revisor')".
- **Linha 624:** acrescentar que o modo do revisor passou ao quadro da ficha, sem painel médio nem subtítulo. Os
  rótulos de perfil entre parênteses continuam.
- **Linha 649:** acrescentar que a tela de `/responsaveis` deixou de existir. A barra `aj-acoes--medio` continua só no
  devolver e no reabrir. Superada pela #15: o devolver e o reabrir também deixaram de ser tela (emenda de 2026-12-14, issue #15).
- **Linha 803:** o mesmo da linha 615.

### `2026-11-12-barra-de-acoes-como-rodape-design.md`

- **Linha 41:** tirar "e a tela de responsáveis (inclusive a troca de revisor)" da lista de telas afetadas, com a nota
  "(a tela deixou de existir em 2026-12-14, issue #10)".

### `2026-11-13-solicitacoes-do-cliente-design.md`

- **Linha 247:** "Na faixa de ações do desktop e do tablet, é um botão fantasma depois de 'Editar' e antes de
  'Suspender'"; a ordem completa é a da #7, sem "Trocar revisor". Nota "(emenda de 2026-12-14, issues #7 e #10)".

## 13. Verificação no navegador

No ambiente descartável, com a Diretoria:

- **Atividade nova:**
  - a ficha abre com a escolha aberta, com o revisor em "Selecione…" e o campo de data se ela não tiver data;
  - marcar duas pessoas, informar a data, escolher o revisor e salvar;
  - a situação passa a Em andamento, e o pé mostra o revisor.
- **Edição aberta:**
  - a faixa e o "Mais ações" ficam travados, e Comentários continua livre;
  - Cancelar devolve as ações.
- **Conflito:** concluir uma parte em outra aba e salvar na primeira; o aviso mostra "Recarregar", que remonta.
- **Outras situações:**
  - Feita e Suspensa: "Trocar revisor" com a ajuda;
  - Concluída e Cancelada: sem botão;
  - Produção: quadro só de leitura, com o revisor no pé.
- **Larguras:** nas três (1440, 834 e 390), a ordem dos quadros, a aba Detalhes do celular e os botões dentro do
  quadro.

## 14. Decisões de quem escreveu a spec

Já aceitas pelo dono do produto:

- Quem vê o botão segue as ações que o servidor manda.
- A rota antiga vira redirecionamento.
- O seletor do revisor segue a regra do domínio enquanto se marca.
- A lista de usuários só é consultada ao abrir a edição.
- Salvar e Cancelar ficam dentro do quadro nas três visões.

Tomadas nesta revisão, para conferir:

- **Data de entrega gravada no mesmo pedido de definir responsáveis**, só quando a atividade não tem data.
- **No conflito, "Recarregar" descarta a marcação.**
- **Comentários, Documentos e as abas do celular não ficam travados** com a edição aberta.
- **No modo só revisor sem troca possível, o botão do cabeçalho aparece.** A edição abre com a explicação e "Fechar",
  porque só a lista de usuários diz quem é diretor ativo.
- **Os textos da ajuda do modo só revisor** (seção 6).
- **O sinal de abrir sobrevive à primeira carga que falha** e se perde fora da página.

## 15. O que fica para quem implementa

- A forma exata de desenhar o quadro uma vez só (seção 9).
- Como o `Recado` carrega o pedido de abrir a escolha: um campo novo no `Recado` ou um sinal à parte no `Recados`.
- Os nomes finais dos callbacks do componente.
