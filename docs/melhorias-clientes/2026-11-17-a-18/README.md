# Melhorias pedidas pelos clientes — 17 e 18/11/2026

Origem: grupo de WhatsApp "Sistema ControleAtividadesJuridicas" (Jonas e Raissa).
Os pedidos foram enviados por Jonas em 17/11 às 14:13–14:16, cada um com um print da tela.
Em seguida, Raissa e Jonas conversaram sobre a agenda (17/11, 19:05, até 18/11, 08:25).

As imagens estão nesta pasta. Os textos entre aspas são as mensagens originais, transcritas.

---

## 1. Situação "Virou atividade" passa a se chamar "Distribuída"

![Solicitações](01-solicitacoes-distribuida.png)

> Aqui seria substituir para "distribuida"

Tela: **Solicitações**, aba de filtro "Virou atividade" (marcada no print).

**Status:** já feito no commit `b0c77ac` ("a situação da solicitação que virou atividade passa a se chamar Distribuída").

---

## 2. Atividades na agenda, com filtro

![Agenda](02-agenda-filtro-tipo.png)

> Não sei se já está, mas seria interessante incluir as atividades na agenda também, e ai poderíamos criar um filtro para a mesma.

Tela: **Agenda**. O print marca o filtro "Tipo" (Todos, Audiência, Reunião, Prazo, Outro).

Conversa que veio depois (17/11, à noite):

- Raissa: a atividade deve aparecer **na data da entrega**.
- Raissa: a Diretoria pode ver todas as atividades, **filtrando por área ou por pessoa**. Ela não quer ver as demandas do Jonas por padrão, mas quer poder vê-las.
- Gabriel: talvez colocar isso na tela de agenda não seja a melhor escolha; ficou de pensar numa solução para eles aprovarem.
- Jonas (18/11, 08:25): "Não precisa estar tudo junto. **Visualizar como agenda já resolve**."

**Conclusão:** não é preciso misturar atividades e eventos na mesma agenda. Basta uma **visão em calendário das atividades**, pela data de entrega, com filtro por área e por pessoa. Gabriel também mandou dois áudios às 19:51 de 17/11, que não foram transcritos.

---

## 3. Filtro de situação na lista de atividades

![Atividades — filtro de situação](03-atividades-filtro-situacao.png)

> Aqui o filtro poderia ser:
> 1. Em andamento
> 2. Suspensas
> 3. Canceladas
> 4. Reaberta
> 5. Para correção
> 6. Corrigida
> 7. Feita
> 8. Concluída

Tela: **Atividades**, filtro "Situação". Hoje as opções são: Todas, Criada, Direcionada, Feita, Para correção, Corrigida, Concluída, Reaberta.

Diferenças em relação a hoje: aparecem **Em andamento**, **Suspensas** e **Canceladas**; não aparecem **Criada** e **Direcionada**. Falta confirmar com o cliente se "Em andamento" substitui Criada e Direcionada ou se é uma situação nova, e se Suspensa e Cancelada são situações novas da atividade.

---

## 4. Exportar relatório de produtividade

![Produtores](04-produtores-exportar-relatorio.png)

> Adicionar uma opção para exportar relatório

Tela: **Produtores**, painel "Produtividade — <produtor>" (contagem por complexidade no mês). O pedido é um botão para exportar esse relatório. O formato (PDF ou Excel) não foi definido.

---

## 5. Processo: histórico de "Consultas e atualizações"

![Processo](05-processo-observacoes-e-consultas.png)

> Na "aba" processos, quando você cria ou edita é possível acrescentar observações. Além disso, como fazemos as consulta semanais dos processos seria interessante um campo de "consultas e atualizações" indicando qual era a situação do processo quando foi consultado pela última vez, isso com data e horários da atualização e consulta.

Tela: **ficha do processo**. O campo Observações já existe. O pedido é uma seção nova, **"Consultas e atualizações"**: registros com data e hora da consulta semanal e a situação do processo naquele momento.

Contexto: em 13/11, Jonas mandou o PDF "Relatorio Processual" do sistema que eles usam hoje. Lá as informações aparecem conforme o estado do processo, que vai sendo alimentado pelas consultas processuais.

---

## 6. Atividade: escolher responsáveis e revisor direto na ficha

![Atividade — responsáveis](06-atividade-responsaveis.png)

> Aqui nessa tela de criar atividades, nos termos que ir para responsáveis para adicionar as pessoas que irão desenvolver as atividades. Acho que seria interessante tirar a "aba" do lado de editar e tonar o campo de baixo "responsivo" para quando houver um clique adicionar as pessoas responsáveis e o revisor da demanda

Tela: **ficha da atividade**. Hoje é preciso ir à aba "Responsáveis", ao lado de "Editar". O pedido é **tirar essa aba** e deixar o quadro "Responsáveis" da ficha clicável: um clique nele abre a escolha dos responsáveis e do **revisor**.

---

## 7. Notificações (lembretes de prazo)

![Início](07-inicio-notificacoes.png)

> Aqui na tela inicial e no campo do menu localizado na lateral esquerda, adicionar um campo de notificações. Basicamente lembretes das atividades, um dia antes, no dia do vencimento e todos os dias após o prazo da atividade.

Onde: **tela inicial** e **menu lateral esquerdo**.
Regra dos lembretes: **1 dia antes** do prazo, **no dia** do vencimento e **todo dia depois** do prazo, enquanto a atividade não for concluída.

---

## 8. Tela inicial: quadros-resumo de atividades com atalhos

![Exemplo de quadro-resumo](08-inicio-quadros-de-atividades.png)

> Adicionar a tela inicial, alguns quadros resumos com atalhos que direcionam direto para as atividades. Essa tela é só um exemplo, mas poderia ser:

Quadros sugeridos (cada um leva à lista já filtrada):

- Solicitações pendentes de distribuição
- Atividades em aberto
- Atividades em aberto — urgente
- Atividades com prazo hoje
- Atividades com prazo vencido
- Atividades pendentes de conclusão

O print é só referência, do sistema que eles usam hoje: uma tabela "Tipo × Quantidade" em que cada número é um link.

---

## 9. Tela inicial: quadro de audiências e reuniões da semana

![Exemplo de quadro de audiências](09-inicio-quadro-de-audiencias.png)

> Ainda na tela inicial, adicionar quadro resumo com atalhos que direcionam direto para as audiências e reuniões da semana.
>
> OBS: A imagem acima é só um exemplo.

O print de referência mostra abas (Audiências, Fóruns de Conciliações, Perícias), quantidades e a "Próxima audiência" com data e hora.

---

## 10. Relatório do cliente

![Cliente](10-cliente-relatorio.png)

> Adicionar campo de "relatório" para conseguirmos exportar um relatório com o histórico do cliente. Basicamente um histórico de atividades e processos vinculados a ele durante o período.

Tela: **ficha do cliente**. O print marca o espaço ao lado de "Inativar" e "Editar", onde ficaria o botão.
O relatório traz as **atividades e os processos do cliente** num **período** escolhido.

---

Jonas também escreveu: "Se alguma coisa for dar trabalho demais, ou não for viável me avise".
